const fs=require('node:fs'),path=require('node:path');
const html=fs.readFileSync(path.join(__dirname,'Poseidon-Atlas.html'),'utf8');
const logic=html.split('<script>')[1].split('function palace(i){')[0];
for(let test of [runChecks,survey,sideTest]){let source=test.toString();new Function('require',logic+'\n'+source.slice(source.indexOf('{')+1,source.lastIndexOf('}')))(require)}
function runChecks(){
const assert=require('node:assert/strict');
function render(){}
const summary=[],uniqueLayouts=new Set(),times=[[],[],[]],routeEnemies=[],eliteCounts=[],sizes=[],subgraphs=new Set();
const step=i=>{let target=routeTo(i);assert(target.length,'inaccessible '+i);travel(i);assert.equal(at,i)};
function connected(skip=0){
 const adj=Array.from({length:92},()=>[]),back=adj.map(()=>[]);
 for(let e of links){
  if(e[0]===skip||e[1]===skip)continue;
  for(let i of e.slice(0,2))if(!status(e,i)){adj[i].push(near(e,i));back[near(e,i)].push(i)}
 }
 for(let g of [adj,back]){
  let q=[1],seen=new Set(q);
  for(let v of q)for(let j of g[v])if(!seen.has(j)){seen.add(j);q.push(j)}
  assert.equal(seen.size,88+2*Number(gateOpen())+Number(master)-Number(skip>0))
 }
}
const stats=a=>{a.sort((a,b)=>a-b);return [a[0],(a[499]+a[500])/2,a[999]]};
for(let s=1;s<=1000;s++){
 balanced=true;
 difficulty=1;cautious=false;newBook(s);
 let pairs=new Set(links.map(([a,b])=>code(a,b)));assert.equal(pairs.size,links.length);
 uniqueLayouts.add([...pairs].sort().join());sizes.push(links.length);
 subgraphs.add(links.filter(e=>e[0]>=56&&e[1]>=56).map(([a,b])=>a+'-'+b).sort().join());
 assert(!routeTo(35).length&&!routeTo(36).length&&!routeTo(55).length);
 let snapshot=JSON.stringify([links,job,battles]);
 for(let skip of guards)connected(skip);
 for(let v=0;v<4;v++){
  if(v>0){at=v===2?80:62;flip()}
  for(low of [false,true])for(let b=0;b<8;b++){
   shut=new Set(shifts.filter((e,k)=>b&(1<<k)));connected()
  }
 }
 newBook(s);assert.equal(JSON.stringify([links,job,battles]),snapshot);
 let lastN=0,lastE=0;
 for(let d=0;d<3;d++){
  patrols=[];leaders=[];difficulty=d;populate(s);
  let t=totals(Object.keys(battles));
  assert(t.elite>lastE&&t.n>lastN);lastN=t.n;lastE=t.elite;
  assert(!battles[36]);assert.equal(leaders.length,6);
  for(let i of safeNodes)assert(!battles[i]);
  for(let b of Object.values(battles)){
   assert(b.w.length>=1&&b.w.length<=4);
   assert.equal(b.w.filter(v=>!!v.enemy).length,b.elite);
   for(let w of b.w)assert(w.n<=8&&w.n===w.melee+w.ranged+(w.enemy?1:0)&&w.melee>=1&&w.ranged<=2)
  }
 }
 difficulty=1;newBook(s);
 let paths=[];
 for(let i of guards)for(let j of guards)if(i!==j){
  let a=routeTo(i),b=routeTo(j,i);cleared=new Set([i,j]);let c=routeTo(36,j);cleared.clear();
  assert(a.length*b.length*c.length);paths.push({i,j,size:a.length+b.length+c.length})
 }
 let best=paths.sort((a,b)=>a.size-b.size)[0];step(best.i);step(best.j);step(36);
 assert(trace.some(i=>exitsA.includes(i))&&trace.some(i=>exitsB.includes(i)));
 assert(deepLift);times[0].push(elapsed);
 reroll();assert.deepEqual(routeTo(36),[1,13,25,35,36]);
 newBook(s);for(let k=0;k<3;k++){step(locationOf[k]);complete(k)}
 step(echoes[0].target);ringAt(at);
 for(let k of [3,6]){step(locationOf[k]);complete(k)}
 while(!gateOpen())step(guards.filter(i=>!cleared.has(i)).sort((a,b)=>routeTo(a).length-routeTo(b).length)[0]);
 step(36);times[1].push(elapsed);routeEnemies.push(totals(trace).n);eliteCounts.push(totals(trace).elite);
 newBook(s);cautious=false;
 for(let n=0;n<9;n++){
  let j=planNext(),k=job[j];step(j);
  let {a,t,path}=riddle(k,s);assert(match(k,path.reduce((x,b)=>turn(k,x,b),a),t));complete(k);
  let z=zone(j),e=echoes[z];if(finished(z)){
   assert.equal(e.group.filter(i=>e.stamp(i)===e.stamp(e.target)&&(!e.extra||nodes[i][3]===nodes[e.target][3])).length,1);
   step(e.target);ringAt(at);assert(tunedAt(z))
  }
 }
 while(!gateOpen())step(planNext());
 step(35);notes=score.cycle.slice();assert(verdict());connected();step(55);step(36);times[2].push(elapsed);
 
 let save=stamp();let oldTrace=JSON.stringify([links,score,walk.size,notes,camp]);resume(save);assert.equal(save,stamp());assert.equal(oldTrace,JSON.stringify([links,score,walk.size,notes,camp]));
 let f=flags;reroll();assert.equal(flags,f);assert.equal(solvedSet.size,9);assert(master);connected();
 newBook(s);step(59);step(71);assert(relics.length>=2);assert(links.filter(e=>e[2]==='hunt').every(e=>!status(e,e[0])));
 reroll();assert.equal(relics.length,0);assert(!deepLift)
}
for(difficulty=0;difficulty<3;difficulty++){
 newBook(27182);let rooms=Object.keys(battles).map(Number);
 summary.push([difficulty,totals(rooms),...[0,1,2,4,5].map(z=>totals(rooms.filter(i=>district(i)===z)))])
}
console.log(JSON.stringify({summary,uniqueLayouts:uniqueLayouts.size,city:subgraphs.size,edges:stats(sizes),times:times.map(stats),enemy:stats(routeEnemies),elite:stats(eliteCounts)}))


difficulty=1;for(let n=1;n<=36;n++){
 newBook(n);
 for(let k=0;k<2;k++){at=k===0?62:80;flip()}
 at=harbors[3][0];castPeg();at=1;
 step(65);step(71);
 choosePlan(n%3);let data=stamp(),p=JSON.stringify([links,routeTo(91)]);reroll();resume(data);assert.equal(stamp(),data);assert.equal(JSON.stringify([links,routeTo(91)]),p);
 assert(camp.every(i=>!battles[i]));
 for(let g of [7,18,31,61,73,79,85,91]){
  const cards=compare(g).map(r=>r.card);
  assert(cards[2].n<=cards[1].n&&cards[2].n<=cards[0].n);
  assert(cards[1].steps<=cards[0].steps&&cards[1].steps<=cards[2].steps);
  for(let card of cards)assert(card.stops.every(i=>!battles[i]));
 }
}
console.log('save and restore OK');
}
function survey(){
function render(){}
let hist={},report=[],dark=[],flat=0;
for(let s=1;s<=1000;s++){
 difficulty=1;cautious=false;newBook(s);
 const step=i=>travel(i);
 for(let k=0;k<3;k++){step(locationOf[k]);complete(k)}
 step(echoes[0].target);ringAt(at);
 for(let k of [3,6]){step(locationOf[k]);complete(k)}
 while(!gateOpen())step(guards.filter(i=>!cleared.has(i)).sort((a,b)=>routeTo(a).length-routeTo(b).length)[0]);
 step(36);
 let prev=0,consecutive=0,run=0,streak=0,max=0,sim=0,spent=0,unbroken=0,peak=0;
 const seen=new Set();
 for(let i of trace){
  let b=seen.has(i)?null:battles[i];
  if(!seen.has(i))hist[i]=(hist[i]||0)+1;
  seen.add(i);consecutive=b?.elite?consecutive+1:0;run=Math.max(run,consecutive);
  if(typeof pauseSites!=='undefined'&&pauseSites.has(i)){streak=0;unbroken=0}
  streak=b?streak+1:0;unbroken=b?unbroken+b.n:0;
  if(b?.elite&&typeof pauseSites!=='undefined'&&pauseSites.has(i))consecutive=1;
  max=Math.max(max,streak);peak=Math.max(peak,unbroken);
 }
 let a=totals(trace);
 report.push({minutes:elapsed,n:a.n,elites:a.elite,chain:run,worst:max,peak,revisits:trace.length-seen.size});
}
const metrics={};for(let k of Object.keys(report[0])){let a=report.map(x=>x[k]).sort((a,b)=>a-b);metrics[k]=[a[0],(a[499]+a[500])/2,a[899],a[999]]}
metrics.over180=report.filter(x=>x.minutes>180).length;metrics.triple=report.filter(x=>x.chain>=3).length;metrics.five=report.filter(x=>x.worst>=5).length;metrics.visits=hist;
console.log(JSON.stringify(metrics))


}

