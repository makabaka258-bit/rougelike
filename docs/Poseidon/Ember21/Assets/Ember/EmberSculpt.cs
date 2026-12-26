using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// The silhouettes distinguish the sun-bearer, the pole guard and the oracle
// even in an unlit room. Palette is packed into the shared mesh vertices.
internal sealed partial class EmberCast
{
    static Vector3 V(float x,float y,float z)=>new(x,y,z);
    static void Sunburst(EmberChisel m,Vector3 hub,float r,int edge,int face,int center)
    {
        var axis=forward*(r*.22f);
        m.Rod(hub-axis,hub,r,r,edge,12);
        m.Rod(hub,hub+axis,r*.82f,r*.7f,face,12);
        m.Ball(hub+axis,one*(r*.41f),center);
        for(int i=0;i<8;i++)
        {
            var d=Quaternion.Euler(0,0,i*45)*up;
            m.Leaf(hub+d*r*.69f,hub+d*r*(i%2==0?1.52f:1.28f),Cross(d,forward)*(.16f*r),axis,edge,face);
        }
    }
    static void Torso(EmberChisel m,bool hero,bool archer)
    {
        int trim=hero?Gold:Bronze;
        m.Lathe(zero,I,10,hero?Ink:Night,new(.19f,.01f,.139f),new(.188f,.19f,.125f),
            new(.28f,.43f,.175f),new(.298f,.564f,.166f),new(.172f,.665f,.12f));
        m.Rod(up*.604f,up*.813f,.115f,.091f,hero?Skin:Ink);
        m.Lathe(zero,I,10,hero?Bronze:Dusk,new(.174f,.193f,.145f),new(.242f,.32f,.172f),
            new(.29f,.49f,.192f),new(.286f,.555f,.177f),new(.173f,.655f,.128f));
        m.Lathe(zero,I,10,trim,new(.225f,.259f,.16f),new(.242f,.309f,.177f));
        // Overlapping linen pleats under the cuirass, dark gaps between strips.
        m.Lathe(zero,I,12,hero?Cream:archer?Dusk:Plum,new(.308f,-.23f,.249f),new(.2f,.082f,.17f));
        for(int i=0;i<12;i++)
        {
            var rot=Quaternion.Euler(0,i*30,0);
            var a=rot*V(0,.018f,.19f);var b=rot*V(0,-.195f-.03f*Cos(i*PI),.264f);
            var side=rot*right;
            m.Quad(a-side*.049f,b-side*.064f,b+side*.064f,a+side*.049f,hero?Ink:Night);
            m.Rod(b-side*.061f,b+side*.061f,.014f,.014f,trim,5);
            m.Ball(Lerp(a,b,.67f),one*.021f,trim,5);
        }
        m.Lathe(zero,I,10,hero?Red:Ink,new(.24f,-.008f,.194f),new(.202f,.107f,.169f));
        m.Lathe(zero,I,10,trim,new(.219f,.07f,.188f),new(.211f,.107f,.179f));
        Sunburst(m,V(0,.03f,.196f),.071f,trim,hero?Sun:Gold,hero?Red:Sea);
        for(int side=-1;side<=1;side+=2)
        {
            m.Ball(V(side*.122f,.48f,.109f),V(.16f,.121f,.101f),hero?Gold:archer?0x216464:0x60374A);
            m.Rod(V(side*.22f,.59f,.116f),V(side*.052f,.398f,.2f),.038f,.026f,hero?Sun:Bronze);
        }
        m.Lathe(up*.642f,I,10,hero?Red:archer?Sea:Wine,new(.22f,-.045f,.173f),new(.203f,.015f,.159f),new(.127f,.071f,.123f));
        Sunburst(m,V(0,.461f,.217f),.093f,trim,hero?Sun:Steel,hero?Orange:archer?Glass:Rose);
    }
    static void Head(EmberChisel m,bool hero,bool archer)
    {
        if(!hero)
        {
            int cloth=archer?Sea:Wine;
            m.Lathe(zero,I,10,cloth,new(.219f,-.18f,.205f),new(.195f,.087f,.177f),
                new(.16f,.165f,.166f),new(.047f,.232f,.057f));
            m.Ball(forward*.127f,V(.16f,.19f,.098f),Ink);
            for(int s=-1;s<=1;s+=2)
            {
                m.Leaf(V(s*.148f,.082f,.157f),V(s*.076f,-.178f,.211f),V(s*.076f,0,0),forward*.07f,Bronze,Gold);
                m.Rod(V(s*.028f,.012f,.231f),V(s*.119f,.045f,.201f),.021f,.014f,archer?Glass:Rose);
                m.Leaf(V(s*.12f,.096f,.03f),V(s*(archer?.38f:.235f),.293f,-.19f),right*.077f,up*.06f,cloth,archer?Glass:Rose);
            }
            m.Rod(V(0,.117f,.188f),V(0,-.126f,.246f),.042f,.019f,Gold);
            if(!archer)m.Ball(V(0,.202f,-.062f),V(.061f,.128f,.257f),Rose);
            return;
        }
        // Cheek planes, nose ridge, shadow under the brows, swept temple curls.
        m.Lathe(zero,I,10,LightSkin,new(.061f,-.168f,.104f),new(.132f,-.113f,.146f),
            new(.166f,.004f,.168f),new(.155f,.121f,.161f),new(.071f,.197f,.081f));
        m.Rod(V(0,.043f,.153f),V(0,-.047f,.193f),.018f,.031f,Skin,5);
        m.Rod(V(-.038f,-.086f,.146f),V(.042f,-.082f,.147f),.009f,.008f,0x91412C);
        m.Ball(V(0,.111f,-.047f),V(.209f,.18f,.211f),Bronze,10);
        for(int s=-1;s<=1;s+=2)
        {
            m.Ball(V(.161f*s,-.009f,-.002f),V(.036f,.059f,.044f),Skin);
            var look=Quaternion.Euler(0,s*19,s*10);
            m.Ball(V(s*.068f,.007f,.147f),V(.046f,.021f,.012f),White,6,look);
            m.Ball(V(s*.064f,.009f,.157f),V(.015f,.02f,.011f),Ink,6,look);
            m.Rod(V(s*.027f,.036f,.167f),V(s*.116f,.069f,.126f),.015f,.011f,Sable);
            for(int i=0;i<6;i++)
            {
                float ang=(i+.32f)*.49f;
                var center=V(s*Sin(ang)*.165f,.118f+.048f*Cos(ang),Cos(ang)*.166f-.023f);
                m.Ball(center,V(.091f,.103f,.104f),i%3==0?0xF7B33B:Gold,7,Quaternion.Euler(0,s*ang*Rad2Deg,23*s));
                m.Leaf(center+forward*.052f,center+V(.085f*s,.143f,-.099f),right*.087f,up*.092f,Gold,Sun);
                if(i>1)m.Ball(center+V(.01f*s,-.127f,-.018f),V(.062f,.105f,.079f),i%2==0?Bronze:Gold,7);
            }
            // Bay leaves in oxidised bronze with a sunlit central rib.
            for(int i=0;i<5;i++)
            {
                var stem=V(s*(.174f+.053f*Sin(.6f*i)),.109f-.018f*i,.155f-.075f*i);
                m.Leaf(stem,stem+V(s*.058f,.147f,-.089f),V(.016f*s,0,.052f),right*(s*.022f),0x135461,Glass);
                if(i>0)m.Rod(stem,stem+V(0,.012f,.082f),.017f,.014f,Sun,5);
            }
        }
        m.Ball(V(0,.183f,-.018f),V(.151f,.124f,.167f),0xFFD266,9);
    }
    static void Cape(EmberChisel m,bool hero,bool archer)
    {
        int cloth=hero?Red:archer?0x115858:Plum;
        int fold=hero?0x8C1F2B:archer?0x113D4A:0x37192E;
        int piping=hero?Gold:archer?Glass:Wine;
        float length=hero?1.06f:.79f;
        Vector3 Hem(int i,float t)
        {
            float w=(i-4)/4f;
            return V(w*(.208f+.198f*t),-length*t*(1-.15f*w*w)+.042f*Cos(i*PI)*t,
                -.02f-t*(.39f-.11f*w*w)+.054f*Cos(i*PI)*t);
        }
        for(int i=0;i<8;i++)
        {
            void Strip(float low,float high,int tint)=>m.Quad(Hem(i,low),Hem(i+1,low),Hem(i+1,high),Hem(i,high),tint);
            Strip(0,.83f,i%2==0?cloth:fold);
            Strip(.83f,.868f,piping);
            Strip(.868f,.957f,cloth);
            Strip(.957f,1,piping);
        }
        if(hero)
        {
            var icon=V(0,-.376f,-.245f);
            m.Ball(icon,V(.073f,.083f,.027f),Sun);
            for(int i=0;i<8;i++)
            {
                var d=Quaternion.AngleAxis(i*45,forward)*right;
                d.z=d.y*.38f;
                m.Leaf(icon+d*.067f,icon+d*(i==6?.268f:.147f),Cross(d,forward)*.024f,back*.02f,Gold,Sun);
            }
        }
    }
    static void UpperArm(EmberChisel m,bool hero,bool archer)
    {
        m.Lathe(zero,I,8,hero?Skin:Dusk,new(.107f,0,.102f),new(.109f,.55f,.104f),new(.074f,1,.071f));
        m.Ball(up*.067f,V(.16f,.427f,.158f),hero?Gold:archer?Sea:Wine);
        m.Rod(up*.29f,up*.386f,.157f,.144f,hero?Sun:Bronze);
        m.Rod(up*.65f,up*.73f,.107f,.102f,Ink);
    }
    static void Forearm(EmberChisel m,bool hero)
    {
        m.Ball(zero,V(.083f,.234f,.084f),hero?Skin:Dusk);
        m.Rod(up*.088f,up*.841f,.103f,.065f,Ink);
        for(int i=0;i<3;i++)m.Rod(up*(.12f+i*.28f),up*(.219f+i*.28f),.114f-i*.014f,.108f-i*.014f,hero?Gold:Bronze);
        m.Ball(up,V(.084f,.285f,.086f),hero?LightSkin:Night);
    }
    static void Thigh(EmberChisel m,bool hero)
    {
        m.Rod(zero,up,.134f,.089f,hero?Skin:Night);
        m.Rod(zero,up*.55f,.142f,.115f,hero?Cream:Dusk);
        m.Ball(up,V(.099f,.23f,.1f),hero?Bronze:Ink);
    }
    static void Shin(EmberChisel m,bool hero)
    {
        m.Lathe(zero,I,8,hero?Sable:Ink,new(.099f,.06f,.104f),new(.115f,.31f,.104f),new(.069f,1,.077f));
        m.Rod(up*.092f,up*.243f,.114f,.125f,hero?Gold:Bronze);
        m.Rod(up*.82f,up*.93f,.089f,.081f,hero?Gold:Bronze);
    }

