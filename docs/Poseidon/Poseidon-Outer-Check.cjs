// Run only alongside the trusted 1.1 HTML files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const script=n=>fs.readFileSync(path.join(__dirname,'Poseidon-'+n+'.html'),'utf8').split('<script>')[1].split('</script>')[0];
const {db,roads,survey,distances}=new Function(script('Outer').split('function plot(r)')[0]+';return {db,roads,survey,distances}')();
const game=new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};difficulty=1;newBook(27182);return {battles,nodes,links,travel,at:()=>at}')();
assert.equal(Object.keys(db).length,19);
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
assert.deepEqual([count,enemies,elite,checks],[16,70,5,64]);
for(let m=0;m<4;m++){
 const run=distances(db[30],m);assert.equal(run.after,0);assert(run.miss>0);assert(run.max<=16.5)
}
function validate(assert){
 const entries=[56,62,68];
 let count=0, gaps=0, missing=0;
 for(let s=1;s<=1000;s++){
  difficulty=s%3;newBook(s);
  const limit=i=>i>=25&&i<=34||i>=49&&i<=54;
  const routes=links.filter(e=>e[2]==='descent'&&entries.includes(e[1]));
  assert.equal(routes.length,3);assert.equal(routes.find(e=>e[1]===56)[0],30);
  for(let cut of [0,1]){
   shut=new Set(cut?[shifts[2]]:[]);
   let q=new Set([25]);
   for(let a of q)for(let edge of out(a)){let b=near(edge,a);if(limit(b))q.add(b)}
   if(q.size!==16)missing++;
   for(let [a,b] of routes){count++;if(!q.has(a))gaps++}
  }
 }
 console.log({count,gaps,missing});
 assert.equal(gaps,0);assert.equal(missing,0);
 const paths=[[25,26,49,27,50,28,29,30,56],[25,26,33,31,51,28,62],[25,52,34,33,53,32,54,68]];
 for(let [k,path] of paths.entries()){
  difficulty=1;newBook(27182);if(k)travel(6);travel(18);travel(25);assert.equal(at,25);
  const go=j=>{assert(out(at).some(e=>near(e,at)===j),at+' cannot reach '+j);travel(j,false,true);assert.equal(at,j)};
  assert(!out(25).some(e=>[35,80].includes(near(e,25))));
  assert(out(25).some(e=>near(e,25)===13));assert(!path.slice(1).some(i=>walk.has(i)));
  for(let j of path.slice(1))go(j);
  assert.equal(totals(path.slice(0,-1)).n,[53,9,17][k]);assert.equal(cleared.size,2);
  assert(!solved(flags,35));assert(!deepLift);
  for(let j of [[57,58,60,61,74,75,82,84,79],[64,65,66,67,78,83,81,91],[69,70,72,73,76,89,85]][k])go(j);
  assert(deepLift);assert(!solved(flags,35));go(35);go(55);go(35);go(36);
  assert.equal(puzzlePay(),0);assert(!master);reroll();go(13);go(25);go(35);go(36);
 }
 console.log('3 walks without puzzles, 3 old town visits and 3 shortcut returns OK')
}
new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};('+validate.toString()+')(arguments[0])')(assert);
