using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
partial class Desk {
 // Keep COM calls on their own STA. Drop obsolete colors during slow enumerations.
 static readonly AutoResetEvent rgbWake=new AutoResetEvent(false);
 static readonly object rgbLock=new object();
 static Thread rgbThread;
 static int rgbGeneration;
 static byte[] rgbNext,lastRequest;
 static volatile bool rgbExit;
 static volatile object rgbSnapshot;
 static string rgbMessage,rgbFailure;
 static int rgbFrames;
 static void StopRgb(){
    lock(rgbLock){rgbGeneration++;rgbNext=lastRequest=null;rgbMessage=rgbFailure=null;rgbFrames=0;rgbSnapshot=null;}
    rgbWake.Set();
 }
 static void SubmitRgb(byte[] bytes){
   if(rgbThread==null){
     rgbThread=new Thread(RgbLoop){IsBackground=true};
     rgbThread.SetApartmentState(ApartmentState.STA);rgbThread.Start();
   }
   lock(rgbLock){
     if(rgbFailure!=null)throw new InvalidOperationException(rgbFailure);
     if(rgbMessage!=null){state[2]=rgbMessage;active|=4;ticks[2]+=rgbFrames;rgbFrames=0;fails[2]=0;}
     if(bytes.Length==6&&lastRequest!=null&&lastRequest.SequenceEqual(bytes))return;
     if(bytes.Length==6){rgbMessage=null;rgbSnapshot=null;active&=~4;state[2]="正在应用整机灯效…";}
     rgbNext=lastRequest=bytes;
   }
   rgbWake.Set();
 }
 static void RgbLoop(){
    int session=-1;
    try{while(!rgbExit){
       rgbWake.WaitOne();
       if(rgbExit)break;
       byte[] data;int id;
       lock(rgbLock){data=rgbNext;rgbNext=null;id=rgbGeneration;}
       if(id!=session){EndScene(true);AuraOff();session=id;}
       if(data==null)continue;
       try{
          string msg;object snapshot;
          if(data.Length==6){
             lock(rgbLock){if(id!=rgbGeneration||rgbNext!=null)continue;}
             msg=ApplyScene(data,out snapshot);
          }else{
             EndScene(true);
             if(channels.Count==0)AuraOn();
             lock(rgbLock){if(id!=rgbGeneration)continue;}
             SetLights(data);msg=AuraSummary();snapshot=AuraStatus();
          }
          lock(rgbLock){
            if(id!=rgbGeneration)continue;
            if(msg!=rgbMessage)Diary("Aura "+msg);
            if(data.Length==6&&rgbNext!=null)continue;
            rgbSnapshot=snapshot;rgbMessage=msg;rgbFrames++;
          }
       }catch(Exception ex){
          EndScene(false);AuraOff();
          lock(rgbLock){if(id==rgbGeneration){rgbFailure=ex.GetBaseException().Message;rgbNext=null;}}
       }
    }}finally{EndScene(true);AuraOff();}
 }
 static void ShutdownRgb(){
    rgbExit=true;rgbWake.Set();
    if(rgbThread!=null)rgbThread.Join(16000);
 }
 static dynamic sdk;static object more;
 class Channel {
    public object dev; public List<object> leds=new List<object>();
    public string name,source,error=""; public int type;public bool applied;
 }
 static List<Channel> channels=new List<Channel>();
 static string[] expected=new string[0]; static int[] expectedTypes=new int[0];
 static bool? disabled; static string auraError="",profileNote="";
 static void ReadAsus(){
    disabled=null;expected=new string[0];expectedTypes=new int[0];
    try{
       var f=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"LightingService\LastProfile.xml");
       if(!File.Exists(f))return;
       var x=Xml(File.ReadAllText(f));
       var tag=x.SelectSingleNode("/root/device[@key='Group']/isenabled");
       if(tag!=null)disabled=tag.InnerText.Trim()=="0";
       var rows=x.SelectNodes("/root/device[@key='Group']/scene[@key='S0']/mode/led").Cast<XmlNode>().Where(n=>n["DeviceName"]!=null&&n["type"]!=null).ToList();
       expected=rows.Select(n=>n["DeviceName"].InnerText).Distinct().ToArray();
       expectedTypes=rows.Select(n=>int.Parse(n["type"].InnerText)).Distinct().ToArray();
    }catch(Exception e){Diary("读取 Aura 配置失败 "+e.Message);}
 }
 static XmlDocument Xml(string s){
    var doc=new XmlDocument{XmlResolver=null,PreserveWhitespace=true};
    using(var reader=XmlReader.Create(new StringReader(s),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=3000000}))doc.Load(reader);
    return doc;
 }
 static string Category(int type){switch(type){
    case 65536:return "主板";case 69632:return "ARGB 接口";case 69633:return "灯带";case 131072:return "显卡";case 458752:return "内存";
    default:return "设备 "+type.ToString("X");}}
 static string[] Missing(){return expectedTypes.Where(t=>!channels.Any(c=>c.type==t&&c.leds.Count>0)).Select(Category).ToArray();}
 static object IdleAura(){return new{disabled,expected,missing=expectedTypes.Select(Category).ToArray(),error="",rows=new object[0]};}
 static object AuraStatus(){return new{disabled,expected,missing=Missing(),error=auraError,profileNote,rows=channels.Select(c=>new{category=Category(c.type),name=c.name,count=c.leds.Count,ok=c.applied,error=c.error,source=c.source}).ToArray()};}
 static void Merge(dynamic items,string source,bool fallback){
    var before=channels.Select(c=>c.type).ToArray();
    foreach(dynamic dev in items)try{
       int type=(int)dev.Type;
       if(fallback&&(before.Contains(type)||!expectedTypes.Contains(type)))continue;
       var channel=new Channel{dev=(object)dev,type=type,name=Convert.ToString(dev.Name),source=source};
       foreach(dynamic light in dev.Lights)channel.leds.Add((object)light);
       if(channel.leds.Count!=0)channels.Add(channel);
    }catch(Exception ex){Diary("Aura 枚举 "+ex.GetBaseException().Message);}
 }
 static string AuraSummary(){
    if(channels.Count==0)return String.IsNullOrEmpty(auraError)?"等待 Aura":auraError;
    int good=channels.Count(c=>c.applied);
    var missed=Missing();
    return "已识别 "+channels.Count+" 个设备，已提交 "+good+" 个"+(missed.Length==0?"":" · 缺少 "+String.Join("、",missed));
 }
 static DateTime scanAfter; static int scans;
 static void ScanAura(){
    Merge(sdk.Enumerate(0u),"SDK",false);
    foreach(var t in expectedTypes.Where(t=>!channels.Any(c=>c.type==t)).ToArray())try{Merge(sdk.Enumerate((uint)t),"分类",true);}catch(Exception e){Diary("Aura 分类 "+t+" "+e.Message);}
    if(Missing().Length!=0)try{
       var type=Type.GetTypeFromProgID("asus.aura.1");
       if(type!=null){more=Activator.CreateInstance(type);dynamic api=more;Merge(api.GetAllDevices(),"ASUS HAL",true);}
    }catch(Exception e){Diary("ASUS HAL "+e.Message);}
    Diary("Aura "+String.Join(" | ",channels.Select(c=>c.name+" "+c.type+" x"+c.leds.Count+" "+c.source))+" 缺少 "+String.Join(",",Missing()));
 }
 static string AuraOn(){
    AuraOff();ReadAsus();auraError="";
    if(dryRun){channels.Add(new Channel{name="模拟灯区",type=131072,source="测试",leds=new List<object>{null}});return "模拟灯区";}
    try{
       var type=Type.GetTypeFromProgID("Aura.SDK.1")??Type.GetTypeFromProgID("Aura.SDK");
       Assert(type!=null,"未安装 Aura SDK");
       sdk=Activator.CreateInstance(type);
       sdk.SwitchMode();ScanAura();
       Assert(channels.Count!=0,"Aura 没有返回可写灯珠，请检查 Aura Sync 同步设备及 LightingService");
       scanAfter=now.AddSeconds(12);scans=0;
       return AuraSummary();
    }catch(Exception e){auraError=e.GetBaseException().Message;AuraOff();throw;}
 }
 static void AuraOff(){
    channels.Clear();
    if(sdk!=null){try{sdk.ReleaseControl(0u);}catch{}try{Marshal.FinalReleaseComObject((object)sdk);}catch{}sdk=null;}
    if(more!=null){try{Marshal.FinalReleaseComObject(more);}catch{}more=null;}
 }
 static void SetLights(byte[] b){
    Assert(b.Length==192&&channels.Count>0,"请重新连接 Aura");
    if(!dryRun&&now>=scanAfter&&scans<2&&(Missing().Length!=0||channels.Any(x=>x.error!=""))){
       scans++;scanAfter=now.AddSeconds(25);var prior=channels;channels=new List<Channel>();
       try{ScanAura();if(channels.Count<prior.Count)channels=prior;}catch{channels=prior;}
    }
    foreach(var c in channels){
       try{
          if(!dryRun){
             for(int j=0;j<c.leds.Count;j++){
                int n=(j*64/c.leds.Count)*3;
                dynamic pixel=c.leds[j];pixel.Color=(uint)(b[n]|(b[n+1]<<8)|(b[n+2]<<16));
             }
             dynamic dev=c.dev;dev.Apply();
          }
          c.applied=true;c.error="";
       }catch(Exception e){c.applied=false;var msg=e.GetBaseException().Message;if(c.error!=msg)Diary(c.name+" "+msg);c.error=msg;}
    }
    Assert(channels.Any(c=>c.applied),"全部灯区写入失败，请检查 Aura 服务");
 }
}
