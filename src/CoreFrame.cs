using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

// Wire format observed on MasterLiquid Core LCD 6" (2516:023A, REV 0002).
// This codec only accepts landscape baseline JPEG. Never emit control or feature reports.
internal static class CoreFrame {
    public const int Size=1024, Header=24, Chunk=1000, Limit=126000;
    public static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    public static void Validate(byte[] jpeg){
        Check(jpeg!=null&&jpeg.Length>=32&&jpeg.Length<=Limit,"JPEG 超过当前试验范围");
        int end=jpeg.Length;
        Check(jpeg[0]==255&&jpeg[1]==216&&jpeg[2]==255&&jpeg[end-2]==255&&jpeg[end-1]==217,"JPEG 不完整");
        bool baseline=false;
        for(int i=2;i+9<end;){
            Check(jpeg[i]==255,"JPEG 段异常");
            int marker=jpeg[i+1],len=jpeg[i+2]*256+jpeg[i+3];
            Check(len>=2&&i+len+2<=end,"JPEG 段长度异常");
            if(marker==0xda)break;
            if(marker==0xc0){
                Check(len==17&&jpeg[i+4]==8&&jpeg[i+5]==1&&jpeg[i+6]==224&&jpeg[i+7]==3&&jpeg[i+8]==192&&jpeg[i+9]==3,"只接受 960 × 480 彩色 JPEG");
                baseline=true;
            }
            i+=2+len;
        }
        Check(baseline,"只接受基线 JPEG");
        using(var ms=new MemoryStream(jpeg))
        using(var im=Image.FromStream(ms,false,true)){
            Check(im.RawFormat.Guid==ImageFormat.Jpeg.Guid&&im.Width==960&&im.Height==480,"不是冷头原生尺寸");
            using(var bmp=new Bitmap(im))Check(bmp.Width==960,"JPEG 解码失败");
        }
    }
    public static IEnumerable<byte[]> Encode(byte[] jpeg,byte tag){
        Validate(jpeg);
        Check(tag<=59,"未知帧标记");
        int count=(jpeg.Length+Chunk-1)/Chunk;
        for(int i=0;i<count;i++){
            int n=Math.Min(Chunk,jpeg.Length-i*Chunk);
            byte[] report=new byte[Size];
            report[0]=31; report[1]=0x5c;
            report[2]=(byte)((n+20)>>8);report[3]=(byte)(n+20);
            report[4]=tag;report[6]=(byte)count;report[8]=(byte)i;report[9]=1;
            Buffer.BlockCopy(jpeg,i*Chunk,report,Header,n);
            yield return report;
        }
    }
}
