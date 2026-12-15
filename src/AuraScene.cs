using System;
using System.Xml;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

sealed class AuraScene : IDisposable {
    public static readonly string FilePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"LightingService\script\LastScript.xml");
    static readonly CultureInfo inv=CultureInfo.InvariantCulture;
    object service;
    public int DeviceCount;
    public static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
    public static XmlDocument Parse(string s){
       var doc=new XmlDocument{XmlResolver=null,PreserveWhitespace=true};
       using(var r=XmlReader.Create(new StringReader(s),new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=1000000}))doc.Load(r);
       return doc;
    }
    public static XmlDocument Static(string s){
       var x=Parse(s);
       Check(x.SelectSingleNode("/root[header='AURA_3.0' and (not(app) or app='AuraSync') and version='1.0']")!=null,"请先在奥创中心选择 Aura Sync 常亮");
       var groups=x.SelectNodes("/root/viewport/group").Cast<XmlElement>().ToArray();
       var effects=x.SelectNodes("/root/effectList/effect").Cast<XmlElement>().ToArray();
       var queue=x.SelectNodes("/root/effectProvider/queue/effect").Cast<XmlElement>().ToArray();
       Check(groups.Length>0&&groups.Length<=64&&effects.Length==groups.Length&&queue.Length==groups.Length,"原厂灯区结构不匹配");
       foreach(var e in effects){
          var key=e.GetAttribute("key");
          Check(System.Text.RegularExpressions.Regex.IsMatch(key,@"^(Static|Rainbow|Breath|ColorCycle|Star|StaticBackGround)SingleEff[0-9]{1,4}$")&&groups.Count(g=>g.GetAttribute("key")==key)==1&&queue.Count(q=>q.GetAttribute("key")==key)==1&&effects.Count(k=>k.GetAttribute("key")==key)==1,"当前原厂模式暂不支持，请在奥创中心选择静态灯效");
          Check(e.SelectSingleNode("waveList/wave[type!='ConstantWave' and type!='SawToothWave' and type!='SineWave' and type!='QuarterSineWave']")==null&&e.SelectNodes("initColor").Count==1,"仅支持静态方案");
          foreach(var n in new[]{"hue","saturation","lightness","alpha"}){
             double v;Check(e.SelectNodes("initColor/"+n).Count==1&&double.TryParse(e["initColor"][n].InnerText,NumberStyles.Float,inv,out v)&&v>=0&&v<=1,"无效的灯区颜色");
          }
       }
       return x;
    }
    public static string Tint(string s,Color color){
       var x=Static(s);
       foreach(XmlElement e in x.SelectNodes("/root/effectList/effect/initColor")){
          e["hue"].InnerText=(color.GetHue()/360.0).ToString("F6",inv);
          e["saturation"].InnerText=color.GetSaturation().ToString("F6",inv);
          e["lightness"].InnerText=color.GetBrightness().ToString("F6",inv);
          e["alpha"].InnerText="1";
       }
       return x.OuterXml;
    }
    public static string Signature(string s){
       var doc=Static(s);
       return string.Join(";",doc.SelectNodes("/root/effectList/effect").Cast<XmlElement>().Select(e=>e.GetAttribute("key")+"="+string.Join(",",new[]{"hue","saturation","lightness","alpha"}.Select(n=>double.Parse(e["initColor"][n].InnerText,inv).ToString("F5",inv)))));
    }
    public static int Groups(string s){return Static(s).SelectNodes("/root/viewport/group").Count;}
    static XmlDocument BaseScene(string s){
       var x=Static(s);
       var stars=x.SelectNodes("/root/viewport/group[starts-with(@key,'StarSingleEff')]").Cast<XmlElement>().ToArray();
       if(stars.Length==0)return x;
       Check(x.SelectNodes("/root/viewport/group").Count==stars.Length*2,"星夜灯区层数异常");
       foreach(var g in stars){
          var key=g.GetAttribute("key");
          var bg=key.Replace("StarSingleEff","StaticBackGroundSingleEff");
          var bgGroup=x.SelectSingleNode("/root/viewport/group[@key='"+bg+"']");
          Check(bgGroup!=null&&bgGroup["device"]["type"].InnerText==g["device"]["type"].InnerText,"星夜背景灯区不匹配");
          foreach(string path in new[]{"/root/viewport/group","/root/effectList/effect","/root/effectProvider/queue/effect"}){
             var node=x.SelectSingleNode(path+"[@key='"+key+"']");
             node.ParentNode.RemoveChild(node);
          }
       }
       return x;
    }
    public static string Mapping(string s){
        var x=BaseScene(s);
        return string.Join(";",x.SelectNodes("/root/viewport/group/device").Cast<XmlElement>().Select(g=>string.Join("|",new[]{"type","model","argbid","id"}.Select(k=>g[k]==null?"":g[k].InnerText))));
    }
    static int Pixels(XmlElement d){
       string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"LightingService\LastProfile.xml");
       var profile=Parse(File.ReadAllText(path));
       foreach(XmlElement id in profile.SelectNodes("/root/addressable_strip_using/argb_id")){
          if(id.InnerText!=d["argbid"].InnerText)continue;
          var n=id.ParentNode.SelectNodes("addressable_strip_led_count").Cast<XmlElement>().FirstOrDefault(z=>z.GetAttribute("key")==id.GetAttribute("key"));
          int v;if(n!=null&&int.TryParse(n.InnerText,out v)&&v>=1&&v<=2048)return v;
       }
       throw new InvalidOperationException("无法核对 ARGB 灯珠数，请检查原厂设置");
    }
    public static string Make(string s,byte[] b){
       var x=BaseScene(s);
       int mode=b[0];bool rainbow=mode==3,breath=mode==1,cycle=mode==6;
       Check(b.Length==6&&(mode==0||mode==5||rainbow||breath||cycle)&&b[4]<=100&&b[5]<=100,"灯效参数超出范围");
       var c=mode==5?Color.Black:Color.FromArgb(b[1],b[2],b[3]);
       if(!rainbow&&!breath&&!cycle&&x.SelectSingleNode("/root/effectList/effect[starts-with(@key,'StaticSingleEff')]")!=null)return Tint(s,c);
       var root=x.DocumentElement;
       var app=root["app"];
       if(app!=null)root.RemoveChild(app);
       if(!rainbow&&!breath&&!cycle){app=x.CreateElement("app");app.InnerText="AuraSync";root.InsertAfter(app,root["header"]);}
       root["effectProvider"]["period"].InnerText=breath?"0":"2000";
       string prefix=cycle?"ColorCycleSingleEff":rainbow?"RainbowSingleEff":breath?"BreathSingleEff":"StaticSingleEff";
       int strip=0;
       foreach(XmlElement g in x.SelectNodes("/root/viewport/group")){
          var old=g.GetAttribute("key");string key=prefix+old.Substring(old.IndexOf("SingleEff",StringComparison.Ordinal)+9);
          var effect=x.SelectNodes("/root/effectList/effect").Cast<XmlElement>().Single(z=>z.GetAttribute("key")==old);
          var queue=x.SelectNodes("/root/effectProvider/queue/effect").Cast<XmlElement>().Single(z=>z.GetAttribute("key")==old);
          g.SetAttribute("key",key);effect.SetAttribute("key",key);queue.SetAttribute("key",key);queue["viewport"].InnerText=key;
          var d=g["device"];var type=d["type"].InnerText;
          if(d["ledCount"]!=null)d.RemoveChild(d["ledCount"]);
          if(type=="AddressableStrip"){
             strip++;
             if(rainbow){var n=x.CreateElement("ledCount");n.InnerText=Pixels(d).ToString(inv);d.InsertAfter(n,d["argbid"]);}
          }
          var tf=effect["viewportTransform"];tf["balance"].InnerText="0";
          var method=tf["method"];method.RemoveAll();method.IsEmpty=true;method.SetAttribute("key",rainbow?"OrthogonaProject":"point");
          if(rainbow)method.InnerXml="<input key=\"0\">0</input>";
          int length=type=="Mainboard_Master"?16:type=="L_Strip"?10:type=="DIMM"?8:22;
          string frequency=(Math.Max(1,(int)b[4])/150.0).ToString("0.######",inv);
          string wave="<wave><type>ConstantWave</type><max>1</max><min>0</min><length>10</length><tile>0</tile><freq>0</freq><phase>0</phase><balance>0</balance><start>0</start><velocity>0</velocity><isCycle>0</isCycle><bindToSlot><slot key=\"ALPHA\"/></bindToSlot><customized/></wave>";
          if(rainbow)wave="<wave><type>SawToothWave</type><max>1</max><min>0</min><length>"+length+"</length><tile>1</tile><freq>"+frequency+"</freq><phase>16</phase><balance>0</balance><start>0</start><velocity>0</velocity><isCycle>0</isCycle><bindToSlot><slot key=\"HUE\"/></bindToSlot><customized/></wave>";
          if(cycle)wave=wave.Replace("ConstantWave","QuarterSineWave").Replace("<length>10","<length>23").Replace("ALPHA","HUE").Replace("<freq>0","<freq>"+(-Math.Max(1,(int)b[4])/1500.0).ToString("0.######",inv));
          if(breath)wave=wave.Replace("ConstantWave","SineWave").Replace("<length>10","<length>23").Replace("<start>0","<start>1").Replace("<freq>0","<freq>"+(Math.Max(1,(int)b[4])/37.5).ToString("0.######",inv));
          effect["waveList"].InnerXml=string.Concat(Enumerable.Repeat(wave,!rainbow&&!cycle&&type=="AddressableStrip"?strip:1));
          if(rainbow||cycle){
            var col=effect["initColor"];col["hue"].InnerText="0";col["saturation"].InnerText="1";col["lightness"].InnerText=(b[5]/200.0).ToString("0.######",inv);col["alpha"].InnerText="1";
          }
       }
       return rainbow||cycle?x.OuterXml:Tint(x.OuterXml,c);
    }
    public void Connect(){
       service=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("95775dc4-77aa-4e94-8cf6-68267eef1856")));
       var reply=Convert.ToString(service.GetType().InvokeMember("get_QueryAllDevice",BindingFlags.InvokeMethod,null,service,new object[0]));
       var inventory=Parse(reply);
       DeviceCount=inventory.SelectNodes("/root/devicelist/device").Count;
       Check(DeviceCount>0,"华硕服务没有返回设备");
    }
    public void Put(string scene){
       Static(scene);
       service.GetType().InvokeMember("SetScript",BindingFlags.SetProperty,null,service,new object[]{scene,0});
    }
    public static bool WaitFor(string scene,int ms){
       var sig=Signature(scene);
       for(int t=0;t<ms;t+=250){
          Thread.Sleep(250);
          try{if(Signature(File.ReadAllText(FilePath))==sig)return true;}catch{}
       }
       return false;
    }
    public void Dispose(){if(service!=null){Marshal.FinalReleaseComObject(service);service=null;}}
}
