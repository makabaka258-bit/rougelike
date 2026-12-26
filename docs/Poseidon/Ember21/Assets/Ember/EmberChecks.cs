using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    // Compare the same 176 rays before/after expanding, using the same horizontal
    // body radius. This is a geometry probe, separate from actual controller dashes.
    int ClearLanes(float scale)
    {
        Physics.SyncTransforms();
        int clear=0;
        for(int postId=0;postId<22;postId++)
        {
            var post=posts[postId];
            Vector3 p=new Vector3(post.x/scale,post.y,post.z/scale);
            for(int i=0;i<8;i++)
            {
                Vector3 dir=Quaternion.Euler(0,i*45,0)*Vector3.forward;
                if(!Physics.SphereCast(p+Vector3.up*.83f,.39f,dir,out _,3.25f,CombatRoom.Walls)
                    && Floor(p+3.25f*dir,out _))clear++;
            }
        }
        return clear;
    }
    void TestDashes()
    {
        Begin();
        int total=0;
        for(int j=0;j<posts.Length;j++)
        {
            int count=0;
            for(int i=0;i<8;i++)
            {
                Place(posts[j]);
                var dir=Quaternion.Euler(0,i*45,0)*Vector3.forward;
                for(int n=0;n<9;n++)Step(1f/60,new CombatInput{dodge=n==0,aim=dir,move=dir},false);
                float moved=Vector3.Dot(here-posts[j],dir);
                if(moved>3.14f)count++;
                Require(Floor(here,out _),"lost footing "+j+" axis "+i);
                for(int n=0;n<22;n++)Step(1f/60,new CombatInput(),false);
            }
            Debug.Log($"B19 dodge lanes post {j}: {count}/8");
            total+=count;
        }
        Debug.Log($"B21 completed dashes {total}/{posts.Length*8}");
        Require(total==posts.Length*8,"insufficient dodge space");
        Begin();
    }
}