function sideTest(){
function render(){}
const assert=require('node:assert/strict');
for(let s=1;s<=1000;s++){
 difficulty=s%3;newBook(s);
 for(let j of [6,18,35,55,36]){travel(j);assert.equal(at,j)}
 assert.equal(puzzlePay(),0);assert.equal(master,false);assert.equal(locksLeft().length,3);assert.equal(detour([35,55]),0);
 for(let k=0;k<9;k++)complete(k);
 assert.equal(locksLeft().length,0);assert.equal(puzzlePay(),9);
 newBook(s);
 assert.equal(evidence,0);assert.equal(gear,0);
 let [l,r]=s%2?[82,83]:[83,82];
 for(let i of [l,87,r])assert(battles[i]);
 travel(l);assert.equal(at,l);const first=trace.find(i=>i===82||i===83);assert.equal(gear,first);
 for(let i of [87,r]){assert(out(at).some(e=>near(e,at)===i));travel(i,false,true);assert.equal(at,i)}
 assert.equal(evidence,7);assert.equal(gear,first);
 fit(r);let data=stamp();resume(data);assert.equal(stamp(),data);assert.equal(gear,r);
 let old=JSON.parse(data);delete old.gear;delete old.evidence;resume(JSON.stringify(old));assert.equal(evidence,7);
 reroll();assert.equal(evidence,7);assert.equal(gear,0);assert.deepEqual([...walk],[1]);let dead=stamp();resume(dead);assert.equal(stamp(),dead)
}
console.log('1000 side routes OK')

}
