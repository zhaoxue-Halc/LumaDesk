using System;
using System.IO;
using System.Text;
using System.ServiceProcess;
using System.Windows.Forms;
using System.Runtime.InteropServices;
[ComImport,Guid("816e764a-7763-4435-8c15-a42b6c8eba9b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMbLed {void Enumerate2([MarshalAs(UnmanagedType.Struct)]out object items,ref uint count);}
[ComImport,Guid("f2c8d5b4-3854-4325-8a4f-fd7c5072e3b9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMemLed {void Enumerate(IntPtr x,IntPtr c);void Enumerate2([MarshalAs(UnmanagedType.Struct)]out object items,ref uint count);}
[ComImport,Guid("61711778-ab59-4026-89e8-7a63422c29c2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IRgb {void GetCapability([MarshalAs(UnmanagedType.BStr)]out string s);}
class Test{
 static void Log(string msg){File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AuraCheck.log"),msg+Environment.NewLine,Encoding.UTF8);}
 [STAThread]static void Main(){
 Log(DateTime.Now.ToString("s")+" read-only x"+(IntPtr.Size*8));
 foreach(var name in new[]{"LightingService","SONiXDDRService"})try{using(var srv=new ServiceController(name)){Log(name+" "+srv.Status);}}catch(Exception ex){Log(name+" "+ex.Message);}
 try{
 dynamic sdk=Activator.CreateInstance(Type.GetTypeFromProgID("Aura.SDK.1"));
 foreach(dynamic device in sdk.Enumerate(0u))Log("SDK "+device.Type+" "+device.Name+" x"+device.Lights.Count);
 }catch(Exception e){Log("SDK "+e.Message);}
 try{
 object service=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("95775dc4-77aa-4e94-8cf6-68267eef1856")));
 foreach(string prop in new[]{"get_QueryAllDeviceStatus","get_QueryAllDeviceCap","get_QueryAllDevice","get_AuraExclusive_Status"})try{
  var f=Convert.ToString(service.GetType().InvokeMember(prop,System.Reflection.BindingFlags.InvokeMethod,null,service,new object[0]));
  Log(prop+" "+f.Length+" "+f.Substring(0,Math.Min(400,f.Length)));
 }catch(Exception e){Log(prop+" "+e.GetBaseException().Message);}
 }catch(Exception e){Log("Service "+e.Message);}
 foreach(string guid in new[]{"e7c8da76-c9b9-4297-8681-dd878330afe7","4bbabbfe-17ca-4afa-8959-3b1defc4421d"})try{
 Log("HAL "+guid);var obj=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(guid))); Log("Connected"); object items;uint count=0;
 if(guid[0]=='e')((IMbLed)obj).Enumerate2(out items,ref count);else ((IMemLed)obj).Enumerate2(out items,ref count);
 Log("COUNT "+count+" "+(items==null?"empty":items.GetType().Name));if(items is Array)foreach(var d in (Array)items){string s;((IRgb)d).GetCapability(out s);Log(s.Substring(0,Math.Min(6000,s.Length)));}
 }catch(Exception e){Log("RESULT "+e.HResult+" "+e.Message);}
 MessageBox.Show("检测结束。结果已写入同目录 AuraCheck.log。没有更改灯光。","光栈 · 只读检测");
 }
}
