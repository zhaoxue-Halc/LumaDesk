const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path'),os=require('node:os');
const root=__dirname,html=fs.readFileSync(path.join(root,'Studio.html'),'utf8'),js=html.split('<script>')[1].split('</script>')[0];
new Function(js);
const {defaults,valid,size,preset,color}=new Function(js.split('const $=id=>')[0]+';return {defaults,valid,size,preset,color}')();
const state=defaults();assert(valid(state));
for(let i=0;i<2;i++)for(let rot of [0,90,180,270])for(let n of [0,1,2]){
 let p=state.panels[i];p.rot=rot;let [w,h]=size(i,p);p.layers=preset(w<h,n);assert(valid(state));
}
for(let fx=0;fx<6;fx++)for(let j=0;j<64;j++){
 const c=color({...state.rgb,fx},10,j/64,60);assert(c.every(a=>a>=0&&a<=255&&(fx!==5||a===0)))
}
const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'LumaTest-'));
const original=process.cwd();process.chdir(tmp);
const sample={stateId:'core-lcd',id:'9494_570_1',displayType:'systemInfo',layout:{tiles:[],layid:'h3'},rotation:180};
fs.writeFileSync('pending.png','test');
for(let a of ['photo','live','restore']){
 process.argv[2]=a;process.argv[3]='#66ccff';
 delete require.cache[require.resolve('./Core.cjs')];let cm=require('./Core.cjs');
 assert(cm.core(sample));assert(!cm.core({...sample,id:'111_222_3'}));
 let r=cm.prepare(sample);assert.equal(r.layout.tiles.length,{photo:1,live:7,restore:0}[a]);
 assert.equal(r.rotation,180);if(a==='restore')assert.equal(r.layout.layid,'h3')
}
process.chdir(original);fs.rmSync(tmp,{recursive:true,force:true});
console.log('PASS layouts, rotations, six effects, CM model filter, photo, live, restore (no physical writes)')