
using System;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Management;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Windows.Forms;

partial class Desk {
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaDesk");
 static string cfg;
 static string route="/"+Guid.NewGuid().ToString("N")+"/",address;
 static volatile bool running=true;
 
 static SerialPort lcd;
 static byte[] html;
 static volatile string stats="{}";
 static volatile string cpuTemp="";
 static Encoding utf=new UTF8Encoding(false);
 static void Assert(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
 static string OEM="E:\\MasterControl\\MasterControl\\MasterCTRL.exe",jpath="E:\\JONSBO-AIO\\bin\\Release\\JONSBO-AIO.exe";
 static void Start(string exe,string args=""){
   var launch=new ProcessStartInfo(exe,args){UseShellExecute=true};
   if(File.Exists(exe))launch.WorkingDirectory=Path.GetDirectoryName(exe);
   Process.Start(launch);
 }
 static string OpenPanel(){
  ClosePanel();
  Assert(Process.GetProcessesByName("JONSBO-AIO").Length==0,"请先从托盘退出 JONSBO-AIO");
  var names=new List<string>();
  var active=SerialPort.GetPortNames();
  foreach(string hw in new[]{"VID_33C3&PID_F101&MI_00","VID_33C3&PID_F101"}){
   using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB\"+hw)){
    if(key==null)continue;
    foreach(var id in key.GetSubKeyNames()){
     using(var param=key.OpenSubKey(id+@"\Device Parameters")){
      if(param==null)continue;
      string port=param.GetValue("PortName") as string;
      if(active.Contains(port)&&!names.Contains(port))names.Add(port);
     }
    }
   }
  }
  Assert(names.Count==1&&Regex.IsMatch(names[0],@"^COM\d+$"),"未发现唯一的 DS916 串口。请检查设备管理器，或用独立编辑器的 Web Serial 连接。");
  try{
   lcd=new SerialPort(names[0],9600){DtrEnable=true,RtsEnable=true,ReadTimeout=1400,WriteTimeout=2600};
   lcd.Open();
   for(int a=0;a<2;a++){
    lcd.DiscardInBuffer();lcd.Write(new byte[]{240,165,90,15},0,4);
    var s=new StringBuilder();var tm=Stopwatch.StartNew();
    try{while(tm.ElapsedMilliseconds<1450&&s.Length<26)s.Append((char)lcd.ReadByte());}catch(TimeoutException){}
    if(Regex.IsMatch(s.ToString(),@"^VMAXB160?462\*1920S[0-9]+"))return names[0]+" · DS916 已握手";
    if(s.Length>0)break;
   }
   throw new IOException("未确认 VMAXB16 462 × 1920，已停止");
  }catch{ClosePanel();throw;}
 }
 static void ClosePanel(){if(lcd!=null){try{lcd.Dispose();}catch{}lcd=null;}}
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 [StructLayout(LayoutKind.Sequential)]class Memory{
  public uint length=64,load;public ulong total,free,page,freePage,totalVirtual,freeVirtual,extended;
 }
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out]Memory m);
 static void Temps(){
  while(running){
   try{
    using(var search=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT Name,Value,Parent FROM Sensor WHERE SensorType='Temperature'"))
    using(var rows=search.Get()){
     string best="";int pr=0;
     foreach(ManagementObject r in rows){
      string name=Convert.ToString(r["Name"]),parent=Convert.ToString(r["Parent"]);
      if(!parent.ToLowerInvariant().Contains("cpu")||r["Value"]==null)continue;
      int p=Regex.IsMatch(name,"Tctl|Tdie",RegexOptions.IgnoreCase)?3:name.Contains("Package")?2:name.Contains("Core Average")?1:0;
      if(p>pr){pr=p;best=Math.Round(Convert.ToDouble(r["Value"])).ToString();}
     }cpuTemp=best;
    }
   }catch{cpuTemp="";}
   Thread.Sleep(cpuTemp==""?15000:2000);
  }
 }
 static void Sensors(){
  ulong pi=0,pk=0,pu=0;
  while(running){
   var a=new Dictionary<string,int>();
   try{
    ulong i,k,u;
    if(GetSystemTimes(out i,out k,out u)){
     double total=(k-pk)+(u-pu);
     if(pk>0&&total>0)a["cpu"]=(int)Math.Round(100-100*(i-pi)/total);
     pi=i;pk=k;pu=u;
    }
    var mem=new Memory();if(GlobalMemoryStatusEx(mem))a["ram"]=(int)mem.load;
    int t;if(int.TryParse(cpuTemp,out t))a["ct"]=t;
    string path=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
    if(File.Exists(path)){
     using(var q=Process.Start(new ProcessStartInfo(path,"-i 0 --query-gpu=temperature.gpu,utilization.gpu,memory.used,memory.total,power.draw --format=csv,noheader,nounits"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
      if(q.WaitForExit(2500)&&q.ExitCode==0){
       string[] v=q.StandardOutput.ReadToEnd().Trim().Split(',');
       int n,m;
       if(int.TryParse(v[0],out n))a["gt"]=n;
       if(int.TryParse(v[1],out n))a["gpu"]=n;
       if(int.TryParse(v[2],out n)&&int.TryParse(v[3],out m)&&m>0)a["vram"]=(int)Math.Round(n*100.0/m);
       double p;if(double.TryParse(v[4],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out p))a["power"]=(int)Math.Round(p);
      }else if(!q.HasExited)q.Kill();
     }
    }
   }catch{}
   stats=new JavaScriptSerializer().Serialize(a);Thread.Sleep(1500);
  }
 }
 static void Save(byte[] body){
  var serializer=new JavaScriptSerializer{MaxJsonLength=14000000};
  var state=serializer.Deserialize<Dictionary<string,object>>(utf.GetString(body));
  Assert(state!=null&&state.ContainsKey("version")&&state.ContainsKey("panels"),"方案格式错误");
  Atomic(cfg,body);Cached=utf.GetString(body);revision++;
 }
 static string ActionFor(string path,byte[] b){
  switch(path){
   case "hidstop":case "hidstart":case "hidonce":case "hidframe":return Direct(path,b);
   case "cmprobe":case "cmlive":case "cmphoto":case "cmrestore":Assert(!CoreOpen(),"请先停止水冷屏输出");return Core(path.Substring(2),b);
   case "load":return LoadDesign();
   case "save":Save(b);break;
   case "status":return stats;
   case "lcdstart":return OpenPanel();
   case "lcdstop":ClosePanel();break;
   case "frame":
    Assert(lcd!=null&&lcd.IsOpen,"机箱屏已断开");
    Assert(b.Length>=4&&b.Length<=262144&&b[0]==255&&b[1]==216&&b[b.Length-2]==255&&b[b.Length-1]==217,"JPEG 数据异常");
    using(var im=Image.FromStream(new MemoryStream(b)))Assert(im.Width==462&&im.Height==1920&&im.RawFormat.Guid==ImageFormat.Jpeg.Guid,"不是机箱屏原生图片");
    try{lcd.Write(b,0,b.Length);}catch{ClosePanel();throw;}break;
   case "cooler":Assert(!CoreOpen(),"请先停止水冷屏输出");
    string img=Path.Combine(home,"CoreLCD.png");
    using(var im=Image.FromStream(new MemoryStream(b))){
     Assert(im.Width==960&&im.Height==480,"冷头图片尺寸错误");im.Save(img,ImageFormat.Png);
    }
    Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+img+"\"");
    if(File.Exists(OEM))Start(OEM);
    return "已生成 CoreLCD.png，请在 MasterCTRL 中选择此背景";
   case "jonsbo":Assert(File.Exists(jpath),"未找到原程序");Start(jpath);break;
   case "quit":running=false;break;
   default:return RuntimeCall(path,b);
  }
  return "OK";
 }
 static void Reply(Stream s,int code,byte[] bytes,bool doc=false){
  var header=utf.GetBytes("HTTP/1.1 "+(code==200?"200 OK":"400 Bad Request")+"\r\nContent-Type: "+(doc?"text/html":"text/plain")+"; charset=utf-8\r\nCache-Control: no-store\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; img-src data: blob:; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'\r\nConnection: close\r\nContent-Length: "+bytes.Length+"\r\n\r\n");
  s.Write(header,0,header.Length);s.Write(bytes,0,bytes.Length);
 }
 static void Request(TcpClient c){
  c.ReceiveTimeout=4000;c.SendTimeout=4000;var stream=c.GetStream();
  try{
   var buf=new List<byte>();int end=0;
   while(end!=0x0d0a0d0a){
    int b=stream.ReadByte();Assert(b>=0&&buf.Count<16000,"Bad headers");buf.Add((byte)b);end=(end<<8)|b;
   }
   string[] lines=Encoding.ASCII.GetString(buf.ToArray()).Split(new string[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
   var line=lines[0].Split(' ');
   var head=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
   foreach(var x in lines.Skip(1)){int k=x.IndexOf(':');if(k>0)head[x.Substring(0,k)]=x.Substring(k+1).Trim();}
   Assert(head["Host"]==address&&line[1].StartsWith(route,StringComparison.Ordinal),"Invalid request");
   if(line[0]=="GET"&&line[1]==route){Reply(stream,200,html,true);return;}
   Assert(line[0]=="POST"&&head["X-Luma"]=="1"&&head["Origin"]=="http://"+address,"Invalid origin");
   int size=int.Parse(head["Content-Length"]);Assert(size>=0&&size<=14000000,"请求太大");
   byte[] raw=new byte[size];int off=0;
   while(off<size){int n=stream.Read(raw,off,size-off);Assert(n>0,"传输中断");off+=n;}
   
   Reply(stream,200,utf.GetBytes(ActionFor(line[1].Substring(route.Length),raw)));
  }catch(Exception e){try{Reply(stream,400,utf.GetBytes(e.GetBaseException().Message));}catch{}}
 }
}
