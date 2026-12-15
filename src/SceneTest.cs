using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
class SceneTest{
 static string folder=AppDomain.CurrentDomain.BaseDirectory;
 static void Log(string s){File.AppendAllText(Path.Combine(folder,"AuraColor.log"),DateTime.Now.ToString("s")+" "+s+Environment.NewLine,Encoding.UTF8);}
 [STAThread]static void Main(string[] args){
 try{
    var orig=File.ReadAllText(AuraScene.FilePath);
    var test=AuraScene.Tint(orig,Color.FromArgb(200,68,8));
    var groups=AuraScene.Groups(orig);
    if(args.Length==1&&args[0]=="--offline"){
       Console.WriteLine("groups="+groups+" orig="+AuraScene.Signature(orig).Substring(0,43)+" new="+AuraScene.Signature(test).Substring(0,43));return;
    }
    if(MessageBox.Show("请先释放光栈的 Aura 接管。将备份当前常亮方案，让 "+groups+" 个灯区临时变成橙色约 6 秒，再尝试恢复原色。期间请勿修改奥创中心。继续吗？","光栈 · 整机换色测试",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    string backup=Path.Combine(folder,"AuraBefore-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".xml");
    using(var session=new AuraScene()){
       session.Connect();
       Log("devices="+session.DeviceCount+" groups="+groups);
       AuraScene.Check(orig==File.ReadAllText(AuraScene.FilePath),"原厂方案已变化，请重试");
       File.WriteAllText(backup,orig,new UTF8Encoding(false));
       Log("backup "+Path.GetFileName(backup));
       bool sent=false,changed=false,restored=false;
       try{
         session.Put(test);sent=true;Log("SetScript returned");
         changed=AuraScene.WaitFor(test,3500);Log("orange verified="+changed);
         Thread.Sleep(changed?5200:2500);
       }finally{
         if(sent){
           session.Put(orig);
           restored=AuraScene.WaitFor(orig,4500);
           Log("original verified="+restored);
         }
       }
       Log("visual="+MessageBox.Show((restored?"已读到原方案。":"未确认恢复，请在奥创中心选择常亮。")+"\n刚才主板、内存、风扇和显卡是否一起变为橙色？\n是 = 全部变色，否 = 只有部分变色，取消 = 没有变色或不确定。","光栈 · 观察结果",MessageBoxButtons.YesNoCancel));
    }
 }catch(Exception e){var x=e.GetBaseException();if(args.Length>0){Console.WriteLine(x.Message);Environment.ExitCode=1;return;}try{Log(x.HResult.ToString("X8")+" "+x.Message);}catch{}MessageBox.Show(x.Message+"\n如灯光未恢复，请在奥创中心选择静态灯效。","光栈 · 未完成");}
 }
}
