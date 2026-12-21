// Run only alongside the trusted 1.1 HTML files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const script=n=>fs.readFileSync(path.join(__dirname,'Poseidon-'+n+'.html'),'utf8').split('<script>')[1].split('</script>')[0];
const {db,roads,survey}=new Function(script('Deep').split('function plot(r)')[0]+';return {db,roads,survey}')();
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
assert.deepEqual([count,enemies,elite,checks],[37,245,10,148]);
function checkDeep(assert) {
 let n=0,isolated=0;
 for(let s=1;s<=1000;s++){
  difficulty=s%3;newBook(s);
  const starts=links.filter(e=>e[2]==='descent'&&e[1]>=74).map(e=>e[1]);
  assert.equal(new Set(starts).size,3);
  for(let i of exitsB){
   const gate=links.find(e=>e[0]===i&&e[2]==='gate');assert(status(gate,i));
   cleared.add(6);assert(status(gate,i));cleared.add(18);assert(!status(gate,i));cleared.clear()
  }
  for(let k=0;k<2;k++){
   if(k)reverseWays(1);
   for(let start of starts)for(let goal of exitsB){
    function can(ignore){
     let seen=new Set([start]);
     for(let i of seen)for(let e of out(i)){
      let j=near(e,i);if(j<74||ignore&&exitsB.includes(j)&&j!==goal)continue;
      seen.add(j)
     }
     return seen.has(goal)
    }
    assert(can(false),'seed '+s+' '+start+' '+goal);
    if(!can(true))isolated++;
    n++
   }
  }
 }
 assert.equal(isolated,0);assert.equal(n,18000);
 console.log(n+' approach checks, '+isolated+' need a second captain');
 for(let p of [[61,74,75,82,84,79],[73,76,89,85],[67,78,83,81,91],[73,76,77,80,88,91]]){
  difficulty=1;newBook(27182);travel(6);travel(18);travel(p[0]);assert.equal(at,p[0]);
  for(let j of p.slice(1).concat([35,36])){assert(out(at).some(e=>near(e,at)===j));travel(j,false,true);assert.equal(at,j)}
  assert(!master&&!puzzlePay());reroll();travel(36);assert.equal(at,36)
 }
 console.log('4 walks with no puzzles and 4 rematches OK');
}
new Function(script('Atlas').split('function palace(i){')[0]+';function render(){};('+checkDeep.toString()+')(arguments[0])')(assert);
