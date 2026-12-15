using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;

// Core LCD 6-inch: allow only the two display operations verified against the trace.
// No persistent settings, brightness, fan, pump, firmware or arbitrary commands.
internal static class DisplayMode {
    static void Require(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static byte[] Make(byte id,string payload){
        byte[] raw=Encoding.ASCII.GetBytes(payload);
        int n=raw.Length+5;
        Require(n<500,"控制报文过长");
        var body=new List<byte>{(byte)(n>>8),(byte)n};
        body.AddRange(raw);
        body.Add((byte)(body.Sum(x=>(int)x)&255));
        var r=new byte[1024];int k=0;
        r[k++]=id;r[k++]=0x5a;
        foreach(byte v in body){
            Require(v!=0x5a,"未验证的转义值，拒绝发送");
            r[k++]=v;
            if(v==0x5b)r[k++]=2;
        }
        r[k]=0x5a;
        return r;
    }
    internal static byte[] Query(){return Make(30,"POST param 1\r\n");}
    internal static byte[] Enable(long utc){
        string sec=utc.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Require(sec.Length==10&&utc>0,"请检查电脑时间");
        return Make(30,"POST realtimeDisplay 1\r\nSeqNumber=43\r\nDate="+sec+
           "\r\nContentType=json\r\nContentLength=15\r\n\r\n{\"enable\":true}");
    }
    static string Read(byte[] r,int ack){
        Require(r!=null&&r.Length==1024&&r[0]==32&&r[1]==0x5a,"收到未知的冷头应答");
        var body=new List<byte>();
        int k=2;
        while(k<r.Length&&r[k]!=0x5a){
            byte v=r[k++];
            if(v==0x5b)Require(k<r.Length&&r[k++]==2,"冷头应答转义无效");
            body.Add(v);
        }
        Require(k<r.Length&&body.Count>=4&&body[0]*256+body[1]==body.Count+2,"冷头应答长度不符");
        Require((body.Take(body.Count-1).Sum(x=>(int)x)&255)==body.Last(),"冷头应答校验失败");
        string s=Encoding.ASCII.GetString(body.ToArray(),2,body.Count-3);
        string prefix="1 200\r\nAckNumber="+ack+"\r\n";
        Require(s.StartsWith(prefix,StringComparison.Ordinal),"冷头返回异常状态或应答编号不符");
        return s.Substring(prefix.Length);
    }
    internal static bool IsOn(byte[] response){
        string text=Read(response,1);
        int pos=text.IndexOf("\r\n\r\n",StringComparison.Ordinal);
        Require(pos>0,"缺少冷头状态");
        string payload=text.Substring(pos+4);
        Require(text.Substring(0,pos)=="ContentType=json\r\nContentLength="+payload.Length,"冷头状态内容长度不符");
        var values=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(payload);
        object value;
        Require(values!=null&&values.ContainsKey("realtimeDisplay"),"未收到实时显示状态");
        value=values["realtimeDisplay"];
        Require(value is int&&((int)value==0||(int)value==1),"实时显示状态无效");
        return (int)value==1;
    }
    internal static void Activate(Func<byte[],byte[]> exchange,Func<long> now,Action<int> wait,Action<string> log){
        log("查询实时显示状态");
        if(IsOn(exchange(Query()))){log("回读 realtimeDisplay=1，已就绪");return;}
        log("回读 realtimeDisplay=0，申请开启");
        wait(70);
        Require(Read(exchange(Enable(now())),44)=="\r\n","模式切换应答异常");
        log("收到模式切换 ACK 44");
        wait(220);
        Require(IsOn(exchange(Query())),"冷头仍未进入实时显示模式，已停止传图");
        log("确认 realtimeDisplay=1");
        wait(1120);
    }
    // Dry-run fixtures never touch a device.
    internal static byte[] MockStatus(bool on){
        string json="{\"realtimeDisplay\":"+(on?1:0)+"}";
        return Make(32,"1 200\r\nAckNumber=1\r\nContentType=json\r\nContentLength="+json.Length+"\r\n\r\n"+json);
    }
    internal static byte[] MockOK(){return Make(32,"1 200\r\nAckNumber=44\r\n\r\n");}
}
