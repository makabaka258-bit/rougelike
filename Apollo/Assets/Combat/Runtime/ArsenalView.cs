using UnityEngine;
using static Apollo.Combat.Blocks;
using static Apollo.Combat.Balance;
using static Apollo.Combat.Arm;

namespace Apollo.Combat
{
    public sealed partial class ApolloPlayer
    {
        void BuildArm(int index)
        {
            var root=forms[index]=Group(forms[0].parent,ArsenalForm.Names[index],Vector3.zero);
            var dark=Hex("503646");
            void Part(float x,float z,float w,float length,Color c,float yaw=0,float h=.14f)
                => Box(root,Room.stone,c,new Vector3(x,0,z),new Vector3(w,h,length),yaw);
            void Rim(float x,float z,float r,int count)
            {
                for(int j=0;j<count;j++)
                {
                    float a=j*360f/count;
                    var v=Turn(Vector3.forward,a)*r;
                    Part(x+v.x,z+v.z,r*6.4f/count,.135f,j%2==0?Gold:White,a+12);
                }
            }
            switch((Arm)index)
            {
                case Sword:
                    Part(0,1.22f,.38f,2.02f,White);Part(0,1.19f,.12f,2,Gold,0,.18f);
                    Part(0,.47f,1,.13f,dark);Part(0,2.29f,.28f,.28f,Gold,45);break;
                case Whip:
                case Staff:
                    for(int n=0;n<12;n++) Part(0,.4f+n*.2f,.18f,.24f,index==5?(n%2==0?Gold:White):(n%4==3?Ice:dark));
                    break;
                case Shield:
                    Part(.42f,1.02f,.18f,1.62f,White);Part(.42f,.5f,.59f,.09f,Gold);
                    Part(-.46f,.63f,.9f,.24f,Ice,0,.99f);Part(-.46f,.77f,.54f,.14f,Gold,0,.54f);break;
                case Axe:
                    Part(0,1,.15f,2.37f,dark);Part(0,2.14f,.3f,.39f,Gold);
                    for(int i=-1;i<=1;i+=2){Part(.42f*i,1.95f,.7f,.58f,Ice);Part(.76f*i,1.94f,.17f,.92f,White,12*i);}
                    break;
                case Rings: Rim(-.58f,.76f,.43f,10);Rim(.58f,.76f,.43f,10);break;
                case Wheel: Rim(0,1,.88f,18);Part(0,1,.14f,1.6f,Gold);Part(0,1,1.6f,.14f,Gold);break;
                case Spear: Part(0,1,.11f,3.55f,dark);Part(0,2.88f,.28f,.55f,Ice);Part(0,3.14f,.21f,.21f,White,45);break;
                case Fists:
                    for(int i=-1;i<=1;i+=2){Part(i*.52f,.68f,.52f,.62f,Gold,0,.38f);Part(i*.52f,1,.53f,.17f,dark,0,.42f);}
                    break;
                case Hammer:
                    Part(0,.8f,.16f,1.8f,dark);Part(0,1.7f,1.33f,.78f,Gold,0,.61f);
                    for(int i=-1;i<=1;i+=2) Part(.67f*i,1.7f,.22f,.86f,dark,0,.72f);
                    break;
                case Fans:
                    for(int i=-1;i<=1;i+=2) for(int j=-3;j<=3;j++){
                        var v=Turn(Vector3.forward,j*15+18*i)*.56f;
                        Part(i*.44f+v.x,.38f+v.z,.13f,1.05f,j%2==0?Purple:White,j*15+18*i);}
                    break;
                case Crossbow:
                    Part(0,.74f,.19f,1.62f,dark);Part(0,1.15f,.07f,1.22f,Gold,0,.2f);
                    for(int i=-1;i<=1;i+=2){Part(.4f*i,.92f,.87f,.15f,Purple,i*24);Part(.38f*i,.54f,.8f,.04f,White,-i*26);}
                    break;
            }
        }

