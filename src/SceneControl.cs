using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Xml;
using System.Drawing;
using System.Text;
partial class Desk {
 static AuraScene controller;
 static string savedScene, appliedScene;
 static string savedPath{get{return Path.Combine(home,"aura-before051.xml");}}
 static string appliedPath{get{return Path.Combine(home,"aura-last051.xml");}}
 static string sceneText(){return File.ReadAllText(AuraScene.FilePath);}
 static string ReadScene(){
    if(dryRun)return mockScene;
    return sceneText();
 }
 static string mockScene;
 static bool Same(string a,string b){
    if(a==null||b==null)return false;
    if(a==b)return true;
    var x=AuraScene.Parse(a);var y=AuraScene.Parse(b);
    foreach(var doc in new[]{x,y})foreach(XmlNode n in doc.SelectNodes("//text()[normalize-space(.)='']").Cast<XmlNode>().ToArray())n.ParentNode.RemoveChild(n);
    return x.OuterXml==y.OuterXml;
 }
 static bool SendScene(string xml){
    if(dryRun){mockScene=xml;return true;}
    Diary("Aura 提交 "+AuraScene.Parse(xml).SelectSingleNode("/root/effectList/effect/@key").Value);
    controller.Put(xml);
    for(int i=0;i<16;i++){
       Thread.Sleep(250);
       try{if(Same(xml,ReadScene())){Diary("Aura 灯效配置与提交一致");return true;}}catch{}
    }
    return false;
 }
 static void EndScene(bool restore){
    if(controller==null)return;
    try{
       if(restore&&savedScene!=null&&appliedScene!=null){
          if(Same(ReadScene(),appliedScene)){
             if(!Same(appliedScene,savedScene)){
               releaseNote="正在恢复原灯效…";
               var ok=SendScene(savedScene);
               Diary(ok?"Aura 已回读原灯效":"Aura 原灯效恢复未确认");
               releaseNote=ok?"原灯效已恢复":"恢复未确认，请检查奥创中心";
             }else{releaseNote="原灯效已恢复";Diary("Aura 最后一帧与原灯效一致，无需重复写入");}
          }else{releaseNote="外部灯效已更改，保留最新设置";Diary(releaseNote);}
       }
    }catch(Exception e){releaseNote="恢复失败，请在奥创中心检查灯光";Diary(releaseNote+" "+e.GetBaseException().Message);}
    finally{controller.Dispose();controller=null;appliedScene=savedScene=null;}
 }
 static volatile string releaseNote="";
 static string ApplyScene(byte[] b,out object snap){
    Assert(b.Length==6,"无效的整机灯效数据");
    if(controller==null){
       if(sdk!=null)AuraOff();
       releaseNote="";
       controller=new AuraScene();
       if(dryRun){mockScene=ReadFixture();controller.DeviceCount=9;}
       else controller.Connect();
       var current=ReadScene();
       AuraScene.Static(current);
       savedScene=current;
       if(File.Exists(savedPath)&&File.Exists(appliedPath)&&Same(current,File.ReadAllText(appliedPath))){
          string orig=File.ReadAllText(savedPath);AuraScene.Static(orig);
          if(AuraScene.Mapping(orig)==AuraScene.Mapping(current))savedScene=orig;
       }
       if(savedScene==current)Atomic(savedPath,utf.GetBytes(current));
       Diary("Aura 服务设备 "+controller.DeviceCount+" 个，已备份原灯效");
    }
    var target=AuraScene.Make(savedScene,b);
    var count=AuraScene.Groups(target);
    if(!Same(target,appliedScene)){
       string before=ReadScene();
       if(!Same(before,target)){
          if(appliedScene!=null&&!Same(before,appliedScene))throw new InvalidOperationException("其他程序已更改灯光，暂停输出");
          Atomic(appliedPath,utf.GetBytes(target));
          Assert(SendScene(target),"华硕服务未确认整机灯效");
       }
       appliedScene=target;
    }
    snap=new{sync=true,groups=count,devices=controller.DeviceCount,disabled=(bool?)null,expected=new string[0],missing=new string[0],error="",rows=new object[0]};
    return "华硕服务已回读 · "+count+" 个灯区 · "+(b[0]==5?"熄灯":b[0]==0?"常亮":b[0]==1?"呼吸":b[0]==6?"色彩循环":"彩虹");
 }
 static string ReadFixture(){
    return File.ReadAllText(AuraScene.FilePath);
 }
}
