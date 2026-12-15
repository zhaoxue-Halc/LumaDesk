let home=false,source='live',draft=null,chosen=[true,true,true],touched=false,editingPlan=[];
const displayNames=['水冷屏','机箱屏','整机灯效'];
function goHome(fresh=false){
 home=true;$('stage').hidden=true;$('home').hidden=false;
 $('sceneTab').classList.add('on');for(let i=0;i<3;i++)$('tab'+i).classList.remove('on');
 choose(fresh?'p0':'live')
}
function leaveHome(){
 home=false;$('stage').hidden=false;$('home').hidden=true;$('sceneTab').classList.remove('on')
}
function selectSource(key){
 if(key==='live')return sceneCopy(S,'当前设计');
 if(key==='auto')return scheduled(S);
 if(key[0]==='p')return factory(+key[1],S);
 return S.book?.find(x=>x.id===key)
}
function palette(cols){
 let wrap=$('palette');wrap.replaceChildren();
 for(let col of cols){let b=btn(wrap,'',()=>tune(col),'disc');b.style.background=col;b.title=col;b.setAttribute('aria-label',col)}
}
function tune(col){
 if(!hex(col)){notice('请使用 #RRGGBB 格式');$('hex').value=draft.rgb.a;return}
 draft.rgb.a=col;draft.panels.forEach(p=>p.accent=col);$('hex').value=col.toUpperCase();$('tint').value=col;
 touched=true;previewAll()
}
function choose(key){
 let obj=selectSource(key);if(!obj){key='live';obj=selectSource(key)}
 draft=copy(obj);source=key;touched=false;
 $('sceneTitle').textContent=draft.name;$('eyebrow').textContent=key[0]==='p'?editions[+key[1]][1].toUpperCase()+'   /   0'+(+key[1]+1):'LUMA   /   STUDIO';
 $('hex').value=draft.rgb.a.toUpperCase();$('tint').value=draft.rgb.a;
 palette([...new Set([draft.rgb.a,draft.rgb.b,...editions.map(e=>e[2]),'#ffffff'])].slice(0,7));
 $('pattern').value=serviceMode(draft.rgb)?(draft.rgb.fx===3&&draft.rgb.cycle?'6':String(draft.rgb.fx)):'keep';
 renderShelf();sliders();previewAll();
}
function renderShelf(){
 let box=$('shelf'),top=box.scrollTop;box.replaceChildren();
 const entry=(id,v,tag)=>{
  let row=add(box,'div','','entry'),b=btn(row,'',()=>choose(id),'swatch '+(id===source?'on':''));
  let icon=add(b,'canvas');icon.width=144;icon.height=92;let ctx=icon.getContext('2d'),p=v.panels[0];
  if(p.art!=null)paper(ctx,144,92,p.art,p.accent);
  else {let prev=S;try{S={...v,assets:S.assets};artwork(ctx,144,92,p)}finally{S=prev}}
  let line=add(b,'span');add(line,'strong',v.name);add(line,'small',tag);
  if(id[0]==='s'){let more=btn(row,'···',()=>manage(v),'more');more.title='重命名或删除'}
 };
 entry('live',selectSource('live'),'工作台');
 let active=scheduled(S);if(active)entry('auto',active,'定时输出中');
 h(box,'精选  /  06');editions.forEach((e,i)=>entry('p'+i,factory(i,S),e[1]));
 h(box,'我的场景  /  '+(S.book?.length||0));for(let v of S.book||[])entry(v.id,v,'已收藏');
 if(!S.book?.length)note(box,'收藏自己的双屏与灯光组合。');
 box.scrollTop=top
}
function manage(v){
 let d=add(document.body,'dialog');h(d,'管理场景');let n=add(d,'input');n.maxLength=32;n.value=v.name;
 hr(d);let group=add(d,'div','','row');
 btn(group,'删除',()=>{
   if(S.plan?.rows.some(r=>r.id===v.id)){noticeDialog(d,'请先移除这个场景的定时条目');return}
   if(confirm('删除「'+v.name+'」？')){mark();S.book=S.book.filter(x=>x.id!==v.id);saveSoon();d.close();choose('live')}
 },'bad');btn(group,'取消',()=>d.close());btn(group,'保存',()=>{if(!n.value.trim())return;mark();v.name=n.value.trim();saveSoon();d.close();choose(v.id)},'main');
 d.onclose=()=>d.remove();d.showModal();n.select()
}
function noticeDialog(d,s){let p=d.querySelector('.msg')||add(d,'p','','msg bad');p.textContent=s}
function mixScene(){
 let v=sceneCopy(S,draft.name);
 chosen.forEach((yes,i)=>{if(yes){if(i===2)v.rgb=copy(draft.rgb);else v.panels[i]=copy(draft.panels[i])}});
 return v
}
function pinScene(v){
 if((S.book?.length||0)>=16)return notice('最多收藏 16 个场景');
 let name=prompt('场景名称，最多 32 个字符',v.name);if(!name?.trim())return;
 let id='s'+Date.now().toString(36)+crypto.getRandomValues(new Uint32Array(1))[0].toString(36);
 mark();(S.book??=[]).unshift({...sceneCopy(v,name.trim().slice(0,32)),id});saveSoon();choose(id);$('shelf').scrollTop=$('shelf').scrollHeight;notice('场景已收藏，可用于定时切换')
}
function commit(v){
 if(S.plan?.enabled&&!confirm('应用将暂停定时切换，保留时段。继续？'))return false;
 mark();S.previous=sceneCopy(S,'上次应用前');if(S.plan)S.plan.enabled=false;
 S.panels=copy(v.panels);S.rgb=copy(v.rgb);sel=-1;saveSoon();choose('live');notice('已应用到工作台 · 只更新正在输出的设备');return true
}
function sliders(){
 let area=$('levels');area.replaceChildren();
 const r=draft.rgb;
 function level(label,k,min){
  let a=add(area,'div','','adjust');add(a,'span',label);let s=add(a,'input'),n=add(a,'input');
  s.type='range';n.type='number';
  const set=(v,edit=false)=>{if(!Number.isFinite(v))return;r[k]=clamp(Math.round(v),min,100);s.value=r[k];if(!edit)n.value=r[k];touched=true;previewAll()};
  for(let t of [s,n]){
   t.min=min;t.max=100;t.value=r[k];t.setAttribute('aria-label',label+(t===n?' 数值':' 滑块'));
   t.oninput=()=>set(t.valueAsNumber,t===n);t.onwheel=e=>{if(e.ctrlKey)return;e.preventDefault();set(r[k]-Math.sign(e.deltaY)*(e.shiftKey?10:1))};
  }
  n.onblur=n.onchange=()=>n.value=r[k];n.onkeydown=e=>{if(e.key==='Enter')n.blur()}
 }
 if(r.fx!==5)level('亮度 %','level',0);
 if([1,2,3].includes(r.fx))level('速度','speed',1)
}
function previewAll(){
 if(!home||!draft)return;
 const v=mixScene(),r=v.rgb;
 $('effectName').textContent=r.cycle&&r.fx===3?'色彩循环':effects[r.fx];
 $('commit').disabled=!chosen.some(Boolean);
 $('restore').disabled=!S.previous;
 $('draftNote').textContent=S.plan?.enabled?'应用将暂停定时切换。':'先预览，再应用。只更新已开启的输出。';
 $('summary').textContent=(native?'设备预览':'离线预览 · 示例读数')+'   /   '+(touched?'已调色':chosen.filter(Boolean).length+' 项联动');
 $('schedule').classList.toggle('on',!!S.plan?.enabled);
 document.documentElement.style.setProperty('--glow',v.panels[0].accent);
 let original=S;
 try{
   S={...v,assets:original.assets};
   for(let i=0;i<2;i++){let cn=$('screen'+i);render(i,cn);$('dev'+i).querySelector('i').textContent=cn.width+' × '+cn.height}
 }finally{S=original}
 fanPair(r)
}
function fanPair(r){
 const c=$('fans').getContext('2d'),t=now(),spin=matchMedia('(prefers-reduced-motion: reduce)').matches?0:t*.35;
 c.clearRect(0,0,900,275);
 for(let i=0;i<3;i++){
  c.save();c.translate(165+i*285,137);let a=color(r,t,i/3,data.gt),rgb='rgb('+a+')';
  rect(c,-131,-131,262,262,26,'#242632');rect(c,-128,-128,256,256,24,'#0b0b12');
  function disk(m,col){c.fillStyle=col;c.beginPath();c.arc(0,0,m,0,Math.PI*2);c.fill()}
  for(let x of [-108,108])for(let y of [-108,108]){c.save();c.translate(x,y);disk(8,'#323540');disk(5,'#06070c');c.restore()}
  disk(117,'#141620');disk(108,'#05060c');
  c.save();c.rotate(spin);
  for(let j=0;j<9;j++){
    c.rotate(Math.PI*2/9);let g=c.createLinearGradient(30,-24,84,33);g.addColorStop(0,'#161924');g.addColorStop(.73,'#292c38');g.addColorStop(1,'rgba('+a+',.36)');
    c.fillStyle=g;c.beginPath();c.moveTo(15,0);c.bezierCurveTo(38,-9,86,-29,102,-12);c.quadraticCurveTo(109,14,88,50);c.quadraticCurveTo(71,6,15,12);c.fill()
  }c.restore();
  let g=c.createConicGradient(0,0,0);
  for(let j=0;j<=32;j++)g.addColorStop(j/32,'rgb('+color(r,t,(i+(j%32)/32)/3,data.gt)+')');
  c.strokeStyle=g;c.shadowColor=rgb;c.shadowBlur=25;c.lineWidth=9;c.beginPath();c.arc(0,0,111,0,7);c.stroke();c.shadowBlur=6;c.lineWidth=2;c.stroke();c.shadowBlur=0;
  disk(34,'#10111a');disk(29,'#252632');disk(27,'#151720');c.rotate(-.55);for(let k=-1;k<=1;k++)rect(c,-10,k*6,20,3,1,rgb);
  c.restore()
 }
}
function openTimer(){
 if(!S.book?.length)return notice('先将设计另存为场景，再设置时间');
 editingPlan=copy(S.plan?.rows||[{at:'08:00',id:S.book[0].id}]);
 $('timeError').textContent='';$('timed').checked=S.plan?.enabled??true;timeRows();$('timerBox').showModal()
}
function timeRows(){
 let area=$('entries');area.replaceChildren();
 editingPlan.forEach((o,i)=>{
  let row=add(area,'div','','row'),t=add(row,'input'),s=add(row,'select');t.type='time';t.value=o.at;t.oninput=()=>o.at=t.value;
  for(let obj of S.book)s.add(new Option(obj.name,obj.id));s.value=o.id;s.onchange=()=>o.id=s.value;
  let del=btn(row,'移除',()=>{editingPlan.splice(i,1);timeRows()});del.title='移除时段'
 })
}
function setupHome(){
 $('sceneTab').onclick=()=>{if(!home)goHome()};
 for(let i=0;i<3;i++){
  let wrap=add($('targets'),'label','','target'),el=add(wrap,'input');el.type='checkbox';el.checked=true;add(wrap,'span',displayNames[i]);let stat=add(wrap,'small');stat.id='link'+i;
  el.onchange=()=>{chosen[i]=el.checked;previewAll()};
  $('dev'+i).title='编辑当前工作台的'+displayNames[i];
  $('dev'+i).onclick=()=>{
    if((source!=='live'||touched)&&chosen[i]&&(!confirm('应用所选范围后进入编辑器？')||!commit(mixScene())))return;
    $('tab'+i).click()
  }
 }
 $('commit').onclick=()=>commit(mixScene());$('restore').onclick=()=>S.previous&&commit(S.previous);
 $('pin').onclick=()=>pinScene(mixScene());$('store').onclick=()=>pinScene(sceneCopy(S,'当前设计'));
 $('tint').oninput=e=>tune(e.target.value);$('hex').onchange=e=>tune(e.target.value.trim());$('hex').onkeydown=e=>{if(e.key==='Enter')e.target.blur()};
 $('extract').onclick=()=>file('image/png,image/jpeg,image/webp',async f=>{
  if(f.size>16000000)throw Error('图片上限 16 MB');
  const im=await createImageBitmap(f),cn=canvas();cn.width=cn.height=64;
  let c=cn.getContext('2d');c.drawImage(im,0,0,64,64);im.close();
  let z=c.getImageData(0,0,64,64).data,counts=new Map(),picks=[];
  for(let i=0;i<z.length;i+=4){
   if(z[i+3]<120)continue;
   let v=[...z.slice(i,i+3)],key=v.map(b=>b>>5).join(''),a=counts.get(key)||[0,0,0,0];
   a[3]++;v.forEach((b,j)=>a[j]+=b);counts.set(key,a)
  }
  for(let a of [...counts.values()].sort((a,b)=>b[3]-a[3])){
   let v=a.slice(0,3).map(b=>Math.round(b/a[3]));
   if(picks.every(p=>Math.hypot(...p.map((b,j)=>b-v[j]))>56))picks.push(v);if(picks.length===7)break
  }
  if(!picks.length)throw Error('图片没有可见色彩');
  palette(picks.map(v=>'#'+v.map(n=>n.toString(16).padStart(2,'0')).join('')));notice('已提取色板 · 选择一个颜色试试看')
 });
 $('pattern').onchange=e=>{
  let v=e.target.value;
  if(v==='keep'){draft.rgb=copy(selectSource(source).rgb);$('hex').value=draft.rgb.a;$('tint').value=draft.rgb.a}
  else Object.assign(draft.rgb,{sync:true,fx:v==='6'?3:+v,cycle:v==='6'});
  touched=true;sliders();previewAll()
 };
 $('schedule').onclick=openTimer;$('discardTimes').onclick=()=>$('timerBox').close();
 $('plusTime').onclick=()=>{if(editingPlan.length<8){editingPlan.push({at:'20:00',id:S.book[0].id});timeRows()}else $('timeError').textContent='最多 8 个时段'};
 $('applyTimes').onclick=()=>{
  const plan=editingPlan.length?{enabled:$('timed').checked,rows:copy(editingPlan)}:null;
  if(!validBook({...S,plan})){$('timeError').textContent='请填写时间，每个时刻只能有一项。';return}
  mark();S.plan=plan;saveSoon();$('timerBox').close();choose(scheduled(S)?'auto':'live');syncClock()
 };
 $('manual').onclick=()=>{if(S.plan){mark();S.plan.enabled=false;saveSoon();syncClock();if(home)choose('live')}};
 setInterval(()=>{if(!alive)return;syncClock();if(home)previewAll()},1000);
 setInterval(()=>{if(home&&draft&&alive&&!document.hidden&&![0,5].includes((chosen[2]?draft:S).rgb.fx))fanPair((chosen[2]?draft:S).rgb)},100);
 syncClock()
}
let planKey='';
function syncClock(){
 let v=scheduled(S);
 $('manual').hidden=!v;$('manual').textContent=v?'定时中 · 返回手动':'';
 if(v)$('manual').title='当前时段：'+v.name+'。编辑只影响手动方案。';
 if(planKey!==(v?.id||'')){planKey=v?.id||'';if(home){if(source==='auto')choose(v?'auto':'live');else renderShelf()}}
 for(let i=0;i<3;i++){
  let e=$('link'+i);if(e)e.textContent=!native?'预览':live?.active&(1<<i)?'输出中':live?.want&(1<<i)?'连接中':'未开启'
 }
}
