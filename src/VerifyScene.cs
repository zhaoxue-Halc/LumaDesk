using System;
using System.Xml;
using System.IO;
using System.Drawing;
using System.Linq;
class VerifyScene {
 static void Reject(string s){
   try{AuraScene.Tint(s,Color.White);}
   catch(InvalidOperationException){return;}
   throw new Exception("accepted unsafe layout");
 }
 static void Main(){try{Run();}catch(Exception ex){Console.WriteLine(ex.Message);Environment.ExitCode=1;}} static void Run(){
    string orig=File.ReadAllText(AuraScene.FilePath);
    var n=AuraScene.Groups(orig);
    foreach(var c in new[]{Color.Red,Color.Black,Color.White,Color.Lime,Color.Blue,Color.FromArgb(120,70,20)}){
       var s=AuraScene.Tint(orig,c);var x=AuraScene.Static(s);var before=AuraScene.Static(orig);
       if(AuraScene.Groups(s)!=n||AuraScene.Signature(s)!=AuraScene.Signature(AuraScene.Tint(s,c)))throw new Exception("inconsistent");
       var a=before.SelectNodes("/root/effectList/effect/initColor");var b=x.SelectNodes("/root/effectList/effect/initColor");
       for(int i=n-1;i>=0;i--){if(b[i].InnerText.Trim().Replace(" ","")!=b[0].InnerText.Trim().Replace(" ",""))throw new Exception("uneven");var node=b[i];node.InnerXml=a[i].InnerXml;}
       if(x.OuterXml!=before.OuterXml)throw new Exception("mapping changed");
    }
    Reject(orig.Replace("ConstantWave","Breathing"));
    Reject(orig.Replace("StaticSingleEff1","StaticSingleEff0"));
    Reject(orig.Replace("AuraSync","Unknown"));
    Console.WriteLine("PASS: "+n+" zones, 6 colors, mapping unchanged, 3 rejected inputs");
 }
}



