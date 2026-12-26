using UnityEngine;
using Apollo.KiteCombat;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

internal sealed partial class EmberCast
{
    static void Segment(Transform bone,Vector3 a,Vector3 b)
    {
        var axis=b-a;
        float length=axis.magnitude;
        bone.localPosition=a;
        bone.localRotation=length>.00001f?Quaternion.FromToRotation(up,axis/length):I;
        bone.localScale=V(1,length,1);
    }
    static void Bend(Transform[] pair,int i,Vector3 a,Vector3 b,Vector3 pole,float length)
    {
        var half=(b-a)*.5f;
        var joint=a+half+ProjectOnPlane(pole,half).normalized*Sqrt(Max(.0001f,length*length-half.sqrMagnitude));
        Segment(pair[i*2],a,joint);
        Segment(pair[i*2+1],joint,b);
    }
    public void Tick(float delta)
    {
        foreach(var rig in figures)
        {
            if(!rig.owner.gameObject.activeInHierarchy){rig.active=false;continue;}
            float dt=rig.active?delta:0;
            rig.active=true;
            var hero=rig.hero;
            bool dash=hero&&hero.Dashing;
            int life=hero?hero.Life:rig.foe.Life;
            bool oracle=!hero&&rig.foe.Kind==EnemyKind.Oracle;
            float warn=hero?0:rig.foe.Warning;
            int model=hero?hero.Form.Model:oracle?1:0;
            var speed=rig.owner.position-rig.last;
            rig.last=rig.owner.position;
            speed.y=0;
            if(dt<=0||speed.sqrMagnitude>3)speed=zero;
            else speed/=dt;
            float easing=1-Exp(-dt*19);
            rig.travel=Lerp(rig.travel,speed,easing);
            rig.pace=Clamp01(rig.travel.magnitude/5.8f);
            if(life<rig.life)rig.hit=1;
            rig.life=life;
            rig.hit=MoveTowards(rig.hit,0,dt*5.2f);
            rig.fall=MoveTowards(rig.fall,life>0?0:1,dt*2.9f);
            if(life>0)rig.clock+=dt;
            var gait=rig.owner.InverseTransformDirection(rig.travel).normalized;
            rig.stride+=dt*Min(6.8f,rig.travel.magnitude)*2.82f;
            float jog=rig.pace;
            float wave=Sin(rig.stride),lift=Cos(rig.stride);
            float breath=Sin(rig.clock*2.8f);
            float dip=dash?.197f:0;
            rig.root.localRotation=Quaternion.Euler(0,0,rig.fall*79);
            rig.root.localPosition=(hero?zero:rig.shell.localPosition)+up*(rig.fall*.057f);
            var centre=up*(.87f+.014f*breath+jog*(.05f*Abs(wave)-.052f)-dip-.053f*rig.hit);
            var lean=Quaternion.Euler(jog*9*gait.z-rig.hit*13-5*warn,wave*jog*7,-gait.x*jog*11+rig.hit*6);
            rig.spine.localPosition=centre;
            rig.spine.localRotation=lean*(hero?hero.body.localRotation:rig.shell.localRotation);
            rig.neck.localRotation=Quaternion.Slerp(I,Quaternion.Inverse(rig.spine.localRotation),.55f)*Quaternion.Euler(-4+breath*2,0,0);
            rig.drift=Lerp(rig.drift,rig.travel,1-Exp(-dt*7));
            var cloth=rig.owner.InverseTransformDirection(rig.drift);
            rig.robe.localRotation=Quaternion.Euler(6+Clamp(cloth.z*4,-9,34)+Sin(5*rig.clock)*3,0,Clamp(-cloth.x*4,-33,33)+wave*jog*5);

            var prop=rig.weapon;
            if(hero)
            {
                for(int j=0;j<rig.gear.Length;j++)
                {
                    bool on=j==model||j==4&&model==2;
                    if(rig.gear[j].gameObject.activeSelf!=on)rig.gear[j].gameObject.SetActive(on);
                }
                var src=hero.forms[model];
                float reach=Clamp01(src.localScale.x-1);
                prop.localPosition=centre+V(0,.204f+.024f*breath,src.localPosition.z*.36f);
                prop.localRotation=src.localRotation*Quaternion.Euler(dash?23:0,0,-5+jog*6*wave);
                prop.localScale=one*(1+reach*.225f);
            }
            else
            {
                prop.localPosition=centre+V(0,.189f,-.242f*warn);
                prop.localRotation=Quaternion.Euler(-8-warn*23,5+warn*25,jog*7*wave);
            }
            // Keep the hand, arrow nock and both string ends on the same
            // moving pivot during windup, full draw and release.
            bool loose=hero&&hero.Phase==AttackPhase.Active;
            var nock=bowGrip+V(.058f,.044f,-.303f);
            if(model==1)
            {
                float wind=hero?(hero.Phase==AttackPhase.Windup?1:hero.Phase==AttackPhase.Charging?.38f+.62f*hero.Charge:0):warn;
                rig.draw=MoveTowards(rig.draw,wind,dt*(loose?28:10));
                nock+=back*(.312f*rig.draw);
                Segment(rig.highString,BowEnd(1,oracle),nock);
                Segment(rig.lowString,BowEnd(-1,oracle),nock);
                rig.arrow.localPosition=nock;
                bool armed=hero?!loose&&hero.Phase!=AttackPhase.Recovery:warn>0;
                if(rig.arrow.gameObject.activeSelf!=armed)rig.arrow.gameObject.SetActive(armed);
            }
            else rig.draw=0;
            float shine=rig.hit*.83f+warn*.44f;
            if(shine>0||rig.pulse>0)
            {
                rig.light.SetFloat("_Contact",shine);
                rig.chest.SetPropertyBlock(shine>0?rig.light:null);
            }
            rig.pulse=shine;
            if(hero)
            {
                var intensity=model==0&&loose?.37f:0;
                rig.light.SetFloat("_Contact",intensity);
                rig.edge.SetPropertyBlock(intensity>0?rig.light:null);
            }
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                var hand=model switch
                {
                    1=>s<0?bowGrip:nock+right*.055f,
                    2=>Grip(s),
                    3=>s<0?V(-.36f,.242f,.54f):V(.085f+.054f*wave+(loose?.09f*Sin(rig.clock*31):0),.193f+(loose?.06f:0),.49f),
                    _=>Haft(s<0?.58f:.297f)
                };
                var end=prop.localPosition+prop.localRotation*(hand*prop.localScale.x);
                var shoulder=centre+rig.spine.localRotation*V(s*.283f,.539f,0);
                Bend(rig.arms,i,shoulder,end,V(s*.61f,-.92f,-.47f),.349f);
                var hip=centre+V(s*.133f,-.063f,0);
                var foot=V(s*.178f,.109f,s*.128f*(1-jog));
                foot+=gait*wave*jog*s*.313f+up*(Max(0,lift*s)*.244f*jog);
                if(dash)foot=V(s*.167f,.133f+Max(s,0)*.13f,s*.389f);
                Bend(rig.legs,i,hip,foot,V(.19f*s,0,1),.366f);
                rig.boots[i].localPosition=foot;
                rig.boots[i].localRotation=Quaternion.Euler(jog*Max(0,lift*s)*19,12*s,0);
            }
        }
    }
}