    // Hand positions are shared between the modelled grips and the pose solver.
    static readonly Vector3 hookA=V(.38f,-.17f,-.52f),hookB=V(-.27f,.4f,1.38f);
    static Vector3 Haft(float t)=>Lerp(hookA,hookB,t);
    static void Scythe(EmberChisel m)
    {
        m.Rod(hookA,hookB,.038f,.056f,Ink);
        for(int i=0;i<8;i++)
            m.Rod(Haft(.013f+.133f*i),Haft(.052f+.133f*i),.062f,.062f,i%3==0?Sun:Bronze);
        m.Ball(hookA,one*.09f,Gold);
        m.Ball(hookB,one*.136f,Orange);
        Vector3 Curve(float t)=>hookB+V(-1.176f*t+.09f,.212f*Sin(t*PI),.35f*Sin(t*3.5f)-.417f*t);
        Vector3 Rim(float t)=>Curve(t)+V(0,.176f, .244f)*(1-t*t);
        for(int i=0;i<12;i++)
        {
            float a=i/12f,b=(i+1)/12f;
            var u=Curve(a);var v=Curve(b);var p=Rim(a);var q=Rim(b);
            var ridge=V(.06f,.89f,-.47f)*.086f;
            var l=Lerp(u,p,.43f)+ridge*(1-a);var r=Lerp(v,q,.43f)+ridge*(1-b);
            var u2=Lerp(u,p,.43f)-ridge*(1-a);var v2=Lerp(v,q,.43f)-ridge*(1-b);
            m.Quad(u,v,r,l,White);m.Quad(l,r,q,p,i%3==0?Sun:Gold);
            m.Quad(p,q,v2,u2,i%3==0?Gold:Sun);m.Quad(u2,v2,v,u,White);
            m.Rod(u,v,.016f*(1-a),.016f*(1-b),Sun,5);
            m.Rod(p,q,.021f*(1.08f-a),.021f*(1.08f-b),Gold,5);
        }
        m.Leaf(hookB,hookB+V(.366f,.26f,.1f),forward*.195f,up*.112f,Gold,Sun);
    }
    static readonly Vector3 bowGrip=V(-.175f,.268f,.631f);
    static void StringMesh(EmberChisel m)=>m.Rod(zero,up,.01f,.009f,Cream,5);
    static void ArrowMesh(EmberChisel m)
    {
        m.Rod(zero,forward*.96f,.016f,.013f,Bronze,6);
        m.Rod(forward*.91f,forward*1.135f,.063f,.001f,White,5);
        for(int s=-1;s<=1;s+=2)m.Leaf(forward*.024f,forward*.232f,up*.059f,right*(.021f*s),Orange,Sun);
    }
    static Vector3 BowEnd(int s,bool oracle)=>bowGrip+(oracle?V(.32f*s,.841f*s,-.169f):V(.522f*s,.907f*s,.158f*Sin(4.16f)-.159f));
    static void Bow(EmberChisel m)
    {
        for(int s=-1;s<=1;s+=2)
        {
            var a=bowGrip;
            for(int i=1;i<=8;i++)
            {
                float t=i/8f;
                var b=bowGrip+V(s*t*.522f,s*t*.907f,.158f*Sin(t*4.16f)-.159f*t);
                m.Rod(a,b,.065f-.035f*t,.063f-.034f*t,i<=2?Ink:i==6?Sun:Gold);
                if(i==4||i==7)m.Leaf(a,b+V(s*.139f,s*.131f,.194f),V(.031f,0,.074f),right*.026f,Gold,Sun);
                a=b;
            }

        }
    }
    static Vector3 Grip(int side)=>V(side*.422f,.053f,.422f);
    static void Blade(EmberChisel m,int s)
    {
        var a=Grip(s);var b=a+V(s*.207f,.12f,1.039f);
        var axis=(b-a).normalized;
        m.Rod(a-axis*.172f,a+axis*.159f,.04f,.046f,Ink);
        m.Rod(a+axis*.124f-right*.141f,a+axis*.124f+right*.141f,.034f,.034f,Gold);
        for(int i=-1;i<=1;i+=2)m.Leaf(a+axis*.139f,b,right*.132f,up*(.056f*i),i==1?Glass:Sea,White);
    }
    static void Lyre(EmberChisel m)
    {
        var foot=V(-.053f,-.066f,.535f);
        m.Ball(foot,V(.328f,.144f,.133f),Bronze);
        Sunburst(m,foot+forward*.123f,.123f,Gold,Sun,Glass);
        for(int i=-1;i<=1;i+=2)
        {
            var a=foot+right*(i*.195f);var b=a+V(i*.164f,.324f,0);var c=a+V(i*.074f,.724f,0);
            m.Rod(a,b,.071f,.063f,Gold);m.Rod(b,c,.065f,.04f,Sun);
            m.Ball(c,one*.073f,Glass);
        }
        m.Rod(foot+V(-.319f,.648f,0),foot+V(.319f,.648f,0),.03f,.03f,Ink);
        for(int i=-3;i<=3;i++)
            m.Rod(foot+V(i*.049f,.065f,0),foot+V(i*.072f,.648f,0),.008f,.008f,White,5);
    }
    static void GuardArms(EmberChisel m,bool archer)
    {
        if(archer)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var a=bowGrip+V(.163f*s,.485f*s,.054f);
                var b=bowGrip+V(.32f*s,.841f*s,-.169f);
                m.Rod(bowGrip,a,.052f,.077f,Bronze);
                m.Rod(a,b,.079f,.023f,Sea);
                m.Leaf(a,b+forward*.17f,forward*.108f,right*.032f,Glass,Steel);

            }
            return;
        }
        m.Rod(hookA,hookB,.042f,.065f,Sable);
        m.Rod(Haft(.902f),hookB,.078f,.097f,Bronze);
        var tip=hookB+(hookB-hookA)*.234f;
        m.Leaf(Haft(.95f),tip,right*.147f,up*.103f,Wine,Rose);
        m.Leaf(Haft(.95f),tip,right*.147f,down*.103f,Steel,Bronze);
    }
}
