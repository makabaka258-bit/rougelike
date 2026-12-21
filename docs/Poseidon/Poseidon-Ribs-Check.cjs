// Run only alongside the trusted 1.1 HTML files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const script=n=>fs.readFileSync(path.join(__dirname,'Poseidon-'+n+'.html'),'utf8').split('<script>')[1].split('</script>')[0];
const {db,roads,survey}=new Function(script('Ribs').split('function plot(r)')[0]+';return {db,roads,survey}')();
const game=new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};difficulty=1;newBook(27182);return {battles,nodes,links,travel,at:()=>at}')();
assert.equal(Object.keys(db).length,18);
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
assert.deepEqual([count,enemies,elite,checks],[37,209,10,148]);
for(let route of [[30,56,57,58,60,61,74],[28,62,64,65,66,67,78],[54,68,69,70,71,72,73,76],[58,59,60],[64,66],[70,72]]){
 for(let i=1;i<route.length;i++){
  let a=route[i-1],b=route[i];
  assert(roads.some(([x,y,t,l,one])=>a===x&&b===y||!one&&a===y&&b===x));
  assert(game.links.some(e=>e.slice(0,2).includes(a)&&e.slice(0,2).includes(b)))
 }
}
console.log('OK: 37 waves / 209 actors / 10 elites / 148 geometry checks / 6 routes');
