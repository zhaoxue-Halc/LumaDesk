const fs=require('node:fs'),assert=require('node:assert/strict');
const js=fs.readFileSync(__dirname+'/Studio.html','utf8').split('<script>')[1].split('</script>')[0];
const {valid,defaults,factory,scheduled,effective,used}=new Function(js.split('const $=id=>')[0]+';return {valid,defaults,factory,scheduled,effective,used}')();
let base=defaults();for(let r of [0,90,180,270]){base.panels.forEach(p=>p.rot=r);for(let i=0;i<6;i++)assert(valid({...base,...factory(i,base)}))}
base.book=[{...factory(0,base),id:'s1'},{...factory(1,base),id:'s2'}];
base.plan={enabled:true,rows:[{at:"20:00",id:"s1"},{at:"08:00",id:"s2"}]};
assert(valid(base));
for(let [h,id] of [[0,'s1'],[7,'s1'],[8,'s2'],[19,'s2'],[20,'s1'],[23,'s1']]){
 const t=new Date(2026,0,1,h);assert.equal(scheduled(base,t).id,id);assert.equal(effective(base,t).panels,scheduled(base,t).panels)
}
base.plan.enabled=false;assert.equal(effective(base),base);
base.plan.rows[0].at='08:00';assert(!valid(base));base.plan.rows[0].at='20:00';
base.plan.rows[0].id='s42';assert(!valid(base));
console.log('PASS 24 template/rotation combinations, midnight, schedule boundaries, invalid references');
