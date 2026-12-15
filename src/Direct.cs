using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

partial class Desk {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
 [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h,out IntPtr data);
 [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
 [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,[Out]ushort[] result);
 [DllImport("hid.dll")] static extern int HidP_GetValueCaps(int kind,[Out]byte[] result,ref ushort n,IntPtr data);
 [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h,[In,Out]byte[] a);
 static FileStream coreLcd;
 static bool dryRun;
 static int frameCount,completedPackets;
 static readonly byte[] observedTags={8,29,18,43,17,42,10,22,28,55,37,40,21,7,59,27};
 static int frameSerial;
 static readonly Stopwatch coreTimer=Stopwatch.StartNew();
 static long lastFrame=-1000;
 static bool CoreOpen(){return coreLcd!=null;}
 static void CloseCore(){
    var stream=coreLcd;coreLcd=null;ready=false;
    if(stream!=null)try{stream.Dispose();}catch{}
 }
 static void CheckCore(SafeFileHandle h){
    var a=new byte[12];a[0]=12;
    Assert(HidD_GetAttributes(h,a)&&BitConverter.ToUInt16(a,4)==0x2516&&BitConverter.ToUInt16(a,6)==0x023a&&BitConverter.ToUInt16(a,8)==2,"冷头型号或硬件版本不符，已停止");
    IntPtr ptr;
    Assert(HidD_GetPreparsedData(h,out ptr),"无法核对冷头 HID 描述");
    try {
        ushort[] c=new ushort[32];
        Assert(HidP_GetCaps(ptr,c)==0x110000&&c[0]==2&&c[1]==65535&&c[2]==1024&&c[3]==1024&&c[4]==48,"该 HID 接口与采样不匹配");
        ushort count=c[27];
        Assert(count>0&&count<=32,"未知输出报告");
        byte[] d=new byte[count*72];
        Assert(HidP_GetValueCaps(1,d,ref count,ptr)==0x110000,"无法核对输出报告");
        bool match=false,control=false;
        for(int k=0;k<count*72;k+=72){
           if(d[k+2]==30&&BitConverter.ToUInt16(d,k+18)==8&&BitConverter.ToUInt16(d,k+20)==1023&&BitConverter.ToUInt16(d,k+56)==0x60)control=true;
           if(d[k+2]==31&&BitConverter.ToUInt16(d,k+18)==8&&BitConverter.ToUInt16(d,k+20)==1023&&BitConverter.ToUInt16(d,k+56)==0x61)match=true;
        }
        Assert(match&&control,"未确认冷头画面及控制通道");
    } finally {HidD_FreePreparsedData(ptr);}
 }
 static void StartCore(){
    CloseCore();
    frameCount=completedPackets=0;
    if(dryRun){coreLcd=new FileStream(Path.Combine(home,Guid.NewGuid().ToString("N")+".tmp"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,1,FileOptions.Asynchronous|FileOptions.DeleteOnClose);return;}
    var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"pnputil.exe"),@"/enum-devices /connected /deviceid ""HID\VID_2516&PID_023A"" /interfaces"){
        UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
    string listing;
    using(var p=Process.Start(psi)){
      var read=p.StandardOutput.ReadToEndAsync();
      if(!p.WaitForExit(3000)){p.Kill();throw new IOException("USB 枚举超时");}
      listing=read.Result;
    }
    var m=Regex.Matches(listing,@"(?i)\\\\\?\\HID#VID_2516&PID_023A#[a-z0-9&]+#\{4d1e55b2-f16f-11cf-88cb-001111000030\}");
    Assert(m.Count==1,"没有唯一的 Core LCD 6″，未写入");
    // FILE_SHARE_READ only. A second writer must never compete for a frame.
    var handle=CreateFile(m[0].Value,0xc0000000,1,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
    try{
       if(handle.IsInvalid){int error=Marshal.GetLastWin32Error();throw new IOException("冷头连接失败 ("+error+") "+new System.ComponentModel.Win32Exception(error).Message+" 请从托盘退出 MasterCTRL。");}
       CheckCore(handle);
       coreLcd=new FileStream(handle,FileAccess.ReadWrite,1,true);
       handle=null;
    }finally{if(handle!=null)handle.Dispose();}
 }
 static long UtcSeconds(){return (DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond;}
 static bool ready;
 static void ActivateDisplay(){
    int simStep=0;
    DisplayMode.Activate(request=>{
       ReportIO.Write(coreLcd,request);
       if(dryRun){
          simStep++;
          return simStep==2?DisplayMode.MockOK():DisplayMode.MockStatus(simStep==3);
       }
       var response=new byte[1024];
       int read=ReportIO.Read(coreLcd,response,1400);
       Assert(read==1024,"冷头应答不完整，已停止");
       return response;
    },UtcSeconds,ms=>{if(!dryRun)System.Threading.Thread.Sleep(ms);},TraceCore);
    ready=true;
 }
 static string SendCore(byte[] jpeg){
    Assert(CoreOpen(),"冷头未连接");
    try{
       int packets=0;completedPackets=0;
       var reports=CoreFrame.Encode(jpeg,observedTags[frameSerial%observedTags.Length]).ToArray();
       if(!ready)ActivateDisplay();
       var sw=Stopwatch.StartNew();
       foreach(var report in reports){
           if(coreLcd!=null){
              ReportIO.Write(coreLcd,report);completedPackets++;
              if(sw.ElapsedMilliseconds>1800)throw new IOException("本帧发送超时，已断开");
           }
           packets++;
       }
       lastFrame=coreTimer.ElapsedMilliseconds;frameCount++;
       frameSerial=(frameSerial+1)%observedTags.Length;
       return (dryRun?"离线模拟":"已确认实时模式，USB 已写入")+" · "+packets+" 包 · 请核对实屏";
    }catch{CloseCore();throw;}
 }
 static void TraceCore(string text){
    try{
       string path=Path.Combine(home,"lcd42.log");
       if(File.Exists(path)&&new FileInfo(path).Length>512*1024)File.WriteAllText(path,"");
       File.AppendAllText(path,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+(dryRun?"TEST ":"")+text+Environment.NewLine);
    }catch{}
 }
 static string Direct(string mode,byte[] body){
    try{
       string result=DirectImpl(mode,body);
       if(mode!="hidframe"||frameCount%50==0)TraceCore(mode+" frames="+frameCount+" "+result);
       return result;
    }catch(Exception ex){
       string err=ex.GetBaseException().Message;
       TraceCore(mode+" failed frames="+frameCount+" packets="+completedPackets+" "+ex.GetType().Name+" "+err);
       throw new IOException(err+" · 已完成 "+completedPackets+" 包");
    }
 }
 static string DirectImpl(string mode,byte[] body){
    if(mode=="hidstop"){CloseCore();return "已释放冷头";}
    if(mode=="hidstart"||mode=="hidonce"){
       Assert(!CoreOpen(),"冷头正在输出");
       StartCore();
    }else {Assert(CoreOpen(),"冷头未连接");if(coreTimer.ElapsedMilliseconds-lastFrame<420)return "等待下一帧";}
    try{return SendCore(body);}finally{if(mode=="hidonce")CloseCore();}
 }
}
