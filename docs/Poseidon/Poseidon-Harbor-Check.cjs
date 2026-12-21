// Run only alongside the trusted 1.1 HTML files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const script=n=>fs.readFileSync(path.join(__dirname,'Poseidon-'+n+'.html'),'utf8').split('<script>')[1].split('</script>')[0];
const {db,roads,survey,shape,distances}=new Function(script('Harbor').split('function plot(r)')[0]+"function distances(r,mask,wave){\n // Uniform 50 cm grid, eight headings, forbid cutting diagonally between solid tiles.\n const walls=shape(r,mask),N=2*r.w+1,R=2*r.h+1,all=new Map(),queue=[];\n const add=(x,y)=>y*N+x;\n for(let i=2;i<N-2;i++)for(let j=2;j<R-2;j++){\n  let x=i/2,y=j/2,id=add(i,j);\n  if(walls.some(p=>inside(x,y,p)))continue;\n  let d=wave.area.some(a=>live(a,mask)&&inside(x,y,a))?Infinity:0;\n  all.set(id,{x,y,d,next:null});if(!d)queue.push(id)\n }\n for(let k=0;k<queue.length;k++){\n  let id=queue[k],src=all.get(id);\n  for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){\n   if(!dx&&!dy)continue;\n   let key=id+dy*N+dx,other=all.get(key);\n   if(!other||!all.has(id+dx)||!all.has(id+dy*N))continue;\n   let d=src.d+Math.hypot(dx,dy)/2;\n   if(other.d>d+1e-7){other.d=d;other.next=src;queue.push(key)}\n  }\n }\n let cells=[...all.values()],far=cells.reduce((a,b)=>a.d>b.d?a:b),path=[];\n for(let c=far;c;c=c.next)path.push([c.x,c.y]);\n const miss=t=>cells.filter(c=>c.d>(t-.35)*5.9).length;\n return {total:cells.length,max:far.d,seconds:far.d/5.9+.35,path,miss:miss(wave.time)}\n}\n"+';return {db,roads,survey,shape,distances}')();
const game=new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};difficulty=1;newBook(27182);return {battles,nodes,links,travel,at:()=>at}')();
assert.equal(Object.keys(db).length,36);
let count=0,enemies=0,elite=0,checks=0;
for(let v of Object.values(db)){
 const i=v.id,b=game.battles[i];assert.equal(v.name,game.nodes[i][0]);assert.equal(v.w+'×'+v.h,game.nodes[i][4]);
 assert.equal(v.waves.length,b?.w.length||0);if(!b)continue;
 assert.equal(v.reward,b.reward);assert.equal(v.n,b.n);
 for(let [k,w] of v.waves.entries()){
  let t=b.w[k],p=0,s=0,special=[];
  for(let [door,groups] of Object.entries(w.doors)){
   assert(['W','E','N'].includes(door));
   for(let g of groups){if(g.endsWith('追'))p+=parseInt(g);else if(g.endsWith('射'))s+=parseInt(g);else special.push(g)}
  }
  assert.deepEqual([p,s,special],[t.melee,t.ranged,t.enemy?[t.enemy[0]]:[]]);
  assert.equal(w.number,t.n);count++;enemies+=t.n;elite+=special.length;
  for(let m=0;m<4;m++){let a=survey(v,k,m);assert(a.entry&&a.far,'geometry '+i+'/'+k+'/'+m);checks++}
 }
}
assert.deepEqual([count,enemies,elite,checks],[22,73,7,88]);
function walks(assert,sets){
 for(let a of sets[0])for(let [idx,b]of sets[1].entries()){
  difficulty=1;newBook(27182);
  function go(j){assert(out(at).some(e=>near(e,at)===j),at+' to '+j);travel(j,false,true);assert.equal(at,j)}
  for(let j of a.slice(1).concat(b.slice(1))){if(at===14&&idx===1)low=true;go(j)}
  assert.equal(cleared.size,idx===3?1:2);
  if(idx===3)travel(30);
  travel(35);assert.equal(at,35);go(55);go(35);go(36);assert.equal(puzzlePay(),0);
  reroll();assert.equal(at,1);go(13);go(25);go(35);go(36);assert.equal(puzzlePay(),0)
 }
}
const sets=JSON.parse(script('Harbor').split('const routeSets=')[1].split(';')[0]);
new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};('+walks.toString()+')(arguments[0],arguments[1])')(assert,sets);
let samples=0,critical=0;
for(let r of Object.values(db).filter(r=>r.n)){
 for(let [x,y,a,b] of shape(r,0).concat(r.waves.flatMap(w=>w.area)))
  assert(x>=r.w/2+2||x+a<=r.w/2-2||y+b<=r.h-4,'entry rectangle '+r.id)
}
for(let r of Object.values(db))for(let w of r.waves)for(let m=0;m<4;m++){
 let a=distances(r,m,w);assert.equal(a.miss,0,'exit '+r.id+' '+m);samples+=a.total;
 critical=Math.max(critical,a.seconds/w.time)
}
console.log({count,enemies,elite,checks,samples,critical,walks:8,returns:8})
