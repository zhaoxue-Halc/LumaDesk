using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Collections.Generic;
partial class Desk {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run",RunName="LumaDesk";
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=15000000};
 public class Options {public bool keep; public bool startup; public int restore;}
 static Options prefs=new Options();
 static int want,active,revision=1; static int[] ticks=new int[3],fails=new int[3];
 static string[] labels={"水冷屏","机箱屏","Aura"},state={"未连接","未连接","未连接"};
 static DateTime[] retry=new DateTime[3];
 static DateTime now{get{return DateTime.UtcNow;}}
 static DateTime uiTime,workerTime,launched;static string url,edge,problem="";
 static Process worker;
 static string generationId="";
 static NotifyIcon tray;
 static EventWaitHandle bring;
 static string prefPath{get{return Path.Combine(home,"runtime05.json");}}
 static string installed{get{return Path.Combine(home,"LumaDesk-05.exe");}}
 static string Cached;
 static void Atomic(string path,byte[] bytes){
   string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{File.WriteAllBytes(temp,bytes);if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);}
   finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static readonly object fileLock=new object();
 static void Diary(string line){lock(fileLock)
   try{string path=Path.Combine(home,"runtime05.log");if(File.Exists(path)&&new FileInfo(path).Length>512000)File.WriteAllText(path,"");
   File.AppendAllText(path,DateTime.Now.ToString("s")+" "+line+Environment.NewLine);}catch{}
 }
 static void WritePrefs(){Atomic(prefPath,utf.GetBytes(json.Serialize(prefs)));}
 static void LoadPrefs(){
   foreach(var p in new[]{prefPath,prefPath+".bak"})if(File.Exists(p))try{var o=json.Deserialize<Options>(File.ReadAllText(p));if(o!=null&&o.restore>=0&&o.restore<=7){prefs=o;break;}}catch{}
   if(!dryRun)try{using(var k=Registry.CurrentUser.OpenSubKey(RunKey))prefs.startup=k!=null&&String.Equals(k.GetValue(RunName) as string,"\""+installed+"\" --tray",StringComparison.OrdinalIgnoreCase)&&File.Exists(installed);}catch{prefs.startup=false;}
   if(prefs.startup)prefs.keep=true;
 }
 static void Startup(bool enabled){
   if(dryRun)return;
   var source=Assembly.GetExecutingAssembly().Location;
   string command="\""+installed+"\" --tray";
   if(enabled&&!String.Equals(source,installed,StringComparison.OrdinalIgnoreCase)){
      var b=File.ReadAllBytes(source);
      if(!File.Exists(installed)||!File.ReadAllBytes(installed).SequenceEqual(b))Atomic(installed,b);
   }
   using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){
      string existing=k.GetValue(RunName) as string;
      Assert(existing==null||String.Equals(existing,command,StringComparison.OrdinalIgnoreCase),"存在不同路径的同名启动项，请先检查 Windows 启动应用");
      if(enabled)k.SetValue(RunName,command,RegistryValueKind.String);else k.DeleteValue(RunName,false);
      Assert((k.GetValue(RunName) as string)==(enabled?command:null),"无法确认登录启动设置");
   }
 }
 static void PrefChange(byte[] b){
    var set=json.Deserialize<Options>(utf.GetString(b));Assert(set!=null&&set.restore>=0&&set.restore<=7,"输出选择无效");
    if(set.startup)set.keep=true;
    var prev=prefs;
    if(prev.startup!=set.startup||set.startup)Startup(set.startup);
    prefs=set;
    try{WritePrefs();}catch{prefs=prev;if(prev.startup!=set.startup)Startup(prev.startup);throw;}
    for(int i=0;i<3;i++){
       if((set.restore&(1<<i))==0){StopDevice(i);continue;}
       if((want&(1<<i))==0||fails[i]>0){state[i]="正在连接";retry[i]=DateTime.MinValue;fails[i]=0;}
    }
    want=set.restore;
    Diary("设置 keep="+set.keep+" startup="+set.startup+" outputs="+want);
 }
 static string LoadDesign(){
    if(Cached!=null)return Cached;
    string[] files={cfg,cfg+".bak",Path.Combine(home,"studio05.json"),Path.Combine(home,"studio05.json.bak"),Path.Combine(home,"studio-lcd42.json"),Path.Combine(home,"studio-lcd41.json"),Path.Combine(home,"studio.json")};
    foreach(var f in files)if(File.Exists(f))try{
       string s=File.ReadAllText(f);var x=json.Deserialize<Dictionary<string,object>>(s);
       if(x!=null&&x.ContainsKey("panels")&&x.ContainsKey("version"))return Cached=s;
    }catch{Diary("无法读取 "+Path.GetFileName(f));}
    return "";
 }
 static void StopDevice(int i){
    want&=~(1<<i);CloseDevice(i);ticks[i]=fails[i]=0;state[i]="未输出";retry[i]=DateTime.MinValue;
 }
 static void CloseDevice(int i){
    active&=~(1<<i);
    if(i==0)CloseCore();else if(i==1)ClosePanel();else StopRgb();
 }
 static void SelectDevice(int i,bool on){
    if(!on)StopDevice(i);
    else{want|=1<<i;retry[i]=DateTime.MinValue;state[i]="正在连接";fails[i]=0;}
    prefs.restore=want;WritePrefs();
 }
 static void Failed(int i,Exception ex){
    CloseDevice(i);int seconds=Math.Min(30,3<<Math.Min(4,fails[i]++));
    retry[i]=now.AddSeconds(seconds);state[i]=ex.GetBaseException().Message+" · "+seconds+" 秒后重试";
    if(fails[i]<4||fails[i]%20==0)Diary(labels[i]+" "+state[i]);
 }
 static string Paint(int i,byte[] b){
    int bit=1<<i;if((want&bit)==0||now<retry[i])return "idle";
    bool fresh=(active&bit)==0;
    try{
       string msg=null;
       if(i==0)msg=Direct(fresh?"hidstart":"hidframe",b);
       if(i==1){
          if(!dryRun){if(fresh)msg=OpenPanel();ActionFor("frame",b);}else Assert(b.Length>4,"机箱屏空帧");
       }
       if(i==2){SubmitRgb(b);return "ok";}
       if(msg=="等待下一帧")return "skip";
       if(fresh){state[i]=msg??"输出中";Diary(labels[i]+" "+state[i]);}
       
       active|=bit;ticks[i]++;fails[i]=0;
    }catch(Exception ex){if(i==2&&ex.Message.StartsWith("其他程序已更改灯光")){StopDevice(i);state[i]=releaseNote=ex.Message;prefs.restore=want;WritePrefs();Diary(ex.Message);}else Failed(i,ex);}
    return "ok";
 }
 static int ReadyMask(){
    int mask=want;for(int i=0;i<3;i++)if(now<retry[i])mask&=~(1<<i);return mask;
 }
 static string Runtime(){
   return json.Serialize(new{keep=prefs.keep,startup=prefs.startup,restore=prefs.restore,want,active,ticks,state,revision,problem,releaseNote,aura=rgbSnapshot??IdleAura(),worker=want==0||(now-workerTime).TotalSeconds<5});
 }
 static string RuntimeCall(string path,byte[] b){
    if(path=="engine"||path.StartsWith("render",StringComparison.Ordinal))throw new InvalidOperationException("渲染会话已结束");
    if(path.StartsWith("worker/",StringComparison.Ordinal)){
        var parts=path.Split('/');Assert(parts.Length==3&&generationId.Length>0&&parts[1]==generationId&&(parts[2]=="engine"||parts[2].StartsWith("render",StringComparison.Ordinal)),"渲染会话已结束");path=parts[2];
    }
    switch(path){
      case "editorclosed":uiTime=now.AddSeconds(-51);return "ok";
      case "runtime":uiTime=now;return Runtime();
      case "options":PrefChange(b);return Runtime();
      case "outputs":Assert(b.Length==2&&b[0]<3&&b[1]<=1,"设备参数错误");SelectDevice(b[0],b[1]==1);return Runtime();
      case "engine":workerTime=now;problem="";return json.Serialize(new{mask=ReadyMask(),revision,stats});
      case "render0":case "render1":case "render2":workerTime=now;return Paint(path[path.Length-1]-'0',b);
      case "rendererfail":problem="渲染失败 · "+utf.GetString(b,0,Math.Min(b.Length,200));Diary(problem);return "ok";
      case "openasus":Assert(!dryRun,"测试模式");Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\B9ECED6F.ArmouryCrate_qmba6cd70vzyy!App");return "请在奥创中心查看 Aura Sync 同步设备。";
      case "rescan":CloseDevice(2);retry[2]=now;fails[2]=0;state[2]="正在重新枚举";return Runtime();
      case "foreground":ShowEditor();return "ok";
      default:throw new InvalidOperationException("未知操作");
    }
 }
 static void ShowEditor(){
    uiTime=now;
    if(dryRun)return;
    if(File.Exists(edge))Start(edge,"--app="+url);else Start(url);
 }
 static void EndWorker(){
    generationId="";
    if(worker==null)return;
    try{if(!worker.HasExited){worker.Kill();worker.WaitForExit(1200);}}catch{}
    worker.Dispose();worker=null;
 }
 static void Watch(){
    if(want==0){if(worker!=null){EndWorker();launched=DateTime.MinValue;}return;}
    // Edge can pass a new tab to an existing browser and exit the launcher.
    // Only a missed heartbeat should trigger another renderer.
    if(worker!=null&&(now-workerTime).TotalSeconds<22)return;
    if(worker!=null)Diary("渲染器心跳超时，正在重连");
    if((now-launched).TotalSeconds<10)return;
    EndWorker();launched=workerTime=now;generationId=Guid.NewGuid().ToString("N");
    try{
      Assert(File.Exists(edge),"后台输出需要 Microsoft Edge");
      string args="--headless=new --disable-gpu --no-first-run --no-default-browser-check --disable-background-networking --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --user-data-dir=\""+Path.Combine(home,"Renderer06")+"\" "+url+"#renderer-"+generationId;
      worker=Process.Start(new ProcessStartInfo(edge,args){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
      Diary("渲染进程启动 PID="+worker.Id);
    }catch(Exception e){problem=e.Message;Diary(problem);}
 }
 static void TrayStart(){
    tray=new NotifyIcon{Icon=SystemIcons.Application,Text="光栈 Luma Desk",Visible=true};
    var menu=new ContextMenuStrip();
    menu.Items.Add("打开光栈",null,(o,e)=>ShowEditor());
    menu.Items.Add("重连已选设备",null,(o,e)=>{for(int i=0;i<3;i++)if((want&(1<<i))!=0){CloseDevice(i);retry[i]=DateTime.MinValue;fails[i]=0;state[i]="等待重连";}});
    menu.Items.Add("停止全部输出",null,(o,e)=>{for(int i=0;i<3;i++)StopDevice(i);prefs.restore=0;WritePrefs();});
    menu.Items.Add("退出光栈",null,(o,e)=>running=false);
    tray.ContextMenuStrip=menu;tray.DoubleClick+=(o,e)=>ShowEditor();
 }
 [STAThread]static void Main(string[] args){
    dryRun=args.Contains("--self-test");
    bool silent=args.Contains("--tray");
    string id=dryRun?"LumaDeskTest05":"LumaDeskOne";
    using(var guard=new Mutex(false,@"Local\"+id))using(bring=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\"+id+"Show")){
      bool owned;try{owned=guard.WaitOne(0);}catch(AbandonedMutexException){owned=true;}
      if(!owned){if(!silent)bring.Set();return;}
      var server=new TcpListener(IPAddress.Loopback,0);
      try{
        if(dryRun)home=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verify");
        Directory.CreateDirectory(home);cfg=Path.Combine(home,"studio06.json");
        LoadPrefs();if(!dryRun)ReadAsus();
        if(silent&&!prefs.startup&&!dryRun)return;
        if(prefs.keep||silent){want=prefs.restore;for(int i=0;i<3;i++)if((want&(1<<i))!=0)state[i]="等待设备";}
        using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("ui"))using(var m=new MemoryStream()){src.CopyTo(m);html=m.ToArray();}
        server.Start();address="127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port;url="http://"+address+route;
        edge=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
        uiTime=now;
        if(dryRun)File.WriteAllText(Path.Combine(home,"url.txt"),url);
        else{Application.EnableVisualStyles();TrayStart();new Thread(Sensors){IsBackground=true}.Start();new Thread(Temps){IsBackground=true}.Start();}
        if(!silent)ShowEditor();
        DateTime last=DateTime.MinValue;
        while(running){
           if(!dryRun)Application.DoEvents();
           if(bring.WaitOne(0))ShowEditor();
           if((now-last).TotalMilliseconds>350){
             last=now;Watch();
             if(!prefs.keep&&!dryRun&&(now-uiTime).TotalSeconds>55)break;
             if(dryRun&&(now-uiTime).TotalMinutes>4)break;
           }
           if(!server.Pending()){Thread.Sleep(10);continue;}
           using(var client=server.AcceptTcpClient())Request(client);
        }
      }catch(Exception e){Diary(e.ToString());if(!silent&&!dryRun)MessageBox.Show(e.Message,"光栈");}
      finally{server.Stop();EndWorker();ClosePanel();CloseCore();ShutdownRgb();if(tray!=null){tray.Visible=false;tray.Dispose();}guard.ReleaseMutex();}
    }
 }
}
