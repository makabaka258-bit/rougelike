// node Poseidon-Wards-Check.cjs
const fs=require('node:fs'),assert=require('node:assert/strict'),path=require('node:path');
const read=n=>fs.readFileSync(path.join(__dirname,'Poseidon-'+n),'utf8');
const page=read('Wards.html');
const {rooms,scan,live}=new Function(page.split('<script>')[1].split('/*UI*/')[0]+';return {rooms,scan,live}')();
assert.equal(rooms.length,100);
assert.equal(new Set(rooms.flatMap(q=>q.indoor.map(h=>h.title))).size,112);
assert.equal(new Set(rooms.flatMap(q=>q.indoor.map(h=>h.lore))).size,112);
assert.equal(new Set(rooms.map(r=>JSON.stringify(r.rows))).size,100);
const db={};
for(const n of ['Harbor','Outer','Ribs','Deep'])Object.assign(db,new Function(read(n+'.html').split('<script>')[1].split('function plot(r)')[0]+';return db')());
const csv=read('Wards.csv').trim().split(/\r?\n/);assert.equal(csv.length,101);
const statistics={rooms:0,previous:0,changed:0,samples:0,sampleAfter:0,sampleBefore:0,states:0,ports:0,adjustment:0,maxShift:0,observations:0,waves:0,overlays:0,distinctLayouts:0,entries:0,min:Infinity,max:0};
statistics.oldReach=statistics.nowReach=0;
for(const r of rooms){
 const a=statistics;assert.equal(++a.rooms,r.id);assert(csv[r.id].includes('"'+r.name+'"'));assert(r.lore&&r.note&&r.family);
 assert.equal(r.area,r.rows.reduce((s,l)=>s+l.n,0));assert.ok(r.rows.every(l=>Number.isInteger(l.n)&&l.n>0));
 const old=db[r.id];
 assert.equal(r.was,r.before.reduce((s,l)=>s+l.n,0));assert.equal(r.area,r.was*2);
 const factor=r.area/r.was;
 a.min=Math.min(factor,a.min);a.max=Math.max(factor,a.max);a.previous+=r.was;a.changed+=r.area;
 if(r.id<=91){
  assert.equal(old.w,r.w);assert.equal(old.h,r.h);assert.equal(old.name,r.name);assert.equal(old.waves.length,r.waves.length);
  
  
 }
 if(r.poi.length){
  a.samples++;a.sampleAfter+=r.area;a.sampleBefore+=r.was;assert.equal(r.poi.length,4)
 }
 a.waves+=r.waves.length;let prev=0;
 for(let m=0;m<4;m++){
  let net=scan(r,m);
  if(m===0){
   assert.equal(scan({...r,rows:r.rows,objects:r.previousObjects}).reach,r.oldReach);
   assert.equal(net.reach,r.nowReach);if([24,35].includes(r.id))assert(r.nowReach>r.oldReach*.96,"new structure "+r.id);else assert(r.nowReach>r.oldReach,"loss "+r.id);
   statistics.oldReach+=r.oldReach;statistics.nowReach+=r.nowReach;
  }
  if(!m||r.objects.some(o=>o.kind===1))a.distinctLayouts++;
  assert.equal(net.isolated.length,0,'isolated patch '+r.id);
  if(!m){prev=net.reach;for(const l of r.before)for(let x=l.x;x<l.x+l.n;x++)assert(net.on(x,l.z));}
  assert(net.reach>=prev);assert.equal(net.all,net.reach);
  for(let o of net.pieces)if(o.kind!==3){
   for(let x=Math.floor(o.x-o.w/2+.0001);x<o.x+o.w/2-.0001;x++)
    for(let z=Math.floor(o.z-o.d/2+.0001);z<o.z+o.d/2-.0001;z++)assert(net.on(x,z),'off floor '+r.id+' '+x+' '+z);
  }
  for(let p of net.ports){
   assert(p.dist<=2.5&&net.path(...p.pos).length>0,'edge '+r.id);
   if(p.dist>0&&m===0)a.adjustment++;
   a.maxShift=Math.max(p.dist,a.maxShift);a.ports++
  }
  for(let h of r.indoor){
   assert.equal(h.entries.length,2);assert.notDeepEqual(...h.entries);
   assert(net.path(h.x,h.z).length,"center "+r.id);
   for(let [x,z] of h.entries){
    const steps=Math.ceil(Math.hypot(x-h.x,z-h.z)*2);
    for(let j=0;j<=steps;j++)assert(net.path(h.x+(x-h.x)*j/steps,h.z+(z-h.z)*j/steps).length,"door "+r.id);
    a.doors=(a.doors||0)+1;
   }
  }
  for(let p of r.poi){
   assert(net.path(p.x,p.z).length,'observation '+r.id+' '+p.tag);a.observations++;
  }
  for(const [index,n] of r.waves.entries()){
   if(r.poi.length){
    const [src,dest]=n.entry,side=scan(r,m,src);
    assert.deepEqual(side.origin,src);assert(side.path(...dest).length>1);a.entries++;
   }
   assert.deepEqual(n.area,old.waves[index].area);assert(n.move&&n.desc&&n.lead>0&&n.door);
   let zones=n.area.filter(z=>live(z,m));assert(zones.every(z=>z.slice(0,4).every(Number.isFinite)));a.overlays++;
  }
  a.states++
 }
}
assert.equal(statistics.observations,144);assert.equal(statistics.samples,9);assert.equal(statistics.waves,112);assert.equal(statistics.entries,56);
for(let img of ['Lamp','Cell','Bell','Garden','Loom','Hold','Anchor','Market','Laundry','Kiln','HoldLow','AnchorLow','Traverse','OldLamp','OldCell','OldBell','OldHold','OldAnchor','OldGarden','OldLoom','Forges','Canal','Press','Channel','Spill','Return','WardLoop','Altar','Relay'])assert(read(img+'.png').length>2000);
for(const m of page.matchAll(/href="(Poseidon-[\w-]+\.\w+)"/g))assert(fs.existsSync(path.join(__dirname,m[1])),m[1]);
assert.equal(statistics.oldReach,729060);assert.equal(statistics.nowReach,734561);assert.equal(statistics.doors,896);assert(rooms.every(r=>r.indoor.length>0));
const loop=JSON.parse(read('Circuit.html').match(/const points=(\[.*?\]),dist=/)[1]);
assert.deepEqual(loop[0],loop.at(-1));
let length=0;
for(let j=1;j<loop.length;j++)length+=Math.hypot(...loop[j].map((u,k)=>u-loop[j-1][k]));
assert(Math.abs(length-236.4041)<.001);statistics.loop=length;
console.log(statistics);