        // Keep the original silhouette visible until the new mechanism locks.
        Transform folding;
        float lockAt;
        void StartLatch()
        {
            folding=forms[Form.Model^1];
            if(!folding) return;
            folding.gameObject.SetActive(true);
            lockAt=Form.Model switch {4 or 6 or 7 or 11=>.85f, 9 or 10 or 12 or 15=>.72f, _=>.6f};
        }
        void CloseLatch()
        {
            if(!folding) return;
            folding.gameObject.SetActive(false);
            folding=null;
        }
        void CancelUnlatchedForm()
        {
            if(!folding) return;
            bool revert=Phase==AttackPhase.Windup && 1-timer/motion.windup < lockAt;
            CloseLatch();
            if(revert)
            {
                Transformed=!Transformed;
                ShowForm();
            }
        }
        float guide,wheelAngle;
        void PoseArm(Transform root,ArsenalForm f,float pose,float yaw,float swing,float wind,float recover)
        {
            var kind=f.arm;
            bool active=Phase==AttackPhase.Active;
            bool guard=active && Special && kind==Shield;
            float force=active?Mathf.Sin(swing*Mathf.PI):0;
            if(active && (kind is Fists or Crossbow || guard)) yaw=0;
            bool slam=kind is Hammer or Axe or Sword && (Stage==4 || Special || Morphing);
            if(slam) yaw=0;
            if(kind==Staff && Special && active) yaw=1080*swing;
            if(folding)
            {
                if(wind>=lockAt) CloseLatch();
                else
                {
                    folding.localScale=Vector3.one*Mathf.Max(.1f,1-wind/lockAt);
                    folding.localRotation=Quaternion.Euler(0,wind*96,0);
                }
            }
            float unfold=Action==Strike.Morph && Phase==AttackPhase.Windup ? .12f+.88f*wind:1;
            root.localRotation=Quaternion.Euler(slam?pose*57:0,yaw,guard?0:pose*11);
            root.localScale=new Vector3(unfold,1,unfold);
            float thrust=kind is Spear or Crossbow || (kind==Shield && Stage==1) ? .38f*force:0;
            if(kind==Hammer && Stage==4)
                body.localPosition+=Vector3.up*(.64f*Mathf.Sin(wind*Mathf.PI));
            root.localPosition=new Vector3(0,.94f,guard?.23f:pose*.14f+thrust);
            if(kind==Fans)
            {
                for(int i=0;i<root.childCount;i++)
                {
                    int side=i<7?-1:1;
                    float angle=side*18+(i%7-3)*Mathf.Lerp(6,19,active?1:.42f);
                    var blade=root.GetChild(i);
                    blade.localRotation=Quaternion.Euler(0,angle,0);
                    blade.localPosition=new Vector3(side*.44f,0,.38f)+Turn(Vector3.forward,angle)*.56f;
                }
            }
            var spec=f.Get(Action,Stage);
            if(kind is Whip or Staff)
            {
                float length=Mathf.Lerp(1.36f,spec.reach,force);
                for(int j=0;j<12;j++)
                {
                    var piece=root.GetChild(j);
                    float u=(j+.5f)/12;
                    float lag=(kind==Staff?j/4*.5f:u)*pose*42;
                    piece.localRotation=Quaternion.Euler(0,-lag,0);
                    piece.localPosition=Turn(Vector3.forward,-lag)*(.28f+u*length);
                    piece.localScale=new Vector3(.16f,.13f,length/12+.03f);
                }
            }
            if(kind==Wheel)
            {
                wheelAngle=(wheelAngle+Time.deltaTime*(active?520+Spin*190:110))%360;
                for(int i=0;i<root.childCount;i++)
                {
                    float angle=wheelAngle+i*20;
                    var tooth=root.GetChild(i);
                    if(i<18) tooth.localPosition=Vector3.forward+Turn(Vector3.forward,angle)*.88f;
                    tooth.localRotation=Quaternion.Euler(0,i<18?angle+12:wheelAngle+(i-18)*90,0);
                }
            }
            if(kind==Fists)
                for(int i=0;i<4;i++){
                    var t=root.GetChild(i);
                    float extend=active && i/2==(Special?beat:Stage)%2 ? .55f*(Special?Mathf.Abs(Mathf.Sin(elapsed*25)):force):0;
                    t.localPosition=new Vector3(i<2?-.52f:.52f,0,(i%2==0?.68f:1)+extend);
                }
            if(Phase==AttackPhase.Charging && (guide-=Time.deltaTime)<=0)
            {
                guide=.09f;
                if(kind==Crossbow) Room.Ring(RainPoint(),GameData.Arms.rainRadius,Ice,.11f);
                if(kind==Spear) Room.Ring(transform.position+Aim*(spec.step+spec.reach-GameData.Arms.tip*.5f),GameData.Arms.tip*.5f,Gold,.11f);
            }
            if(active && !guard && kind!=Crossbow && Flying==0)
            {
                var v=Turn(Aim,yaw)*spec.reach;
                if(!Room.Blocked(transform.position,v))
                    Room.Flash(transform.position+v+Vector3.up*.76f,Vector3.one*.16f,Morphing?Purple:Special?Ice:Gold,.085f);
            }
        }
    }
}
