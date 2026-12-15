using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// Used by both HID and the asynchronous-file regression test.
static class ReportIO {
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool CancelIoEx(SafeFileHandle h,IntPtr request);
    static void Wait(FileStream io,IAsyncResult op,int timeout,bool input){
        // EndWrite/EndRead owns the .NET Framework FileStreamAsyncResult event.
        // Disposing AsyncWaitHandle here invalidates it before EndWrite waits.
        if(op.IsCompleted||op.AsyncWaitHandle.WaitOne(timeout))return;
        CancelIoEx(io.SafeFileHandle,IntPtr.Zero);
        if(op.IsCompleted||op.AsyncWaitHandle.WaitOne(500)){
            try{if(input)io.EndRead(op);else io.EndWrite(op);}catch(IOException){}catch(OperationCanceledException){}
        }
        throw new TimeoutException(input?"等待冷头应答超时":"冷头 USB 写入超时");
    }
    internal static void Write(FileStream io,byte[] b){
        if(b==null||b.Length!=1024)throw new InvalidDataException("HID 报告必须为 1024 字节");
        var op=io.BeginWrite(b,0,b.Length,null,null);
        Wait(io,op,500,false);
        io.EndWrite(op);
    }
    internal static int Read(FileStream io,byte[] b,int timeout){
        var op=io.BeginRead(b,0,b.Length,null,null);
        Wait(io,op,timeout,true);
        return io.EndRead(op);
    }
}
