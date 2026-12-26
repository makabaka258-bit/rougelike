using System;
using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;

// Standalone B street test. Isolated A05 derivative with B18 verticality checks and street steering.
[RequireComponent(typeof(CombatRoom))]
public sealed partial class KiteWalk:MonoBehaviour {
 [Serializable] public class Interior { public Vector3 at,entry,exit; public string title,lore; }
 public Interior[] halls;
 public Vector3[] west,low,high,north,reach,chime,ledge,strand,quay,stair,bypass,nook;
 readonly Vector3[] traces={P(-80,18),P(-61,20.5f),P(-80,18,3.6f),P(-61,20.5f,4.65f),P(-71,29,6.65f),P(48.6f,51,4.28f),P(49,40,4.28f),P(-44.5f,22),P(-39,22),P(-44.5f,30.5f),P(-42,22,5.45f),P(-14,28,6.12f),P(-.5f,39.5f,7.48f),P(15,29.5f,6.72f)};
 readonly string[] relics={"熏线作坊","船桨修补间","晒绛台","候雨庭","引星灯台","听铜阁","归声飞檐","炉灰里的半印","两本盐粮账","余火密窖","藏籽花台","空秤庭","白芷医舍","抹名抄廊"};
 readonly string[] fragments={"黑线里搓着碎贝。夜里把它拴在门上，逃难的人也摸得出路。","这把桨的两头都削得很薄。孩子也能划得动。","祭日只许晒白布。染匠把红布藏在白布下，等到落日才翻过来。","缸壁有一道低低的缺口，干旱时能从屋下接走溢出来的水。","旧灯芯里夹着一条红线，线头一直垂到楼下。","铸工故意留下一道细缝。这里的钟声只有城里人能辨认。","屋檐下的暗号只有两声。一声收绳，一声放船。","今日的盐饼只有一半刻着三叉戟。另一半印模似乎压在隔壁的账页上。","账房替溺死的人保留了一份口粮。第三列留下烘炉上的半枚印痕。","窖里没有钱。四十袋种子上各系一条小船的名字。你获得三次祈愿。","药草下有两排麦苗。烘炉的余温让它们熬过了盐霜。","秤砣里掏空的半斤，是每家偷偷留下的晚餐。","一封没有送出的家书。‘妹妹，你沿屋顶走，莫在桥上亮灯。’","抄手用铜刀刮掉了逃船者的名字，纸背却留下了他们的去向。"};
 int kept,atMark=-1,guide;
 int Marks{get{int n=0;for(int i=kept;i>0;i>>=1)n+=i&1;return n;}}
 void Mark(bool interact){
  atMark=-1;
  for(int j=0;j<traces.Length;j++){
   if(Gap(here,traces[j])>1.68f||Mathf.Abs(here.y-traces[j].y)>.46f||room.Blocked(here,traces[j]-here))continue;
   atMark=j;
   if(interact){
    int bit=1<<j;bool fresh=(kept&bit)==0;
    if(fresh){kept|=bit;bank+=j==9?3:1;}
    var msg=fragments[j];
    if((kept&384)==384&&!unlocked){Latch(true);msg+="　两半印模合拢，烘炉背面的铜门已沉入地槽。";}
    if((kept&96)==96&&fresh&&j>=5&&j<=6){bank++;msg+="　听懂两声暗号，额外获得一次祈愿。";}
    if((kept&31)==31&&fresh&&j<5){bank+=2;msg+="　五处旧记拼合。染匠曾用红帆和灯火为逃船指路，额外获得两次祈愿。";}
    Say(relics[j]+"　"+msg,9);
    Toll(j);
   }
   return;
  }
 }
 public Vector3[] inner,outer,loop;
 readonly Vector3[] posts={P(-63,-5),P(-57,-5),P(-48,-3),P(-9,-12,-.75f),P(-7,-4,-.75f),P(9,-14,-.75f),P(13,-20,-.75f),P(36,31),P(47,19),P(49,27),P(57,30),P(-67,64,-.75f),P(-53,48,-.75f),P(-48,72,-.75f),P(-44.5f,24.81f),P(-42,22,5.45f),P(-14,28,6.12f),P(15,29.5f,6.72f),P(27,42,5.21f),P(48.6f,51,4.28f),P(-78,18,3.6f),P(-10,28,6.12f),
  P(-67,-21),P(-20,-22,-.75f),P(24,-6,-.75f),P(61,19),P(-5,46),P(9,50),P(-87,62,-.75f),P(-80,46,-.75f),P(-60,19)};
 readonly Vector3[] districts={P(-46,-9),P(0,-6,-.75f),P(39,22),P(0,48),P(-69,62,-.75f)};
 readonly string[] names={"万灯空龛道","内闩潮牢","半潮哑钟室","回流井驿","退水空坛"};
 readonly Vector3 start=P(-80,1);
 CombatRoom room;
 Camera cam;
 bool map,testing,screening;
 bool[] read;
 int near=-1,bank;
 float until,survey;
 string note="";
 float[] delay;
 Vector3[] prev;
 Font font;
 Vector3 here=>room.Player.transform.position;
 static float Gap(Vector3 a,Vector3 b)=>Blocks.Flat(a-b).magnitude;
 int Count(bool live){int n=0;foreach(var e in room.Enemies)if(live?e.Targetable:e.Life>0)n++;return n;}
 static bool Shooter(int i)=>i==2||i==5||i==9||i==13||i==17||i==19||i==24||i==27||i==29;
 void Start(){
  bool checkDemo=Array.IndexOf(Environment.GetCommandLineArgs(),"-checkdemo")>=0;
  testing=checkDemo||Array.IndexOf(Environment.GetCommandLineArgs(),"-teststreets")>=0;
  filming=Array.IndexOf(Environment.GetCommandLineArgs(),"-tourstreets")>=0;
  bool hud=Array.IndexOf(Environment.GetCommandLineArgs(),"-hudstreets")>=0;
  continuity=Array.IndexOf(Environment.GetCommandLineArgs(),"-audittown")>=0;
  screening=continuity||filming||hud||Array.IndexOf(Environment.GetCommandLineArgs(),"-previewstreets")>=0;
  try{
   room=GetComponent<CombatRoom>();room.enabled=false;
   cam=room.view;cam.ResetAspect();
   room.SwapRequested+=Swap;
   Application.targetFrameRate=60;
   if(testing)Debug.Log("B18 flat clearance "+ClearLanes(Span));
   maxHealth=new int[posts.Length];
   BuildStreets();
   if(testing)Debug.Log("B19 flat clearance "+ClearLanes(1));
   // Keep all guards on their original floor. Move ten off door jambs,
   // parapets and stalls into clear space for a complete radial dodge.
   posts[1].z+=.45f;
   posts[2].x+=1.8f;
   posts[3].x-=.9f;
   posts[4]+=new Vector3(-.9f,0,-2.25f);
   posts[5].z-=.9f;
   posts[7]+=new Vector3(1.35f,0,-.9f);
   posts[8]+=new Vector3(-2.7f,0,-.9f);
   posts[13]+=new Vector3(-1.35f,0,-2.25f);
   posts[14].x-=.45f;
   posts[18]+=new Vector3(-.45f,0,.45f);
   if(!testing)font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},20);
   shutter=GameObject.Find("Counterweight door");shut=shutter.transform.position;
   room.StreetDirection=Steer;Begin();
   if(!testing&&(!screening||hud||filming))sunlight.AfterScene=PaintChart;
   if(testing){if(checkDemo)ProveJourney();else Proof();Application.Quit(0);}
   if(continuity){CheckContinuity();Application.Quit(0);return;}
   if(screening)StartCoroutine(filming?FilmJourney():hud?InterfaceShots():Preview());
   if(!testing&&!screening&&Array.IndexOf(Environment.GetCommandLineArgs(),"-openatlas")>=0){map=true;Follow();}
  }catch(Exception e){Debug.LogException(e);if(testing||screening)Application.Quit(1);}
 }
 void Swap(){room.Player.Equip(room.Player.Equipped==Weapon.Crescent?Weapon.Lyre:Weapon.Crescent);}
 void Begin(){
  snapView=true;Latch(false);lastGoal=new Vector3(1000,0,0);
  var list=new EnemySpawn[posts.Length];
  for(int i=0;i<posts.Length;i++)list[i]=new EnemySpawn{at=posts[i],kind=Shooter(i)?EnemyKind.Oracle:EnemyKind.Pursuer};
  room.Begin(new RoomRequest{runId=Guid.NewGuid().ToString("N"),roomId="B21-Streets",settlementId="Preview",bounds=new Rect(-132*Span,-70*Span,242*Span,188*Span),spawn=start,weapon=Weapon.Crescent,enemies=list});
  room.Player.GetComponent<CharacterController>().minMoveDistance=0;
  room.Player.GetComponent<CharacterController>().stepOffset=.256f;
  foreach(var e in room.Enemies)e.GetComponent<CharacterController>().stepOffset=.256f;
  delay=new float[posts.Length];prev=(Vector3[])posts.Clone();
  for(int i=0;i<posts.Length;i++){maxHealth[i]=room.Enemies[i].Life;room.Enemies[i].gameObject.SetActive(false);}
  if(!testing)cast.Bind(room);
  read=new bool[halls.Length];map=false;survey=0;bank=0;near=-1;kept=0;atMark=-1;StartPassage();
  Physics.SyncTransforms();Follow();
 }
 void Say(string msg,float t=5){note=msg;until=t;}
 static bool Floor(Vector3 at,out Vector3 result){
  result=at;
  if(!Physics.Raycast(at+Vector3.up*.34f,Vector3.down,out var hit,.72f,CombatRoom.Walls))return false;
  var n=hit.collider.name;
  if(n!="Walkable"&&n!="Road"&&n!="Towpath")return false;
  result.y=hit.point.y;
  return true;
 }
 static void Anchor(Transform t,Vector3 from){
  var probe=t.position;probe.y=from.y;
  if(!Floor(probe,out var spot)||Mathf.Abs(spot.y-from.y)>.29f){
   // The controller already slides along solid walls. Do the same for an
   // open ledge, rather than cancelling the entire diagonal movement.
   spot=from;
   var delta=probe-from;
   if(delta.sqrMagnitude>.000001f&&delta.sqrMagnitude<.26f){
    float best=0;
    for(int k=0;k<8;k++){
     var axis=Quaternion.Euler(0,k*45,0)*Vector3.forward;
     float distance=Vector3.Dot(delta,axis);
     if(distance<=best)continue;
     if(!Floor(from+axis*distance,out var q)||Mathf.Abs(q.y-from.y)>.29f)continue;
     if(Physics.SphereCast(from+Vector3.up*.8f,.43f,axis,out _,distance,CombatRoom.Walls))continue;
     best=distance;spot=q;
    }
   }
  }
  if((spot-t.position).sqrMagnitude>1e-9f)t.position=spot;
 }
 void Reveal(float dt){
  int n=Count(true);
  for(int i=0;i<posts.Length;i++){
   var e=room.Enemies[i];if(e.Life==0)continue;
   float gap=Gap(here,posts[i]);
   if(e.Targetable){
    if(gap>22*Span||Gap(e.transform.position,posts[i])>20*Span||Gap(here,e.transform.position)>26*Span){
     e.ReturnToWatch();
     e.gameObject.SetActive(false);e.transform.position=posts[i];delay[i]=0;n--;
    }
   }else if(Mathf.Abs(here.y-posts[i].y)<1.35f&&gap<(Shooter(i)?11.5f:10.5f)&&!room.Blocked(here,posts[i]-here)&&n<3){
    delay[i]+=dt;
    if(delay[i]>=.78f){e.gameObject.SetActive(true);n++;delay[i]=0;}
   }else delay[i]=0;
   prev[i]=e.transform.position;
  }
 }
