// Deterministic, local artwork at the device's native aspect ratio.
const papers=new Map(), series={};
function mixHex(a,b,k){return '#'+[1,3,5].map(i=>Math.round(parseInt(a.slice(i,i+2),16)*(1-k)+k*parseInt(b.slice(i,i+2),16)).toString(16).padStart(2,'0')).join('')}
function paper(c,w,h,n,tint){
 const id=[w,h,n,tint].join(':');if(papers.has(id)){c.drawImage(papers.get(id),0,0);return}
 const a=canvas();a.width=w;a.height=h;let g=a.getContext('2d'),seed=49971+n;
 const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
 const tall=w<h,u=Math.min(w,h),x=w*(tall?.54:.71),y=h*(tall?.304:.328),R=u*(tall?.24:.224);
 const ink='#080b17',hi=mixHex(tint,'#fff3e6',.74),dusk=mixHex(tint,ink,.72);
 const dot=(a,b,r,co)=>{g.beginPath();g.arc(a,b,r,0,Math.PI*2);g.fillStyle=co;g.fill()};
 let sky=g.createLinearGradient(0,0,0,h);
 [[0,ink],[.28,dusk],[tall?.4:.558,mixHex(tint,ink,n===0?.15:.47)],[.79,ink],[1,'#040510']].forEach(([k,v])=>sky.addColorStop(k,v));g.fillStyle=sky;g.fillRect(0,0,w,h);
 const bloom=(r,color)=>{let halo=g.createRadialGradient(x,y,0,x,y,r);halo.addColorStop(0,color);halo.addColorStop(1,tint+'00');g.fillStyle=halo;g.fillRect(0,0,w,h)};
 bloom(R*2.6,tint+'cf');
 for(let i=0;i<550;i++){let px=rand()*w,py=rand()*h*.53;g.globalAlpha=rand()*.8;dot(px,py,(.25+Math.pow(rand(),5)*1.45)*u/520,'#fff')}
 g.globalAlpha=1;
 if(n===1){
  for(let i=0;i<260;i++){
   let k=i/260;g.beginPath();g.moveTo(0,h*(-.21+k*.7));g.bezierCurveTo(w*.47,h*(.59-k*.18),w*.53,h*(-.1+k*.36),w,h*(-.15+k*.45));g.strokeStyle=(i<165?tint:'#6594ff')+'28';g.lineWidth=u*.006;g.stroke()
  }
 }else if(n===3){
  g.strokeStyle=tint+'45';g.lineWidth=1;
  for(let i=0;i<w+h;i+=u*.063){g.beginPath();g.moveTo(i,0);g.lineTo(i,h);g.moveTo(0,i);g.lineTo(w,i);g.stroke()}
  for(let i=0;i<36;i++){g.beginPath();g.ellipse(x,y,R*1.36,R*(.2+.48*Math.sin(i/35*Math.PI)),i*.09,0,Math.PI*2);g.strokeStyle=tint+'a0';g.stroke()}
 }else{
  if(n!==4){
   let sun=g.createLinearGradient(0,y-R,0,y+R);sun.addColorStop(0,hi);sun.addColorStop(1,tint);
   g.shadowColor=tint;g.shadowBlur=.14*u;dot(x,y,R,sun);g.shadowBlur=0;
   if(n===2){dot(x,y,R*.97,ink);for(let i=0;i<60;i++){g.beginPath();g.ellipse(x,y,R*(1.3+i/44),R*(.08+i/310),-.32,0,Math.PI*2);g.strokeStyle=i%5===0?hi+'aa':tint+'51';g.lineWidth=u*.002;g.stroke()}}
   if(n===0){for(let i=0;i<8;i++)rect(g,x-R,y+R*i*.118,R*2,R*(i+1)*.005,0,'#31152e46')}
  }
 }
 if(n!==2&&n!==3){
  for(let i=0;i<7;i++){
   let base=(tall?.382:.49)+i*(tall?.04:.052),levels=Array.from({length:7},()=>rand()*6),slope=rand()*6;
   const ridge=t=>base+(n===4?.13:.046)*Math.sin(7*t+slope)+(n===4?0:levels.reduce((v,z,k)=>v+Math.sin(2**k*13*t+z)*.038/(1.66**k),0));
   let col=mixHex(tint,ink,.44+i*.089);g.fillStyle=col;g.beginPath();g.moveTo(0,h);
   for(let j=0;j<=w;j+=1)g.lineTo(j,h*ridge(j/w));
   g.lineTo(w,h);g.fill();
   if(n===5&&i>0)for(let j=0;j<250;j++){let tx=w*rand(),ty=h*ridge(tx/w),th=u*rand()*.12;g.beginPath();g.moveTo(tx,ty-th);g.lineTo(tx+th*.17,ty+6);g.lineTo(tx-th*.17,ty+6);g.fill()}
   if(n===4)for(let k=0;k<13;k++){g.beginPath();for(let j=0;j<w;j+=2)g.lineTo(j,h*(ridge(j/w)+k*.007));g.strokeStyle=hi+'35';g.stroke()}
  }
 }
 let fade=g.createLinearGradient(0,0,tall?0:w,h*(tall?1:.1));fade.addColorStop(0,ink+'ba');fade.addColorStop(.45,ink+'12');fade.addColorStop(1,ink+'00');g.fillStyle=fade;g.fillRect(0,0,w,h);
 let shade=g.createLinearGradient(0,h*.48,0,h);shade.addColorStop(0,ink+'00');shade.addColorStop(1,ink+'fc');g.fillStyle=shade;g.fillRect(0,0,w,h);
 if(papers.size>18)papers.delete(papers.keys().next().value);papers.set(id,a);c.drawImage(a,0,0)
}
function sample(d){
 for(const k of Object.keys(metrics)){let a=series[k]??=[];a.push(Number.isFinite(d[k])?d[k]:null);if(a.length>56)a.shift()}
}
function instrument(c,t,W,H,a,fg,l,val,desc,q){
 let D=Math.min(W,H),s=l.scale/100;
 rect(c,0,0,W,H,.10*D,'#0a0e1bbd');c.strokeStyle='#ffffff27';c.lineWidth=1;c.strokeRect(0,0,W,H);
 let left=W*.085;c.textBaseline='middle';c.textAlign='left';c.fillStyle=a;
 c.font='600 '+Math.min(H*.135,W*.094)*s+'px "Segoe UI",sans-serif';c.fillText(desc,left,H*.2,W*.84);
 c.fillStyle=fg;c.font='600 '+H*.273*s+'px "'+fonts[l.font]+'",sans-serif';c.fillText(val,left,H*.48,W*.84);
 if(t==='segments'){
   let w=W*.83/24;for(let j=0;j<24;j++)rect(c,left+w*j,.73*H,w*.72,.118*H,1,j<q*24?a:'#ffffff26');
 }else{
   let list=series[l.key]||[],m=l.key==='power'?600:100;
   let x=i=>left+W*.83*(i+56-list.length)/55,y=v=>H*(.895-.237*clamp(v/m,0,1));
   rect(c,left,H*.9,W*.83,1,0,'#ffffff33');c.lineWidth=D*.018;c.strokeStyle=a;c.beginPath();
   list.forEach((v,i)=>{if(v!=null){if(list[i-1]==null)c.moveTo(x(i),y(v));else c.lineTo(x(i),y(v))}});c.stroke();
   if(list.at(-1)!=null){c.fillStyle=a;c.beginPath();c.arc(x(list.length-1),y(list.at(-1)),D*.026,0,Math.PI*2);c.fill()}
 }
}
