using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Drawing;
using System.Drawing.Imaging;
class VerifyCapture {
    static int Main(string[] args){
        try{Run(args);return 0;}catch(Exception ex){Console.WriteLine("FAIL "+ex.Message);return 1;}
    }
    static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static void Run(string[] args){
        if(args.Length<1)throw new Exception("VerifyCapture.exe <LumaProbe.pcap> [first-frame.jpg]");
        var reports=new List<byte[]>();
        var pictures=new HashSet<string>();
        var jpg=new MemoryStream();
        int total=0,frames=0,min=int.MaxValue,max=0,address=-1,bus=-1,firstTag=-1,changed=0;
        string previous=null;double first=0,last=0;
        using(var sha=SHA256.Create())
        using(var fs=File.OpenRead(args[0]))
        using(var reader=new BinaryReader(fs)){
            var hdr=reader.ReadBytes(24);
            Check(BitConverter.ToUInt32(hdr,0)==0xa1b2c3d4&&BitConverter.ToInt32(hdr,20)==249,"USBPcap 格式不符");
            while(fs.Position<fs.Length){
                double time=reader.ReadUInt32()+reader.ReadUInt32()/1e6;
                int size=reader.ReadInt32();
                Check(size==reader.ReadInt32()&&size>=27&&size<65536,"记录长度不符");
                byte[] r=reader.ReadBytes(size);
                Check(r.Length==size,"截断");
                int h=BitConverter.ToUInt16(r,0);
                if(total==0){bus=BitConverter.ToUInt16(r,17);address=BitConverter.ToUInt16(r,19);}
                Check(bus==BitConverter.ToUInt16(r,17)&&address==BitConverter.ToUInt16(r,19),"多个设备");
                if(h<27||size!=h+1024||r[21]!=1||r[22]!=1||r[h]!=31||r[h+1]!=92)continue;
                byte[] packet=r.Skip(h).ToArray();
                int len=packet[2]*256+packet[3]-20;
                Check(len>=1&&len<=1000&&packet[8]==reports.Count,"片序或片长不符");
                if(reports.Count==0){if(total==0)first=time;last=time;}
                reports.Add(packet);total++;jpg.Write(packet,24,len);
                if(reports.Count!=reports[0][6])continue;
                var image=jpg.ToArray();
                var result=CoreFrame.Encode(image,reports[0][4]).ToList();
                Check(result.Count==reports.Count,"分包数不符");
                for(int i=0;i<result.Count;i++)Check(result[i].SequenceEqual(reports[i]),"逐字节比对失败 "+total);
                if(frames==0&&args.Length==2)File.WriteAllBytes(args[1],image);
                string key=Convert.ToBase64String(sha.ComputeHash(image));
                if(previous==key&&firstTag!=reports[0][4])changed++;
                firstTag=reports[0][4];previous=key;
                pictures.Add(key);min=Math.Min(min,image.Length);max=Math.Max(max,image.Length);
                frames++;reports.Clear();jpg.SetLength(0);
            }
        }
        Check(frames>0&&reports.Count==0,"没有完整帧或有残留");
        Console.WriteLine("PASS {0} frames, {1} unique, {2} packets, {3} bytes equal. JPEG {4}..{5}, fps {6:F3}, repeat image with changed tag {7}",frames,pictures.Count,total,total*1024L,min,max,(frames-1)/(last-first),changed);
    }
}
