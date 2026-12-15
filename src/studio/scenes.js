// Scene documents share an asset pool. A stored scene never contains a nested library.
const editions=[
 ['落日余晖','Solar drift','#ff8557','#ffd3a0',1],
 ['极光湾','Polar lights','#58ebc0','#87adff',0],
 ['引力场','Singularity','#ae91ff','#ffb6ff',3],
 ['蓝图','Blueprint','#6cc2ff','#d0fbff',0],
 ['赤砂','Red dunes','#f95166','#ffbe80',1],
 ['月下松林','Moonlit pines','#99c8bc','#e4f7f1',5]
];
const skin = i=>editions[i][2];
function composition(i,panelId,rot){
 const p=panel(false);p.rot=rot;p.art=i;p.accent=skin(i);
 const [w,h]=size(panelId,p),t=w<h,ultra=w/h>3,slim=h/w>3;
 let layers=p.layers=[],add=(type,x,y,w,h,key='cpu',label='',tone='auto')=>{
  let a=item(type,x,y,w,h,key,label,tone);layers.push(a);return a
 };
 if(ultra){
  add('text',4,15,21,10,'cpu','L U M A    /    '+editions[i][1].toUpperCase());add('time',3,30,23,49);
  add('trace',32,15,25,70,'cpu','CPU');add('trace',60,15,22,70,'gpu','GPU');add('ring',83,9,16,84,'gt','GPU')
 }else if(t){
  add('text',7,4,86,slim?2.6:5,'cpu','L U M A     /     0'+(i+1));
  add('time',7,slim?7.5:10,86,slim?8:15);
  add('date',6,slim?16:26,88,slim?3:6);
  if(slim){
   add(i%2?'ring':'trace',8,44,84,17,'cpu','CPU');
   add(i%2?'trace':'ring',8,63,84,18,'gpu','GPU');
   add('segments',8,84,84,12,'ram','RAM')
  }else{add('trace',7,51,86,20,'cpu','CPU');add('segments',7,74,86,19,'gpu','GPU')}
 }else{
  add('text',4,10,37,6,'cpu',editions[i][1].toUpperCase()+'    /    0'+(i+1));
  add('time',3,18,39,25);add('date',4,44,37,7);
  if(i===3||i===1){
    add('trace',4,64,44,30,'gpu','GPU LOAD');add('segments',52,64,44,30,'cpu','CPU LOAD')
  }else{
   add('trace',4,65,33,29,'gt','GPU TEMP');add('trace',39,65,33,29,'cpu','CPU LOAD');add('ring',75,61,21,38,'ram','RAM')
  }
 }
 return p
}
function factory(i,base){
 const [name,,a,b,fx]=editions[i];
 return {name,panels:base.panels.map((p,k)=>composition(i,k,p.rot)),rgb:{fx,sync:true,a,b,level:65,speed:30}}
}
function sceneCopy(s,name){return {name,panels:copy(s.panels),rgb:copy(s.rgb)}}
function validBook(s){
 const book=s.book??[],ok=v=>v&&typeof v.name==='string'&&v.name.length<=32&&validDesign({version:1,assets:s.assets,panels:v.panels,rgb:v.rgb});
 if(!Array.isArray(book)||book.length>16||!book.every(v=>ok(v)&&/^s[a-z0-9]{1,26}$/.test(v.id))||new Set(book.map(v=>v.id)).size!==book.length||s.previous!=null&&!ok(s.previous))return false;
 let q=s.plan;if(q!=null&&!(typeof q.enabled==='boolean'&&Array.isArray(q.rows)&&q.rows.length>0&&q.rows.length<=8&&q.rows.every(v=>v&&/^([01]\d|2[0-3]):[0-5]\d$/.test(v.at)&&book.some(a=>a.id===v.id))&&new Set(q.rows.map(v=>v.at)).size===q.rows.length))return false;
 return [s,...book,s.previous].filter(Boolean).every(v=>v.panels.every(p=>(p.art==null||Number.isInteger(p.art)&&!!editions[p.art])&&p.layers.every(l=>l.locked==null||typeof l.locked==='boolean')))
}
function valid(s){try{return validDesign(s)&&validBook(s)}catch{return false}}
function scheduled(s,date=new Date()){
 if(!s.plan?.enabled)return null;
 let stamp=date.toTimeString().slice(0,5),rows=[...s.plan.rows].sort((a,b)=>a.at.localeCompare(b.at));
 let current=rows.filter(v=>v.at<=stamp).pop()||rows.at(-1);
 return s.book.find(v=>v.id===current.id)
}
function effective(s,date){let active=scheduled(s,date);return active?{...s,panels:active.panels,rgb:active.rgb}:s}
function used(s,k){return [s,...s.book||[],s.previous].filter(Boolean).some(v=>v.panels.some(p=>p.img===k||p.layers.some(l=>l.img===k)))}

