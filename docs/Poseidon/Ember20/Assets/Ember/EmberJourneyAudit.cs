using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    // -checkdemo. Enter commands through the same substepped input path as
    // Update. No teleport, forced damage or invulnerability in the real run.
    void WalkJourney(bool combat,int fps)
    {
        var steps=JourneyInputs(combat,fps);
        while(steps.MoveNext()){}
    }
    System.Collections.IEnumerator JourneyInputs(bool combat,int fps)
    {
        Begin();
        float dt=1f/fps;
        int ticks=0,attacks=0;
        var phases=new[]{0,1,3,4};
        Vector3 direction=Vector3.forward;
        foreach(int phase in phases)
        {
            Require(Chapter==phase,"expected stage "+phase+" got "+Chapter);
            var trail=journey[phase];
            for(int j=0;j<trail.Length;j++)
            {
                var goal=trail[j];
                int wait=0;
                while(true)
                {
                    var delta=Blocks.Flat(goal-here);
                    float range=delta.magnitude;
                    CombatEnemy close=null;float best=2.68f;
                    if(combat)
                    {
                        foreach(var e in room.Enemies)
                        {
                            float d=Gap(e.transform.position,here);
                            if(!e.Targetable||d>=best||Mathf.Abs(e.transform.position.y-here.y)>1.55f)continue;
                            if(room.Blocked(here,e.transform.position-here))continue;
                            close=e;best=d;
                        }
                    }
                    bool last=j==trail.Length-1;
                    bool stand=range<.145f||last&&range<.98f;
                    bool fight=close!=null;
                    bool bell=phase==4&&last;
                    if(stand&&!fight&&(!bell||!combat||RingReady))break;
                    if(fight)direction=Blocks.Flat(close.transform.position-here).normalized;
                    else if(range>.01f)direction=delta.normalized;
                    bool attack=fight&&wait%Mathf.Max(1,fps/6)==0;
                    if(attack)attacks++;
                    var command=new CombatInput{move=stand||fight?Vector3.zero:delta.normalized,
                        aim=direction,attack=fight,attackDown=attack};
                    SimulateInput(dt,command,combat);
                    wait++;ticks++;
                    if(filming)yield return null;
                    if(room.Player.Life<=0||wait>fps*17)
                        throw new System.Exception($"Journey stop phase {phase} node {j} at {here} goal {goal} hp {room.Player.Life} live {Count(true)} fighting {fight} range {best} bell {RingReady}");
                }
                Require(Mathf.Abs(here.y-goal.y)<.35f,"Journey wrong floor "+phase+" / "+j+" "+here+" "+goal);
            }
            int mark=Goal;
            SimulateInput(dt,new CombatInput{interact=true,aim=direction},combat);
            if(filming)yield return null;
            Require(Found(mark),"Journey missing mark "+mark+" "+here);
            Debug.Log($"JOURNEY phase {phase} at {here} hp {room.Player.Life} t={passage:F2} defeats {posts.Length-Count(false)}");
        }
        Require(unlocked&&Found(Seed)&&Found(Flour)&&Found(Ledger),"missing keys");
        if(combat)
        {
            Require(delivered&&ending&&RingReady&&guide==0&&attacks>0,"missing ending");
            float end=passage;
            ending=false;
            var old=here;
            for(int i=0;i<fps/5;i++)SimulateInput(dt,new CombatInput{move=Vector3.left,aim=Vector3.left});
            Require(Gap(old,here)>.2f&&passage==end&&!ending,"exploration after bell");
        }
        else Require(!ending&&!delivered&&!RingReady,"bell guard bypass");
        Debug.Log($"SUMMARY Journey combat={combat} fps={fps} input={ticks} attacks={attacks} life={room.Player.Life} kills={posts.Length-Count(false)} time={passage:F2}");
    }
    void ProveJourney()
    {
        WalkJourney(false,60);
        Begin();Place(traces[Ledger]);Mark(true);
        Require(Chapter==2&&!unlocked,"reverse clue");
        Traverse(journey[2],"reverse");Mark(true);
        Require(unlocked&&Chapter==3,"two halves");
        Place(traces[Bell]);Mark(true);Require(!ending,"bell without seed");
        WalkJourney(true,60);
        WalkJourney(true,30);
        Begin();
        Require(guide==StoryGuide&&Chapter==0&&!delivered&&!ending&&passage==0&&bank==0&&!unlocked,"bad new voyage");
        Debug.Log("PASS B20 demo");
    }
}