// Connect the actual spaces, retaining the two heights when a road passes beneath another one.
 readonly List<Vector3> nodes=new();
 readonly List<List<int>> adj=new();
 float[] cost;
 bool[] closed;
 Vector3 lastGoal=new Vector3(1000,0,0);
 bool Passable(Vector3 a,Vector3 b){
  var v=b-a;
  if(Mathf.Abs(v.y)>Blocks.Flat(v).magnitude*.66f+.19f)return false;
  if(v.magnitude<.08f)return true;
  if(Physics.SphereCast(a+Vector3.up*.83f,.39f,v.normalized,out _,v.magnitude,CombatRoom.Walls))return false;
  int cnt=Mathf.CeilToInt(v.magnitude/.57f);
  float y=a.y;
  for(int i=1;i<cnt;i++){
   var point=Vector3.Lerp(a,b,i/(float)cnt);
   if(!Floor(point,out var foot)||Mathf.Abs(point.y-foot.y)>.22f||Mathf.Abs(foot.y-y)>.44f)return false;
   y=foot.y;
  }
  return true;
 }
 void Network(){
  if(nodes.Count>0)return;
  void Add(Vector3 v){
   foreach(var n in nodes)if((n-v).sqrMagnitude<.22f)return;
   if(!Floor(v,out var foot))return;
   int k=nodes.Count;nodes.Add(foot);adj.Add(new());
   for(int i=0;i<k;i++)if((foot-nodes[i]).sqrMagnitude<=10.24f&&Passable(foot,nodes[i])){
    adj[i].Add(k);adj[k].Add(i);
   }
  }
  foreach(var line in new[]{high,low,north,west,reach,ledge,chime,strand,quay,bypass,stair,nook,loop,inner,outer}){
   for(int k=1;k<line.Length;k++){
    int n=Mathf.CeilToInt(Vector3.Distance(line[k-1],line[k])/1.65f);
    for(int j=0;j<=n;j++)Add(Vector3.Lerp(line[k-1],line[k],j/(float)n));
   }
  }
  foreach(var route in havens)for(int k=1;k<route.Length;k++){
   int n=Mathf.CeilToInt(Vector3.Distance(route[k-1],route[k])/1.65f);
   for(int j=0;j<=n;j++)Add(Vector3.Lerp(route[k-1],route[k],j/(float)n));
  }
  foreach(var hall in halls){Add(hall.entry);Add(hall.at);Add(hall.exit);}
  cost=new float[nodes.Count];closed=new bool[cost.Length];
 }
 void Distances(Vector3 goal){
  if((lastGoal-goal).sqrMagnitude<.26f)return;
  lastGoal=goal;
  for(int i=0;i<nodes.Count;i++){
   float d=(nodes[i]-goal).magnitude;
   cost[i]=d<=5.1f&&Passable(nodes[i],goal)?d:float.PositiveInfinity;
   closed[i]=false;
  }
  for(;;){
   int k=-1;float best=float.PositiveInfinity;
   for(int i=0;i<cost.Length;i++)if(!closed[i]&&cost[i]<best){best=cost[i];k=i;}
   if(k<0)break;
   closed[k]=true;
   foreach(int adjId in adj[k]){
    float total=best+(nodes[k]-nodes[adjId]).magnitude;
    if(total<cost[adjId])cost[adjId]=total;
   }
  }
 }
 Vector3 Steer(Vector3 a,Vector3 b){
  if(Passable(a,b))return Blocks.Flat(b-a).normalized;
  Distances(b);
  float best=float.PositiveInfinity;int via=-1;
  for(int i=0;i<nodes.Count;i++){
   if(cost[i]>best)continue;
   float gap=(nodes[i]-a).magnitude;
   if(gap<.3f||gap>4.8f||cost[i]+gap*.92f>=best||!Passable(a,nodes[i]))continue;
   best=cost[i]+gap*.92f;via=i;
  }
  if(via>=0)return Blocks.Flat(nodes[via]-a).normalized;
  var v=Blocks.Flat(b-a).normalized;
  foreach(float angle in detour){
   var d=Quaternion.Euler(0,angle,0)*v;
   if(Floor(a+d*.69f,out var q)&&Passable(a,q))return d;
  }
  return Vector3.zero;
 }
 static readonly float[] detour={0,38,-38,74,-74,113,-113};

 void SimulateInput(float dt,CombatInput f,bool enemies=true){
  int substeps=Mathf.Clamp(Mathf.CeilToInt(dt*60-.00001f),1,3);
  for(int j=0;j<substeps&&room.Player.Life>0;j++){
   Step(dt/substeps,f,enemies);
   f.attackDown=f.dodge=f.morph=f.specialDown=f.specialUp=f.swap=f.interact=false;
   f.cycle=f.power=0;
  }
 }
 GameObject shutter;
 Vector3 shut;
 bool unlocked;
 void Latch(bool open){
  unlocked=open;
  shutter.transform.position=shut+Vector3.up*(open?-3.31f:0);
  Physics.SyncTransforms();
 }
 void Visit(bool interact){
  near=-1;
  for(int j=0;j<halls.Length;j++){
   if(Mathf.Abs(here.y-halls[j].at.y)>.52f||Gap(here,halls[j].at)>1.6f||room.Blocked(here,halls[j].at-here))continue;
   near=j;
   if(interact){
    if(!read[j]){read[j]=true;bank++;}
    Say(halls[j].title+"　"+halls[j].lore,8);
   }
   break;
  }
 }
 void Step(float dt,CombatInput f,bool enemies=true){
  until-=dt;
  if(!delivered&&room.Player.Life>0)passage+=dt;
  if(enemies)Reveal(dt);
  Vector3 p=here;
  if(!room.Finished)room.Simulate(dt,f);
  else if(room.Player.Life>0){room.Player.TickBuff(dt);if(f.swap)Swap();room.Player.Tick(dt,f);}
  Anchor(room.Player.transform,p);
  if(enemies)for(int i=0;i<posts.Length;i++)if(room.Enemies[i].Targetable)Anchor(room.Enemies[i].transform,prev[i]);
  Physics.SyncTransforms();
  if(room.Player.Life>0){Visit(f.interact);Mark(f.interact);Signal(f.interact);}
 }
 void Use(){
  if(bank<1||room.Player.BuffCooldown>0||room.Player.Life==0)return;
  room.Player.Inspire();bank--;Say("祈愿已生效，持续 15 秒。",2);
 }
  void Update(){
  if(testing||screening||!room||!room.Player)return;
  bool escape=Input.GetKeyDown(KeyCode.Escape);
  bool confirm=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
  if(portrait){PortraitInput(escape);return;}
  if(Input.GetKeyDown(KeyCode.R)){Begin();return;}
  if(ending||room.Player.Life<=0){
   if(escape)Application.Quit();
   else if(ending&&confirm){ending=false;Say("渡船已经离港。你可以留在街上寻找其他旧记。");}
   return;
  }
  if(escape){
   if(map){map=false;Follow();}
   else if(help)help=false;
   else paused=!paused;
   return;
  }
  if(paused){if(confirm)Application.Quit();return;}
  if(Input.GetKeyDown(KeyCode.M)){map=!map;Follow();return;}
  if(map){if(AtlasInput()){map=false;Follow();}return;}
  if(room.Player.Life==0)return;
  if(Input.GetKeyDown(KeyCode.C)){OpenPortrait();return;}
  if(Input.GetKeyDown(KeyCode.G))PickGuide(NextGuide);
  if(Input.GetKeyDown(KeyCode.H))help=!help;
  if(Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus))zoomGoal=Mathf.Min(13.5f,zoomGoal+1);
  if(Input.GetKeyDown(KeyCode.Equals)||Input.GetKeyDown(KeyCode.KeypadPlus))zoomGoal=Mathf.Max(8.15f,zoomGoal-1);
  float target=Input.GetKey(KeyCode.V)?1f:0;
  survey=Mathf.MoveTowards(survey,target,Time.deltaTime*(target>0?1.4f:2.75f));
  if(Input.GetKeyDown(KeyCode.F))Use();
  var f=room.InputSource.Read(cam,here);
  f.move=cam.transform.right*f.move.x+Blocks.Flat(cam.transform.forward).normalized*f.move.z;
  SimulateInput(Mathf.Min(.05f,Time.deltaTime),f);Follow();
 }
 System.Collections.IEnumerator Preview(){
  yield return new WaitForEndOfFrame();
  string path=System.IO.Path.GetDirectoryName(Application.dataPath)+"/Stills/";
  System.IO.Directory.CreateDirectory(path);
  for(int k=0;k<28+halls.Length;k++){
   if(k>=24+halls.Length){
    int form=k-24-halls.Length;
    Begin();Place(P(-44.5f,22));guide=0;
    if(form>=2)Swap();
    if(form%2==1)room.Player.TransformWeapon();
    for(int j=0;j<72;j++)Step(1f/60,new CombatInput{aim=new Vector3(.18f,0,-.98f).normalized},false);
    zoom=zoomGoal=2.55f;
    yield return new WaitForSeconds(.24f);
   }
   else if(k>=24){Begin();Place(halls[k-24].at);Visit(false);Mark(false);}
   if(k<24)guide=1;
   if(k==0){Place(P(-66,-5));for(int i=0;i<65;i++)Step(1f/60,new CombatInput{aim=Vector3.right});}
   if(k==1){Begin();Place(halls[0].at);Visit(false);}
   if(k==2){map=true;cam.aspect=16f/9;}
   if(k==3){map=false;survey=1;Place(P(-61,-5));}
   if(k>3&&k<18){if(k==13)Latch(true);survey=0;Place(traces[k-4]);Visit(false);Mark(false);}
   if(k==18||k==19){
    Begin();Place(k==18?P(-17.5f,28,6.12f):P(-44.5f,22));
    for(int j=0;j<94;j++)Step(1f/60,new CombatInput{aim=Vector3.right});
   }
   if(k==20){Begin();Place(P(-14,17.5f,2.685f));}
   if(k==21){Begin();Place(P(0,28.75f,6.42f));}
   if(k==22){Begin();Place(P(-80,11.5f));}
   if(k==23){Begin();Place(P(-39,22));}
   Follow();
   yield return null;yield return new WaitForEndOfFrame();
   var old=RenderTexture.active;
   var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
   cam.aspect=16f/9;
   if(k>=24+halls.Length)cam.orthographicSize=2.14f;
   cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
   var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
   frame.ReadPixels(new Rect(0,0,1280,720),0,0);frame.Apply();
   cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
   System.IO.File.WriteAllBytes(path+"Street"+k+".png",frame.EncodeToPNG());Destroy(frame);
  }
  zoom=zoomGoal=10.15f;
  yield return ViewAudit();
  if(!sightPassed)yield break;
  Debug.Log("PASS B21 screens");Application.Quit(0);
 }
 void Place(Vector3 p){
  var ctrl=room.Player.GetComponent<CharacterController>();ctrl.enabled=false;
  room.Player.transform.position=p;ctrl.enabled=true;Physics.SyncTransforms();
 }
 int steps;
 void Traverse(Vector3[] route,string id){
  Place(route[0]);
  for(int j=1;j<route.Length;j++){
   int count=0;
   while(Gap(here,route[j])>.112f){
    var f=Blocks.Flat(route[j]-here).normalized;
    Step(1f/60,new CombatInput{move=f,aim=f},false);
    steps++;
    if(++count>800)throw new Exception("Stuck "+id+" "+j+" from "+here+" to "+route[j]);
   }
   if(Mathf.Abs(here.y-route[j].y)>.27f)throw new Exception("Elevation "+id+" "+j+" "+here);
  }
 }
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
void CheckTiers(){
  const float dt=1f/60;
  CombatEnemy Put(int index,Vector3 p){
   var e=room.Enemies[index];e.transform.position=p;e.gameObject.SetActive(true);Physics.SyncTransforms();return e;
  }
  Begin();
  Place(P(-44.5f,25.6f));
  Require(!Passable(here,nook[4]),"door has no collider");
  Place(traces[8]);Step(dt,new CombatInput{interact=true},false);Require(!unlocked,"partial clue");
  Place(traces[7]);Step(dt,new CombatInput{interact=true},false);
  Require(unlocked&&Passable(nook[2],nook[4]),"door did not lift");
  Debug.Log("TEST closed gate, reverse clue order, open gate, both ways");
  for(int mode=0;mode<3;mode++){
   Begin();
   float y=mode==2?5.45f:0;
   Vector3 from=P(-45.6f,22,y),to=P(-45.6f,22,mode==0?5.45f:mode==1?0:5.45f)+Vector3.right*1.65f;
   Place(from);var e=Put(15,to);
   int hp=e.Life;
   e.Stun(6);
   var lockOn=new TargetSelector();lockOn.Update(room,from,Vector3.right,0);
   Require((lockOn.Selected==e)==(mode!=0),"lock floor "+mode);
   room.Pulse(4,5);Require(e.Life==hp-(mode==0?0:5),"pulse floor "+mode);
   e.PullTo(to);hp=e.Life;
   room.Arrow(from,Vector3.right,7,false);
   room.Shoot(from,Vector3.right,0,true);
   room.Melody(from,e,6);
   for(int i=0;i<24;i++)room.Advance(dt);
   Require(e.Life==hp-(mode==0?0:13),"arrows floor "+mode+" "+e.Life+" vs "+hp);
   hp=e.Life;Place(from);
   for(int i=0;i<38;i++)Step(dt,new CombatInput{attack=true,attackDown=i==0,aim=Vector3.right},false);
   Require((e.Life<hp)==(mode!=0),"melee floor "+mode);
   Debug.Log("TEST tier target, pulse, arrow, melody, melee mode="+mode);
  }
  for(int test=0;test<3;test++){
   Begin();
   float floor=test==1?0:5.45f;
   Place(P(-43.5f,22,floor));
   var from=P(-43.5f,22,test==0?0:floor)-Vector3.right*2.7f;
   room.Shoot(from,Vector3.right,0,true);
   for(int i=0;i<42;i++)room.Advance(dt);
   Require(room.Player.Life==(test==0?100:88),"hostile floor "+test);
  }
  Begin();Place(P(-38.8f,24.3f));
  room.Shoot(P(-45,24.3f),Vector3.right,0,true);
  for(int i=0;i<90;i++)room.Advance(dt);
  Require(room.Player.Life==100,"wall penetration");
  Debug.Log("TEST hostile shots above, below, across slab and through wall");
  for(int d=0;d<2;d++){
   Begin();Place(d==0?P(-14,18,-.75f+7*6.87f/13):P(-14,19,-.75f+8*6.87f/13));
   var p=here;var axis=Vector3.forward*(d==0?1:-1);
   for(int j=0;j<14;j++)SimulateInput(1f/30,new CombatInput{dodge=j==0,aim=axis,move=axis},false);
   Debug.Log("TEST stair dodge "+p+" -> "+here);
   Require(Vector3.Dot(here-p,axis)>1.8f&&Floor(here,out _),"dodge off stairs");
  }
  for(int dir=0;dir<=1;dir++){
   Begin();
   Vector3 down=P(-14,9.8f,-.75f),up=P(-14,28,6.12f);
   Place(dir==0?up:down);var e=Put(16,dir==0?down:up);
   prev[16]=e.transform.position;float original=e.transform.position.y;int frames=0;
   for(;frames<1650&&room.Player.Life==100;frames++){
    Step(dt,new CombatInput(),false);
    if(frames==230||frames==360)Debug.Log("TEST stair "+dir+" @"+frames+" "+prev[16].ToString("F4")+" to "+e.transform.position.ToString("F4")+" steer "+Steer(prev[16],here));
    Anchor(e.transform,prev[16]);
    Physics.SyncTransforms();prev[16]=e.transform.position;
    if(frames==0)original=prev[16].y;
    if(Mathf.Abs(e.transform.position.y-here.y)>1.1f)Require(!e.WindingUp,"wound up across floors");
   }
   Debug.Log("TEST pursuit "+dir+" start="+original+" end="+e.transform.position+" hp="+room.Player.Life+" frames="+frames);
   Require(room.Player.Life<100&&Mathf.Abs(e.transform.position.y-here.y)<1.08f,"stairs "+dir);
  }
  Begin();Place(P(-14,25,6.12f));
  for(int k=0;k<54;k++)Step(dt,new CombatInput());
  Require(room.Enemies[16].Targetable,"stair aggro");
  for(int k=0;k<355&&here.z>10*Span;k++)Step(dt,new CombatInput{move=Vector3.back,aim=Vector3.back});
  Require(here.y<-.5f,"escaped downstairs");
  for(int k=0;k<1100&&room.Player.Life==100;k++)Step(dt,new CombatInput());
  Require(room.Player.Life<100&&room.Enemies[16].transform.position.y<.45f,"live chase "+here+" "+room.Enemies[16].transform.position);
  Debug.Log("TEST alert, run down full stair under pursuit, intercepted at "+here);
  Begin();Place(P(-44.5f,22));for(int i=0;i<118;i++)Step(dt,new CombatInput());
  Require(room.Enemies[14].Targetable&&!room.Enemies[15].Targetable,"roof post alerted from bakery");
  Begin();Place(P(-44.5f,22,5.45f));for(int i=0;i<118;i++)Step(dt,new CombatInput());
  Require(!room.Enemies[14].Targetable&&room.Enemies[15].Targetable,"bakery post alerted from roof");
  for(int i=0;i<420&&room.Enemies[15].Life>0;i++)Step(dt,new CombatInput{attack=true,attackDown=i%24==0,aim=room.Enemies[15].transform.position-here});
  Require(room.Enemies[15].Life==0&&room.Player.Life>0,"roof engagement");
  Debug.Log("TEST actual rooftop guard defeated, bakery inactive, player hp="+room.Player.Life);
 }

 void Proof(){
  foreach(var pt in posts)Require(Floor(pt,out var _)&&!Physics.CheckCapsule(pt+Vector3.up*.53f,pt+Vector3.up*1.21f,.47f,1),"post "+pt);
  foreach(var path in new[]{inner,outer,loop}){
   int old=steps;
   Traverse(path,"out");Array.Reverse(path);Traverse(path,"back");Array.Reverse(path);
   Debug.Log("TEST bidirectional "+path.Length+" steps="+(steps-old));
  }
  foreach(var h in halls){
   Traverse(new[]{h.entry,h.at,h.exit},h.title);Traverse(new[]{h.exit,h.at,h.entry},h.title);
   Place(h.at);Visit(true);Visit(true);
  }
  Require(bank==halls.Length,"claims "+bank);Use();Use();Require(bank==12&&room.Player.BuffTime>14,"blessing");
  Debug.Log("TEST 13 halls both ways, single claim + cooldown, total steps="+steps);
  Begin();int baseSteps=steps;
  foreach(var path in new[]{west,low,high,north,reach,chime,ledge,strand,quay,stair,bypass}){
   int init=steps;Traverse(path,"new "+path.Length);Array.Reverse(path);Traverse(path,"return "+path.Length);Array.Reverse(path);
   Debug.Log("TEST roof route "+path.Length+" steps="+(steps-init));
  }
  Debug.Log("TEST deck steps="+(steps-baseSteps));
  for(int i=0;i<traces.Length;i++){
   Place(traces[i]);Mark(true);Mark(true);Require(atMark==i&&Marks==i+1,"height mark "+i);
  }
  Require(kept==16383&&bank==19&&unlocked,"bonus "+kept+" "+bank);
  Traverse(nook,"larder");Array.Reverse(nook);Traverse(nook,"exit");Array.Reverse(nook);
  Debug.Log("TEST total steps "+steps);
  Place(P(49,40));Mark(true);Require(atMark<0,"no eaves at ground");
  Place(P(49,40,4.28f));Visit(true);Require(near<0,"no ground at eaves");
  Debug.Log("TEST levels gated + clues 14/14");
  Begin();Place(P(-72,-7));int first=0,warning=0,hit=0;
  for(int i=0;i<180;i++)Step(1f/60,new CombatInput());
  Require(Count(true)==0&&room.Player.Life==100,"cover");
  Debug.Log("TEST spawn safe behind wall 3s");
  for(int i=1;i<=720;i++){
   var goal=i<88?P(-67,-7.6f):P(-66,-5);
   Step(1f/60,new CombatInput{move=Gap(here,goal)>.13f?Blocks.Flat(goal-here).normalized:Vector3.zero,aim=Vector3.right});
   if(first==0&&Count(true)>0)first=i;
   foreach(var e in room.Enemies)if(warning==0&&e.WindingUp)warning=i;
   if(room.Player.Life<100){hit=i;break;}
  }
  Debug.Log("TEST first / windup / damage frames at 60: "+first+"/"+warning+"/"+hit);
  Debug.Log("TEST position "+here+" enemy "+room.Enemies[0].transform.position);Require(first>=46&&warning>first&&hit>warning,"contact");
  Place(districts[3]);Step(.016f,new CombatInput());Require(Count(true)==0,"leash");
  Begin();Place(P(-66,-5));
  int life=room.Enemies[0].Life;
  for(int i=0;i<240&&room.Enemies[0].Life==life;i++){
   Step(1f/60,new CombatInput{aim=room.Enemies[0].transform.position-here,attack=i>=50,attackDown=i==50});
  }
  Require(room.Enemies[0].Life<life,"player attack");
  Debug.Log("TEST A05 melee "+life+" -> "+room.Enemies[0].Life);
  Begin();Place(P(-72,-7));
  Step(.016f,new CombatInput{swap=true});Require(room.Player.Equipped==Weapon.Lyre,"swap");
  Step(.016f,new CombatInput{move=Vector3.right,dodge=true,aim=Vector3.right});
  Require(room.Player.Charges<2,"dodge");
  foreach(var e in room.Enemies){e.gameObject.SetActive(true);e.Damage(9999,Vector3.zero);}
  Step(.016f,new CombatInput());Require(room.Finished&&Count(false)==0,"clear");
  var a=here;for(int i=0;i<60;i++)Step(1f/60,new CombatInput{move=Vector3.right,aim=Vector3.right});
  Require(Gap(a,here)>1,"post-combat walk");
  Place(P(-2,-50));Anchor(room.Player.transform,start);Require(Gap(here,start)<.01f,"sea edge");
  Begin();room.Player.Hit(1000);Step(.016f,new CombatInput());Require(room.Player.Life==0,"death");Begin();
  Require(room.Player.Life==100&&bank==0&&Count(false)==posts.Length&&!unlocked,"restart");
  CheckTiers();TestDashes();CheckHavens();Debug.Log("PASS B21 A05 Streets");
 }
}
