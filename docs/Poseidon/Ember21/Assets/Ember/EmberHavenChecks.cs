using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    void CheckHavens()
    {
        int original=steps;
        for(int i=0;i<havens.Length;i++)
        {
            Begin();
            Traverse(havens[i],"harbour "+i);
            Step(1f/60,new CombatInput{interact=true},false);
            Require(nearLamp==i&&boats==0&&bank==0,"unsecured beacon "+i);
            var reverse=(Vector3[])havens[i].Clone();System.Array.Reverse(reverse);
            Traverse(reverse,"harbour return "+i);
        }
        Debug.Log("SUMMARY side routes "+(steps-original)+" walking inputs");
        original=steps;
        Begin();
        for(int i=0;i<havens.Length;i++)
        {
            var line=RouteTo(start,i);
            Require(line!=null,"no path from start to signal "+i);
            Traverse(line,"signal access "+i);
            Require(Gap(here,Mooring(i))<.15f,"signal out of reach");
        }
        Debug.Log("SUMMARY start to five lamps "+(steps-original)+" walking inputs");
        original=steps;
        for(int i=0;i<havens.Length;i++)
        for(int j=0;j<havens.Length;j++)
        {
            if(i==j)continue;
            var line=RouteTo(Mooring(j),i);
            Require(line!=null,"no lamp path "+j+" to "+i);
            Traverse(line,"lamp "+j+" to "+i);
        }
        Debug.Log("SUMMARY between lamps "+(steps-original)+" walking inputs");
        Latch(true);
        original=steps;
        foreach(int j in new[]{Flour,Ledger,Seed,Bell})for(int i=0;i<havens.Length;i++)
        {
            var line=RouteTo(traces[j],i);
            Require(line!=null,"no route from objective "+j+" to "+i);
            Traverse(line,"from objective "+j+" to "+i);
        }
        Debug.Log("SUMMARY objective to lamps "+(steps-original)+" walking inputs");
        original=steps;
        foreach(int j in new[]{Flour,Ledger,Seed,Bell})
        {
            Latch(j==Seed||j==Bell);
            for(int i=0;i<havens.Length;i++)
            {
                var line=BackToStory(Mooring(i),j);
                Require(line!=null,"no path back from "+i+" to "+j);
                Traverse(line,"from lamp "+i+" to "+j);
                Require(Gap(here,traces[j])<.15f,"wrong objective");
            }
        }
        Debug.Log("SUMMARY lamps to objective "+(steps-original)+" walking inputs");
        Begin();
        for(int i=0;i<havens.Length;i++)
        {
            Place(Mooring(i)+Vector3.up*4);Signal(true);
            Require(boats==i,"harbour floor");
            Place(Mooring(i));PickGuide(LampGuide);
            Require(selectedLamp==i&&guide==LampGuide,"select lamp");
            var enemy=room.Enemies[lampKeepers[i]];
            for(int j=0;j<150&& !enemy.Targetable;j++)Step(1f/60,new CombatInput());
            Require(enemy.Targetable,"no watch at "+i+" "+here);
            for(int j=0;j<720&&enemy.Life>0;j++)
            {
                var aim=Blocks.Flat(enemy.transform.position-here);
                var dir=aim.normalized;
                Step(1f/60,new CombatInput{aim=dir,move=aim.magnitude>2.25f?dir:Vector3.zero,attack=true,attackDown=j%10==0});
                Require(Count(true)<=3,"crowded post");
                Require(room.Player.Life>0,"failed encounter "+i);
            }
            Require(enemy.Life==0,"guard not reached "+i);
            Place(Mooring(i));Step(1f/60,new CombatInput{interact=true},false);Signal(true);
            Require(boats==i+1&&bank==i+1&&Burning(i),"reward duplicated "+i);
        }
        Require(guide==StoryGuide,"all lamps to main route");
        Debug.Log("SUMMARY lamps 5/5, HP "+room.Player.Life+" bank "+bank);
        Begin();Require(boats==0&&bank==0&&lights==0,"reset beacons");
    }
}
