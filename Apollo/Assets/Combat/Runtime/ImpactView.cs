using UnityEngine;
using static Apollo.Combat.Blocks;
using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    public sealed partial class CombatRoom
    {
        float focusTime;
        Vector3 focusPoint;
        public bool Highlighting=>focusTime>0;

        internal void FrameKill(Vector3 point,bool boss)
        {
            if(Tuning.shake<=0 || (!boss && enemies.Exists(e=>e.Targetable && !e.Tentacle &&
                e.Kind!=EnemyKind.Coral && e.Kind!=EnemyKind.Bubble))) return;
            focusPoint=point;
            focusTime=GameData.Arms.focus;
        }

        internal void ApplyKillFrame(Camera cam,float dt)
        {
            if(focusTime<=0) return;
            if(!Paused) focusTime=Mathf.Max(0,focusTime-dt);
            float intensity=Mathf.Sin(Mathf.PI*focusTime/GameData.Arms.focus)*GameData.Arms.zoom*Mathf.Clamp01(Tuning.shake);
            cam.orthographicSize*=1-intensity;
            var delta=Vector3.ClampMagnitude(Flat(focusPoint-Player.transform.position),6)*intensity;
            cam.transform.position+=delta;
            AppliedKick+=delta;
        }

        internal void Shatter(Vector3 point,Vector3 axis,bool kill)
        {
            var root=Group(actors,"Impact",point+Vector3.up*.84f);
            var pieces=root.gameObject.AddComponent<ImpactShards>();
            pieces.Make(stone,axis,kill,this);
        }
    }

    internal sealed class ImpactShards : MonoBehaviour
    {
        float age;
        CombatRoom room;
        readonly Vector3[] velocity=new Vector3[9];
        internal void Make(Material stone,Vector3 axis,bool kill,CombatRoom owner)
        {
            room=owner;
            for(int j=0;j<velocity.Length;j++)
            {
                var v=Turn(Vector3.forward,j*137);
                velocity[j]=(v+axis*(kill?1.25f:.45f))*(2+j%3)+Vector3.up*(1+j%4);
                Box(transform,stone,j%3==0?White:kill?Gold:Ice,Vector3.zero,Vector3.one*.16f,j*137);
            }
        }
        void Update()
        {
            if(room.Paused) return;
            age+=Time.deltaTime;
            if(age>=.34f){Destroy(gameObject);return;}
            for(int j=0;j<velocity.Length;j++)
            {
                var t=transform.GetChild(j);
                t.localPosition=age*velocity[j]-Vector3.up*(age*age*10);
                t.localRotation=Quaternion.Euler(age*370,age*520+j*137,0);
                t.localScale=new Vector3(.12f,.24f,.11f)*(1-age/.34f);
            }
        }
    }
}
