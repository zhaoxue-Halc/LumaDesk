'use strict';
const fs=require('fs'),path=require('path');
const root='E:/MasterControl/MasterControl/resources/build/Release/';
const home=process.cwd(),backup=path.join(home,'core-original.json'),action=process.argv[2],accent=process.argv[3];
const done=code=>{fs.writeSync(1,'\nLUMA='+code+'\n');process.exit(code==='OK'||code==='READY'?0:1)};
const delay=ms=>new Promise(ok=>setTimeout(ok,ms));
function clean(o){return {id:o.id,displayType:o.displayType,layout:o.layout,rotation:o.rotation}}
function core(o){return !!o&&/^9494_570_\d+$/.test(o.id)&&o.stateId==='core-lcd'&&o.layout&&Array.isArray(o.layout.tiles)}
function prepare(o){
 const file=path.join(home,'cooler-'+Date.now()+'.png');
 const out=clean(JSON.parse(JSON.stringify(o)));
 if(action==='restore'){
  if(!fs.existsSync(backup))done('NO_BACKUP');
  const old=JSON.parse(fs.readFileSync(backup,'utf8'));
  if(!core(old)||old.id!==o.id)done('WRONG');
  return clean(old)
 }
 if(!['photo','live'].includes(action)||!/^#[a-fA-F0-9]{6}$/.test(accent))done('WRONG');
 if(!fs.existsSync(backup))fs.writeFileSync(backup,JSON.stringify({...clean(o),stateId:'core-lcd'}),{flag:'wx'});
 fs.copyFileSync(path.join(home,'pending.png'),file);

 if(action==='photo'){
  out.displayType='mediafile';
  out.layout={layid:'mediafile_horizontal',name:'mediafile',height:480,width:960,backgroundMedia:file,tiles:[{id:0,col:0,row:0,renderer:'mediafile',rendererConfig:{filePath:file},size:'960x480'}]};
 }else{
  out.displayType='systemInfo';
  const base={padding:10,opacity:70,bgColorStart:'#121B25',bgColorEnd:'#121B25'};
  function tile(id,x,y,w,renderer,config){
   return {id,col:x,row:y,point:[x*240,y*240,w*240,240].join(', '),size:w*240+'x240',renderer,rendererConfig:{...base,...config}}
  }
  const data=[['cpu','load'],['gpu1','load'],['cpu','temp'],['gpu1','temp']];
  out.layout={layid:'h1',name:'h1',height:480,width:960,backgroundMedia:file,bgColorStart:'#081623',bgColorEnd:'#081623',
   tiles:[tile(0,0,0,2,'clockface',{clockType:'digital12hr',dateColor:accent,timeColor:'#FFFFFF',isResetTimeZone:true,timeZone:'China Standard Time'}),
   ...data.map(([dataSource,dataType],n)=>tile(n+1,(n+2)%4,n>>1,1,'singlefill',{dataSource,dataType,dataSourceColor:accent,dataValueColor:'#FFFFFF',visualStartColor:accent,visualEndColor:'#9074FF'})),
   tile(5,2,1,1,'network',{dataSource:'network',dataType:'c'}),tile(6,3,1,1,'storage',{dataSource:'storage',dataType:'c'})]};
 }
 return out
}
async function main(){
 process.env.PATH=root+';'+process.env.PATH;
 const api=require(root+'mcsdk-api.node');
 if(!api.init())return done('OFFLINE');
 let current=null;
 api.createObjectDaemon(msg=>{
  let found=Array.isArray(msg?.elements)?msg.elements.filter(core):[];
  if(found.length>1)return done('WRONG');
  if(found.length===1)current=found[0]
 });
 for(let i=0;i<4&&!current;i++){api.queryDeviceStates();await delay(420)}
 if(!current)return done('NO_LCD');
 if(action==='probe')return done('READY');
 const want=prepare(current);
 if(!want.layout||!['mediafile','systemInfo','off','textmarquee','nowplaying'].includes(want.displayType))return done('WRONG');
 const {id,layout,displayType}=want;
 current=null;
 await api.executeSubDeviceOperation({id,operation:{name:'layoutChange',arguments:{layout,displayType}}});
 await delay(600);
 if(action!=='restore')await api.setSubDeviceState({id,layout:{backgroundMedia:layout.backgroundMedia,tiles:layout.tiles}});
 for(let j=0;j<5;j++){
  current=null;api.queryDeviceStates();await delay(450);
  if(current?.id===id&&current.displayType===displayType&&current.layout.layid===layout.layid){
   let tiles=current.layout.tiles;
   let match=tiles.length===layout.tiles.length&&layout.tiles.every(t=>tiles.some(x=>x.id===t.id&&x.renderer===t.renderer&&(!t.rendererConfig?.dataSource||x.rendererConfig?.dataSource===t.rendererConfig.dataSource)));
   if(match&&(current.layout.backgroundMedia||'')===(layout.backgroundMedia||''))return done('OK')
  }
 }
 done('UNCONFIRMED')
}
if(process.argv[1]==='-'||require.main===module)main().catch(()=>done('ERROR'));
else module.exports={prepare,core};
