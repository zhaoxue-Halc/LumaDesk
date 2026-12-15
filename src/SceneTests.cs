using System;
using System.IO;
using System.Xml;
using System.Linq;
using System.Drawing;
class CheckScenes{
 static string Norm(string s){var d=new XmlDocument{XmlResolver=null};d.LoadXml(s);return d.OuterXml;}
 static void Diff(string g,string r,string label){if(g==r)return;int i=0;while(i<Math.Min(g.Length,r.Length)&&g[i]==r[i])i++;int j=Math.Max(0,i-26);Console.WriteLine(label+" "+i+" "+g.Substring(j,Math.Min(105,g.Length-j))+" vs "+r.Substring(j,Math.Min(105,r.Length-j)));Environment.ExitCode=1;}
 static void Main(string[] args){
  try{
   string st=File.ReadAllText(args[0]),rb=File.ReadAllText(args[1]);var source=AuraScene.Mapping(st);
   var generated=AuraScene.Make(st,new byte[]{3,0,0,0,30,100});
   string g=Norm(generated),r=Norm(rb);
   if(g!=r){
      int i=0;while(i<Math.Min(g.Length,r.Length)&&g[i]==r[i])i++;
      Console.WriteLine("DIFF "+i+" "+g.Substring(Math.Max(0,i-18),Math.Min(115,g.Length-Math.Max(0,i-18)))+" vs "+r.Substring(Math.Max(0,i-18),Math.Min(115,r.Length-Math.Max(0,i-18))));
      Environment.ExitCode=1;
   }else Console.WriteLine("PASS rainbow matches OEM XML");
   foreach(string f in args)foreach(byte fx in new byte[]{0,1,3,5,6}){
       var result=AuraScene.Make(File.ReadAllText(f),new byte[]{fx,200,68,8,30,100});
       if(AuraScene.Mapping(result)!=source)throw new Exception("mapping changed");
       if(fx==0&&Norm(result)!=Norm(AuraScene.Tint(st,Color.FromArgb(200,68,8))))Diff(Norm(result),Norm(AuraScene.Tint(st,Color.FromArgb(200,68,8))),"static "+f);
       if(fx==1&&args.Length>=3)Diff(Norm(result),Norm(AuraScene.Tint(File.ReadAllText(args[2]),Color.FromArgb(200,68,8))),"breath "+f);
       if(fx==6&&args.Length>=4)Diff(Norm(result),Norm(File.ReadAllText(args[3])),"cycle "+f);
       if(fx==5&&AuraScene.Parse(result).SelectNodes("//initColor[lightness!=0]").Count!=0)throw new Exception("not black");
   }
   Console.WriteLine("Completed static, breathing, rainbow, dark from all inputs");
  }catch(Exception e){Environment.ExitCode=1;Console.WriteLine(e.GetType().Name+" "+e.Message);}
 }
}
