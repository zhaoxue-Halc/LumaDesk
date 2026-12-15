using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
class ModeTests {
    static void Must(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static void Reject(Action test,string name){
        try{test();}catch(InvalidDataException){return;}
        throw new Exception("unexpected accept: "+name);
    }
    static int Main(string[] args){
        var op=new List<byte[]>();
        long t=0;
        using(var f=File.OpenRead(args[0]))
        using(var r=new BinaryReader(f)){
            Must(r.ReadUInt32()==0xa1b2c3d4,"pcap");f.Position=24;
            while(f.Position<f.Length&&op.Count<6){
                uint sec=r.ReadUInt32();f.Position+=4;
                int size=r.ReadInt32();f.Position+=4;
                Must(size>=27&&size<=4096,"size");var record=r.ReadBytes(size);
                var p=record.Skip(BitConverter.ToUInt16(record,0)).ToArray();
                if(record[22]==1&&p.Length==1024&&(p[0]==30||p[0]==32)){
                    if(op.Count==2)t=sec;
                    op.Add(p);
                }
            }
        }
        Must(op.Count==6,"missing mode negotiation");
        int n=0;
        DisplayMode.Activate(p=>{
            Must(p.SequenceEqual(op[n]),"outgoing report mismatch "+n);
            n+=2;return op[n-1];
        },()=>t,ms=>{},Console.WriteLine);
        Must(n==6,"not all responses consumed");
        int queries=0;
        DisplayMode.Activate(p=>{queries++; Must(p.SequenceEqual(op[0]),"already active");return op[5];},()=>t,ms=>{},s=>{});
        Must(queries==1,"extra command");
        byte[] bad=(byte[])op[5].Clone();bad[120]^=1;
        Reject(()=>DisplayMode.IsOn(bad),"bad checksum");
        Reject(()=>DisplayMode.IsOn(new byte[0]),"truncated");
        bad=(byte[])op[1].Clone();bad[0]=31;
        Reject(()=>DisplayMode.IsOn(bad),"report mismatch");
        int i=0;
        Reject(()=>DisplayMode.Activate(p=>++i==2?op[3]:op[1],()=>t,ms=>{},s=>{}),"still logo");
        Reject(()=>DisplayMode.Activate(p=>op[1],()=>t,ms=>{},s=>{}),"wrong ACK");
        Console.WriteLine("PASS 3 generated commands byte-equal, 3 actual responses verified. Ready, bad ACK, malformed and failed mode tests passed.");
        return 0;
    }
}
