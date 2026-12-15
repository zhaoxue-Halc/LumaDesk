using System;
using System.IO;
using System.Linq;
class TransportTests {
 static int Main(string[] args){
   using(var fs=File.OpenRead(args[0]))
   using(var reader=new BinaryReader(fs))
   using(var io=new FileStream(Path.Combine(Path.GetTempPath(),"Luma-io-"+Guid.NewGuid().ToString("N")+".tmp"),FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,1,FileOptions.Asynchronous|FileOptions.DeleteOnClose)){
      if(reader.ReadUInt32()!=0xa1b2c3d4)throw new InvalidDataException();
      fs.Position=24;
      int count=0;
      while(fs.Position<fs.Length){
         fs.Position+=8;int size=reader.ReadInt32();fs.Position+=4;
         if(size!=1051)throw new InvalidDataException();
         var raw=reader.ReadBytes(size);var payload=raw.Skip(BitConverter.ToUInt16(raw,0)).ToArray();
         if(payload.Length!=1024||payload[0]!=31)throw new InvalidDataException();
         ReportIO.Write(io,payload);count++;
      }
      io.Flush();if(count==0||io.Length!=1024L*count)throw new IOException("size");
      fs.Position=24;io.Position=0;
      for(int i=0;i<count;i++){
         fs.Position+=16+27;
         byte[] check=new byte[1024];
         if(ReportIO.Read(io,check,500)!=1024||!check.SequenceEqual(reader.ReadBytes(1024)))throw new IOException("mismatch");
      }
      Console.WriteLine("PASS asynchronous FileStream write+read: "+count+" packets, "+io.Length+" bytes equal");
   }
   return 0;
 }
}
