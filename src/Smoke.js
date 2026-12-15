(async()=>{
 try{
  let tests=[];
  function check(ok,label){if(!ok)throw Error(label);tests.push(label)}
  const pixel=(c,x,y)=>Array.from(c.getContext("2d").getImageData(x,y,1,1).data);
  refresh();report();
  check($('go').textContent==='USB 实时输出','buttons');
  let jpeg=await jpegCore();
  let m=await api('hidonce',jpeg);
  check(m.includes('离线模拟'),'JPEG send');
  let onceClosed=false;
  try{await api('hidframe',jpeg)}catch(e){onceClosed=true}
  check(onceClosed,'single released');
  check((await api('hidstart',jpeg)).includes('离线模拟'),'stream');
  $('tab1').click();check(tab===1&&output(1).width===462,'other panel');$('tab0').click();
  await api('hidstop');
  let failed=false;try{await api('hidstart',new Uint8Array(64))}catch{failed=true}
  check(failed,'bad image rejected');
  let c=canvas();c.width=20;c.height=10;c.getContext('2d').fillStyle='white';c.getContext('2d').fillRect(0,0,20,10);
  S.assets.ptest=c.toDataURL();Object.assign(P(),{img:'ptest',bg:5,zoom:50,dim:0,fill:'#123456',layers:[]});
  imageAt('ptest');await cache.get(S.assets.ptest).decode();
  let cn=output(0);check(pixel(cn,0,0).join()==='18,52,86,255'&&pixel(cn,480,240)[0]===255,'letterbox');
  newLayer('box');L().tone='#000000';L().alpha=50;P().master=50;
  check(Math.abs(pixel(output(0),480,240)[0]-191)<=2&&P().layers[0].alpha===50&&S.panels[1].master===100,'opacity');
  check(valid(S),'schema');
  $('tab2').click();check(tab===2,'lights');
  $('tab0').click();sel=-1;refresh();
  let fieldFor=k=>document.querySelector('#right input[data-param="'+k+'"]');
  let wheel=(x,dy,fast=false)=>x.dispatchEvent(new WheelEvent('wheel',{deltaY:dy,cancelable:true,shiftKey:fast}));
  let typeVal=(el,val)=>{el.value=val;el.dispatchEvent(new Event('input'));el.dispatchEvent(new Event('change'))};
  let z=fieldFor('zoom');typeVal(z,'45');check(P().zoom===45,'typed zoom');wheel(z,-100);check(P().zoom===46,'wheel zoom');wheel(z.parentElement.querySelector('input[type=range]'),100,true);check(P().zoom===36,'shift wheel');
  typeVal(z,'900');check(P().zoom===300&&z.value==='300','limit');typeVal(z,'');check(P().zoom===300&&z.value==='300','blank');typeVal(z,'65');
  sel=0;refresh();typeVal(fieldFor('x'),'7.3');wheel(fieldFor('x'),-100);check(L().x===7.4,'position');
  typeVal(fieldFor('alpha'),'12');typeVal(fieldFor('master'),'80');check(L().alpha===12&&P().master===80,'independent opacity');
  $('tab2').click();S.rgb.fx=1;refresh();typeVal(fieldFor('level'),'33');wheel(fieldFor('speed'),-100,true);check(S.rgb.level===33&&S.rgb.speed===40,'light controls');
  function press(txt){[...document.querySelectorAll('button')].find(x=>x.textContent===txt).click()}
  press('整机同步');press('色彩循环');check(S.rgb.cycle&&S.rgb.fx===3&&serviceMode(S.rgb),'cycle');
  press('彩虹波');check(!S.rgb.cycle&&S.rgb.fx===3&&serviceMode(S.rgb),'rainbow');
  press('Aura SDK');press('GPU 温感');check(S.rgb.fx===4&&!serviceMode(S.rgb),'legacy');
  press('整机同步');check(S.rgb.fx===0&&serviceMode(S.rgb),'fallback static');press('呼吸');check(S.rgb.fx===1,'breath');
  await $('prefs').onclick();check($('launch').open,'settings');$('autostart').checked=false;$('keep').checked=false;$('autostart').click();check($('keep').checked,'auto enables tray');$('keep').click();check(!$('autostart').checked,'tray off');$('cancelPrefs').click();check(valid(S),'post-edit schema');
  setupHome();goHome(true);check(home&&draft.name==='落日余晖','initial scene');
  let saved=JSON.stringify(S);choose('p3');tune('#BADDEE');check(JSON.stringify(S)===saved,'preview isolation');
  let target=$('targets').querySelectorAll('input')[1];target.click();let p1=JSON.stringify(S.panels[1]);$('commit').click();check(JSON.stringify(S.panels[1])===p1&&S.panels[0].art===3&&valid(S),'scoped apply');
  $('restore').click();check(S.panels[0].art==null&&valid(S),'restore');
  let n=0;window.prompt=()=>'试验'+(++n);$('pin').click();choose('p5');$('pin').click();check(S.book.length===2,'library');
  $('schedule').click();$('plusTime').click();editingPlan[1].id=S.book[1].id;$('applyTimes').click();check(S.plan.enabled&&!!scheduled(S)&&valid(S),'plan');
  $('manual').click();check(!scheduled(S),'manual');
  for(let i=0;i<6;i++){choose('p'+i);previewAll();check($('screen0').width===960&&$('screen1').height===1920,'preview'+i)}
  document.body.textContent='RESULT PASS '+tests.join(', ');
 }catch(e){document.body.textContent='RESULT FAIL '+e.message+' '+e.stack}
})()

