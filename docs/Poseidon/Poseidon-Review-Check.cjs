// Offline verification. Use only with the original, trusted 1.3 HTML files.
const fs=require('node:fs'), assert=require('node:assert/strict'),read=n=>fs.readFileSync(__dirname+'/Poseidon-'+n,'utf8').replaceAll('\r',''),script=k=>read(k+'.html').split('<script>')[1].split('</script>')[0];
const atlas=script('Atlas').split('function palace(i){')[0],db={},target={};
let batches=0,samples=0,safe=0;
const escape="function escapeTime(r,mask,wave){\n // Uniform 50 cm grid, eight headings, forbid cutting diagonally between solid tiles.\n const walls=shape(r,mask),N=2*r.w+1,R=2*r.h+1,all=new Map(),queue=[];\n const add=(x,y)=>y*N+x;\n for(let i=2;i<N-2;i++)for(let j=2;j<R-2;j++){\n  let x=i/2,y=j/2,id=add(i,j);\n  if(walls.some(p=>inside(x,y,p)))continue;\n  let d=wave.area.some(a=>live(a,mask)&&inside(x,y,a))?Infinity:0;\n  all.set(id,{x,y,d,next:null});if(!d)queue.push(id)\n }\n for(let k=0;k<queue.length;k++){\n  let id=queue[k],src=all.get(id);\n  for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){\n   if(!dx&&!dy)continue;\n   let key=id+dy*N+dx,other=all.get(key);\n   if(!other||!all.has(id+dx)||!all.has(id+dy*N))continue;\n   let d=src.d+Math.hypot(dx,dy)/2;\n   if(other.d>d+1e-7){other.d=d;other.next=src;queue.push(key)}\n  }\n }\n let cells=[...all.values()],far=cells.reduce((a,b)=>a.d>b.d?a:b),path=[];\n for(let c=far;c;c=c.next)path.push([c.x,c.y]);\n const miss=t=>cells.filter(c=>c.d>(t-.35)*5.9).length;\n return {total:cells.length,max:far.d,seconds:far.d/5.9+.35,path,miss:miss(wave.time)}\n}\n";
const itemList=[];
for(const key of ['Ribs','Outer','Deep','Harbor']){
 const source=script(key).split('function plot(r)')[0];
 const api=new Function(source+';return {db,survey,shape,toExit:'+escape+',toPad:typeof distances==="function"?distances:null}')();
 const lines=read(key+'.csv').trim().split('\n').slice(1);
 for(let r of Object.values(api.db)){
  assert(!db[r.id]);db[r.id]=r;
  for(let [idx,w] of r.waves.entries()){
   const id=r.id;
   const l=lines.find(l=>l.startsWith('"'+id+'","'+r.name+'","'+r.w+'×'+r.h+'","'+(idx+1)+'",'));
   assert(l,id+' CSV');
   const cols=l.slice(1,-1).split('","');
   assert.equal(+cols[8],w.time);assert.equal(cols[9],w.hit);assert.deepEqual(JSON.parse(cols[16]),w.area);
   const parts=[];
   for(let m=0;m<4;m++){
    const a=api.survey(r,idx,m);
    assert(a.far&&a.entry,id+' entry');batches++;
    for(const [x,y,b,d]of api.shape(r,m).concat(w.area))assert(x>=r.w/2+2||x+b<=r.w/2-2||y+d<=r.h-4,id+' entry apron');
    let q=id===30?api.toPad(r,m):api.toExit(r,m,w);
    assert.equal(id===30?q.after:q.miss,0,id+' escape');
    if(id===30)safe+=q.total;else samples+=q.total;
    parts.push({m,seconds:q.seconds,where:q.path[0],total:q.total})
   }
   const worst=parts.sort((a,b)=>b.seconds-a.seconds)[0];
   itemList.push([id,r.name,idx+1,w.hit,w.time,worst.seconds.toFixed(3),(w.time-worst.seconds).toFixed(3),['完好','破甲','破乙','双破'][worst.m],...worst.where,parts.reduce((s,p)=>s+p.total,0),id===30?'跑上安全台，退潮后另测离台':'走出本波标注区域并集',w.tag,w.near,w.far])
  }
 }
}
assert.equal(Object.keys(db).length,91);assert.equal(batches,448);assert.equal(samples,904088);
function walks(assert,db){
 const seen=new Set(),stats=[],entrances={},extra=[];let offers=0,rest=0,variants=0,death=0,guided=0;
 const go=j=>{assert(routeTo(j).length,'no route '+at+' to '+j);travel(j);assert.equal(at,j)};
 for(let s=1;s<=1000;s++){
  difficulty=s%3;choosePlan(0);newBook(s);
  for(let trial=0;trial<2;trial++){
   const seenHere=new Set();
   for(let i=1;i<=91;i++){
    let n=name(i),d=records[n];
    assert(d,n);seen.add(n);seenHere.add(n);
    if(i<37||i>54)assert.equal(d.id,i);
    if(d.id!==i)variants++;
    if(merchants.includes(i)||camp.includes(i)){assert(!battles[i]);rest++}
    if(job[i]!==undefined)assert.equal(puzzleNames[job[i]],n)
   }
   assert.equal(seenHere.size,91);
   if(!trial){assert.equal(nextMain(),6);go(6);go(18);go(80);
    const old=stamp(),list=relicOffers();assert.equal(stamp(),old);assert(list.length||[82,83,87].every(i=>walk.has(i)));if(list.length)offers++;
    for(let offer of list){assert.equal(offer.path.at(-1),offer.i);assert.equal(offer.path[0],at)}
    go(35);go(55);go(36);assert.equal(puzzlePay(),0);assert.equal(locksLeft().length,3);
    let completed=stamp();resume(completed);assert.equal(stamp(),completed);
    reroll();assert.equal(at,1);assert.equal(gear,0);assert(solved(flags,35));death++
   }else{go(36);assert.deepEqual(trace,[1,13,25,35,36])}
  }
  for(let m=0;m<3;m++)for(let d=0;d<3;d++){
   if(m===0&&d===1)continue;
   difficulty=d;choosePlan(m);newBook(s);
   for(let k=0;k<10&&at!==36;k++){
    let goal=nextMain();assert.notEqual(at,goal,'repeating goal '+s);go(goal)
   }
   assert.equal(at,36);assert.equal(puzzlePay(),0);guided++
  }
  difficulty=1;choosePlan(0);newBook(s);
  for(let n=0;n<8&&at!==36;n++)go(nextMain());
  assert.equal(at,36);assert.equal(puzzlePay(),0);guided++;
  for(let v of new Set(trace))entrances[v]=(entrances[v]||0)+1;
  stats.push(elapsed);
  const base=elapsed;newBook(s);
  for(let n=0;n<8&&at!==36;n++){
   if(district(at)===5){
    for(let k=0;k<3&&evidence!==7;k++)go(relicOffers()[0].i);
   }
   go(nextMain())
  }
  assert.equal(evidence,7,'trace '+s);assert.equal(at,36);assert.equal(puzzlePay(),0);extra.push(elapsed-base)
 }
 assert.equal(seen.size,100);
 difficulty=1;newBook(27182);
 for(let r of Object.values(db)){
  assert.equal(name(r.id),r.name);assert.equal(nodes[r.id][3],r.z);assert.equal(r.n,battles[r.id]?.n||0)
 }
 go(10);go(22);assert(afterword(22));go(82);go(87);go(83);assert.equal(evidence,7);
 go(6);go(18);go(35);go(36);assert(afterword(35)&&afterword(36));
 reroll();assert(afterword(1));assert.equal(evidence,7);assert.equal(gear,0);
 const bounds=a=>{a.sort((a,b)=>a-b);return [a[0],(a[499]+a[500])/2,a[899],a[999]]};
 assert.equal(guided,9000);
 return {names:seen.size,variants,rest,offers,death,guided,guide:bounds(stats),side:bounds(extra),entrances}
}
const res=new Function(atlas+';function render(){};return ('+walks.toString()+')(arguments[0],arguments[1])')(assert,db);
const report={batches,samples,safe,...res};
if(process.argv.includes('--json'))console.log(JSON.stringify({report,items:itemList.sort((a,b)=>a[0]-b[0]||a[2]-b[2])}));
else{delete report.entrances;console.log(report)}
