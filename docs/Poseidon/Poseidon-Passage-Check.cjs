// Offline regression for the local 1.3 atlas. Run with the original HTML only.
const fs=require('node:fs'),assert=require('node:assert/strict'),read=n=>fs.readFileSync(__dirname+'/Poseidon-'+n,'utf8').replaceAll('\r','');
let game=read('Atlas.html').split('<script>')[1].split('function palace(i){')[0];
function test(assert){
 let ordinaryCount=0,underOne=0,maxHeight=0;let checked=0,known=new Set(),camps={},loops=0;
 for(let s=1;s<=1000;s++){
  difficulty=1;newBook(s);
  for(let i=1;i<=91;i++){
   const forms=touching(i).filter(ordinary).map(e=>contour(i,near(e,i),e)[0]);assert.equal(new Set(forms).size,forms.length); known.add(name(i));assert.equal(inSight(i).length,2);assert(inSight(i).every(Boolean))
  }
  for(const [a,b] of [[82,87],[87,83],[82,79],[83,85],[74,82],[86,83],[80,87],[87,88]]){
   let list=links.filter(e=>code(e[0],e[1])===code(a,b));
   assert.equal(list.length,1);assert(!one(list[0])&&!status(list[0],a)&&!status(list[0],b))
  }
  const retreat=links.find(e=>e[3]==='九钩回索');assert(retreat);
  const safe=near(retreat,89);camps[safe]=(camps[safe]||0)+1;
  assert(harbour(safe)&&!battles[safe]&&!one(retreat)&&!status(retreat,89));
  function scan(){
   for(let i=1;i<=91;i++){
    const options=sightRoutes(i);
    assert(options.length>0);assert.equal(options.length,new Set(options.map(x=>x.b)).size);
    assert.deepEqual(options.filter(x=>!x.why).map(x=>x.e),out(i));
    for(let {e,b,why} of options){
     const v=sight(i,b,e);
     assert(Object.values(v).every(t=>typeof t==='string'&&t.length&&!/undefined|NaN|null/.test(t)));
     let h=floorY(b)-floorY(i);if(ordinary(e))assert(Math.abs(h)<=2.5);assert(!v.form.includes("长坡"));assert.equal(v.form,contour(b,i,e)[0]);assert(previewReward(b));assert.equal(v.grade,h?(h>0?'上行 ':'下行 ')+Math.abs(h)+' m':'同层');
     if(one(e))assert(e[0]===i&&v.path.includes('单向')||e[0]===i&&v.path.includes('无法'));
     checked++;
    }
   }
  }
  for(const e of links.filter(ordinary)){const gap=Math.abs(floorY(e[0])-floorY(e[1]));ordinaryCount++;if(gap<=1)underOne++;maxHeight=Math.max(maxHeight,gap)}scan();reverseWays(0);reverseWays(1);low=true;scan();
  if(s%10===0){
   reverseWays(0);reverseWays(1);low=false;
   travel(82);for(let r of [87,83,87,80,87,82])assert(moveOne(r));assert.equal(evidence,7);
   let data=JSON.parse(stamp());delete data.rested;resume(JSON.stringify(data));
   assert.equal(rested,0);assert.equal(at,82);rested=elapsed;resume(stamp());assert.equal(rested,elapsed);reroll();assert.equal(rested,0);loops++
  }
 }
 assert.equal(known.size,100);newBook(27182);
 return {ordinaryCount,underOne,maxHeight,checked,loops,camps,first:Array.from({length:91},(_,k)=>sightRoutes(k+1).length).reduce((n,a)=>n+a,0)}
}
const report=new Function(game+';function render(){};return ('+test.toString()+')(arguments[0])')(assert);
const rows=read('Passages.csv').trim().split('\n').slice(1),guide=read('Passage.html'),map=JSON.parse(guide.split('const map=')[1].split(';\nconst by=')[0]);
assert.equal(map.length,91);assert.equal(rows.length,report.first);
assert.equal(map.reduce((n,r)=>n+r.paths.length,0),report.first);
for(let i=0;i<=17;i++)assert(readFile('Step'+i+'.png')>10000);
for(let v of ['Lamp','Bell','Lock'])assert(readFile('Step'+v+'.png')>10000);
function readFile(n){return fs.statSync(__dirname+'/Poseidon-'+n).size}
const harbor=read('Harbor.html').split('<script>')[1].split('function plot(r)')[0];
const {db,distances}=new Function(harbor+"function distances(r,mask,wave,foe){\n // Uniform 50 cm grid, eight headings, forbid cutting diagonally between solid tiles.\n const walls=shape(r,mask).concat(foe?[foe]:[]),N=2*r.w+1,R=2*r.h+1,all=new Map(),queue=[];\n const add=(x,y)=>y*N+x;\n for(let i=2;i<N-2;i++)for(let j=2;j<R-2;j++){\n  let x=i/2,y=j/2,id=add(i,j);\n  if(walls.some(p=>inside(x,y,p)))continue;\n  let d=wave.area.some(a=>live(a,mask)&&inside(x,y,a))?Infinity:0;\n  all.set(id,{x,y,d,next:null});if(!d)queue.push(id)\n }\n for(let k=0;k<queue.length;k++){\n  let id=queue[k],src=all.get(id);\n  for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){\n   if(!dx&&!dy)continue;\n   let key=id+dy*N+dx,other=all.get(key);\n   if(!other||!all.has(id+dx)||!all.has(id+dy*N))continue;\n   let d=src.d+Math.hypot(dx,dy)/2;\n   if(other.d>d+1e-7){other.d=d;other.next=src;queue.push(key)}\n  }\n }\n let cells=[...all.values()],far=cells.reduce((a,b)=>a.d>b.d?a:b),path=[];\n for(let c=far;c;c=c.next)path.push([c.x,c.y]);\n const miss=t=>cells.filter(c=>c.d>(t-.35)*5.9).length;\n return {total:cells.length,max:far.d,seconds:far.d/5.9+.35,path,miss:miss(wave.time),charged:far.d/(.68*5.9)+.35}\n}\n"+';return {db,distances}')();
for(let id of [22,23]){
 const r=db[id],w=r.waves[0];
 let cases=[null,...(id===22?[[8,13],[9,3],[7,7],[10,11],[14,8]]:[[10,6],[15,8],[13,14],[17,16],[8,7]]).map(([x,z])=>[x-.6,z-.6,1.2,1.2])];
 const samples=cases.flatMap(t=>[0,1,2,3].map(m=>distances(r,m,w,t)));
 const worst=Math.max(...samples.map(r=>r.charged));assert.ok(w.time-worst>=.25);
 report[id]={states:samples.length,samples:samples.reduce((t,x)=>t+x.total,0),seconds:+worst.toFixed(3),lead:w.time};
}
console.log(report);
