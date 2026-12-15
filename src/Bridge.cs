using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Text.RegularExpressions;
partial class Desk {
 static string Core(string mode, byte[] body){
  string node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"nodejs\node.exe");
  if(!File.Exists(node))node=@"C:\Program Files\WindowsApps\OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt\dependencies\node\bin\node.exe";
  Assert(File.Exists(node),"需要 x64 Node.js 22 或 24，也可使用图片交接");
  Assert(File.Exists(@"E:\MasterControl\MasterControl\resources\build\Release\mcsdk-api.node"),"没有找到 MasterCTRL SDK");
  string color="#69eed2";
  if(mode=="photo"||mode=="live"){
   Assert(body.Length>7,"图片缺失");
   color=Encoding.ASCII.GetString(body,0,7);
   Assert(Regex.IsMatch(color,"^#[a-fA-F0-9]{6}$"),"色值无效");
   using(var img=Image.FromStream(new MemoryStream(body,7,body.Length-7))){
    Assert(img.Width==960&&img.Height==480,"图片必须为 960 × 480");
    img.Save(Path.Combine(home,"pending.png"),ImageFormat.Png);
   }
  }
  var start=new ProcessStartInfo(node,"- "+mode+" "+color){UseShellExecute=false,WorkingDirectory=home,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
  start.EnvironmentVariables.Remove("NODE_OPTIONS");start.EnvironmentVariables.Remove("NODE_PATH");
  using(var p=Process.Start(start)){
   var stdout=p.StandardOutput.ReadToEndAsync();p.StandardError.ReadToEndAsync();
   using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("core"))src.CopyTo(p.StandardInput.BaseStream);
   p.StandardInput.BaseStream.Flush();p.StandardInput.Close();
   if(!p.WaitForExit(7300)){p.Kill();throw new Exception("酷冷服务超时，请核对实屏");}
   switch(Regex.Match(stdout.Result,@"LUMA=([A-Z_]+)").Groups[1].Value){
    case "OK":return "已收到酷冷布局回读，请核对实屏";
    case "READY":return "酷冷服务在线，已读取 Core LCD 布局";
    case "OFFLINE":throw new Exception("酷冷服务未连接。请启动 MasterCTRL 后重试，或使用图片交接");
    case "NO_LCD":throw new Exception("未读到唯一匹配的 Core LCD，未写入");
    case "NO_BACKUP":throw new Exception("尚未备份原布局");
    case "UNCONFIRMED":throw new Exception("未能确认布局，请核对实屏，必要时恢复原布局");
    default:throw new Exception("厂商接口不可用或设备不匹配，可改用图片交接");
   }
  }
 }
}