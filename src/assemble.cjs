// Assemble an offline document without a bundler or network dependencies.
const fs=require('fs'),path=require('path');
const read=f=>fs.readFileSync(path.join(__dirname,'studio',f),'utf8').replace(/\r\n/g,'\n');
let s=read('Shell.html');
function sub(before,after){
 if(!s.includes(before))throw Error('Missing anchor: '+before);
 s=s.replace(before,()=>after)
}
sub('</style>', read('style.css')+'\n</style>');
sub('LUMA DESK · 0.5','LUMA DESK  /  06');
sub('<div class="row"><button id="tab0">','<nav><button id="sceneTab">场景台</button><button id="tab0">');
sub('统一灯效</button></div>','统一灯效</button></nav><button id="manual" hidden></button>');
sub('<div id="stage">',read('home.html').replace('<main id="home">','<main hidden id="home">')+'\n<div id="stage">');
sub("types={time:", "types={trace:'趋势图',segments:'分段条',time:");
sub('function valid(s){','function validDesign(s){');
sub('const $=id=>',read('scenes.js')+'\nconst $=id=>');
sub('function artwork(c,w,h,p){',read('art.js')+'\nfunction artwork(c,w,h,p){\n if(p.art!=null){paper(c,w,h,p.art,p.accent);return}');
sub("if(t==='image'){let im=", "if(t==='trace'||t==='segments')instrument(c,t,W,H,a,fg,l,val,desc,q);\n else if(t==='image'){let im=");
sub("let v=['ring','bar','value'].includes(l.type)", "let v=['ring','bar','value','trace','segments'].includes(l.type)");
sub("['value','bar','ring'].includes(l.type)","['value','bar','ring','trace','segments'].includes(l.type)");
sub("function draw(){","function draw(){if(home)return;");
sub("function refresh(){","function refresh(){if(home){syncClock();return}");
sub("onclick=()=>{sel=-1;tab=i;","onclick=()=>{leaveHome();sel=-1;tab=i;");
sub("document.onkeydown=e=>{","document.onkeydown=e=>{if(home)return;");
sub("P().img=k;P().bg=5","P().img=k;P().bg=5;delete P().art");
sub("()=>change(()=>p.bg=i)", "()=>change(()=>{p.bg=i;delete p.art})");
sub("p.bg===i?'on':''","p.art==null&&p.bg===i?'on':''");
sub("if(p.bg===5){field", "if(p.art==null&&p.bg===5){field");
sub("hr(b);g=grid(b);pal.forEach", "hr(b);h(b,'光栈画布');g=grid(b);editions.forEach(([n],i)=>{let b=btn(g,n,()=>change(()=>{p.art=i;p.bg=0;p.accent=skin(i)}),'tile '+(p.art===i?'on':''));let c=canvas();c.width=192;c.height=92;paper(c.getContext('2d'),192,92,i,skin(i));b.style.backgroundImage='linear-gradient(#0002,#0008),url('+c.toDataURL()+')'});hr(b);g=grid(b);pal.forEach");
sub('!S.panels.some(p=>p.img===k&&p.bg===5||p.layers.some(l=>l.img===k))','!used(S,k)');
sub("if(!valid(JSON.parse(s)))","if(new TextEncoder().encode(s).length>13900000||!valid(JSON.parse(s)))");
sub("S=s;sel=-1;cache.clear()", "S=s;sel=-1;cache.clear();if(home)choose('live');syncClock()");
sub("data=JSON.parse(await api('status'));","data=JSON.parse(await api('status'));sample(data);");
sub("async function init(){",read('home.js')+'\nasync function init(){');
sub("try{let s=native?await api('load')", "let fresh=false;try{let s=native?await api('load')");
sub("if(s){let o=JSON.parse(s);","fresh=!s;if(s){let o=JSON.parse(s);");
sub('refresh();report();poll();new ResizeObserver(draw)',"if(!native){demoData();$('quit').hidden=$('stop').hidden=true}setupHome();goHome(fresh);report();poll();new ResizeObserver(draw)");
sub('setInterval(()=>{if(alive&&tab!==2)draw()},1000)',"setInterval(()=>{if(!native)demoData();if(alive&&tab!==2)draw()},1000)");
sub("let sceneKey=\"\",settleUntil=0,version=-1","let minute='',base=null,lastSample=0,sceneKey='',settleUntil=0,version=-1");
sub('if(packet.revision!==version){','const clock=new Date().toTimeString().slice(0,5);if(packet.revision!==version||clock!==minute){');
sub("const text=await api('load'),next=text?JSON.parse(text):defaults();","if(packet.revision!==version||!base){const text=await api('load');base=text?JSON.parse(text):defaults()}if(!valid(base))throw Error('方案无效');const next=effective(base);");
sub('S=next;version=packet.revision','S=next;version=packet.revision;minute=clock');
sub('data=JSON.parse(packet.stats);mask=packet.mask',"data=JSON.parse(packet.stats);if(Date.now()-lastSample>=1000){sample(data);lastSample=Date.now()}mask=packet.mask");
sub("function goHome(fresh=false){",`function demoData(){
 const values=t=>({cpu:28+13*Math.sin(t*1.88)+8*Math.cos(t*.46),gpu:71+15*Math.cos(t*.92),gt:57+7*Math.cos(t*.55),ct:47+5*Math.sin(t*.23),power:170+65*Math.cos(t*.7),ram:46,vram:39});
 let t=Math.floor(now());if(!series.cpu)for(let i=55;i>0;i--)sample(values(t-i));data=values(t);sample(data)
}
function goHome(fresh=false){`);
sub("let r=S.rgb,whole=native&&serviceMode(r);","let r=S.rgb,whole=serviceMode(r);");
sub("if(native){\n h(a,'控制方式');","{\n h(a,'控制方式');");
sub("if(i===2){if(!confirm('允许控制所有 Aura 同步设备？", "if(i===2&&!native)return notice('离线模式提供灯效预览，请在 Windows 版输出');\n if(i===2){if(!confirm('允许控制所有 Aura 同步设备？");
sub("rgbOn?'释放灯光':whole?", "!native?'离线预览':rgbOn?'释放灯光':whole?");
sub("if(serviceMode(S.rgb)){\n  if(ar.sync)", "if(serviceMode(S.rgb)){\n  if(ar.sync)");

fs.writeFileSync(path.join(__dirname,'Studio.html'),s);

