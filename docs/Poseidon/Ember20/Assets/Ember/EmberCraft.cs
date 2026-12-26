using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Small, non-colliding workbench scenes. All coordinates below use the
// unstretched architectural survey, with the same floor heights as KiteTrial.
public sealed partial class KiteWalk
{
    readonly List<Mesh> craftMeshes=new();
    readonly Dictionary<int,Renderer> tokens=new();
    Material ceramic;
    const int Linen=0xF3DDB0, Reeds=0xB57938, Honey=0xFFBE54, Cord=0x513225, Chestnut=0x783321,
        Lacquer=0xBD3D21, Teal=0x187776, BlueBlack=0x15353C, LeafGreen=0x75A44A, LiveCoals=0xFF7920;
    static Vector3 A(float x,float y,float z)=>new(x,y,z);

    void DressRooms(Transform town)
    {
        ceramic=new Material(Resources.Load<Shader>("Ember/Relief")){enableInstancing=true};
        ceramic.SetFloat("_Kind",8);
        foreach(var r in town.GetComponentsInChildren<MeshRenderer>())
        {
            var parent=r.transform.parent;
            if(!parent)continue;
            if(parent.name=="Loom bank / lower street" && r.name is "Amphora" or "Neck" or "Mouth" or "Handle")r.enabled=false;
            if(parent.name=="Salt bread / lower rooms" && r.name is "Barley loaf" or "Amphora" or "Neck" or "Mouth" or "Handle")r.enabled=false;
        }
        void PlaceWork(string label,Vector3 at,System.Action<EmberChisel> shape,int token=-1)
        {
            var m=new EmberChisel();shape(m);
            var mesh=m.Bake(label);craftMeshes.Add(mesh);
            var t=new GameObject(label).transform;
            t.SetParent(town,false);t.localPosition=at;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=ceramic;
            if(token>=0)tokens.Add(token,r);
        }
        void Lantern(EmberChisel m,Vector3 at)
        {
            var id=Quaternion.identity;
            m.Lathe(at,id,8,BlueBlack,new(.147f,0,.147f),new(.168f,.092f,.168f),new(.144f,.17f,.144f));
            m.Lathe(at,id,8,LiveCoals,new(.122f,.158f,.122f),new(.118f,.37f,.118f),new(.05f,.427f,.05f));
            m.Lathe(at,id,8,Honey,new(.161f,.376f,.161f),new(.17f,.421f,.17f),new(.048f,.52f,.048f));
            for(int i=0;i<4;i++)
            {
                var point=at+Quaternion.AngleAxis(90*i,up)*right*.138f;
                m.Rod(point+up*.14f,point+up*.412f,.014f,.014f,Reeds,4);
            }
        }
        void Wheat(EmberChisel m,Vector3 at,int i)
        {
            var theta=i*2.42f;
            var across=A(Cos(theta),0,Sin(theta));
            var root=at+across*.029f;
            var tip=at+across*(.11f+.067f*Cos(i*3))+up*(.45f+.14f*Sin(i*6.5f));
            m.Rod(root,tip,.009f,.006f,Reeds,4);
            for(int g=0;g<5;g++)
            {
                var from=tip+(g-4)*up*.038f;
                m.Leaf(from,from+across*(g%2==0?.061f:-.065f)+up*.101f,Cross(across,up)*.038f,up*.026f,Reeds,i%2==0?Honey:Linen);
            }
        }
        void Seal(EmberChisel m,int side)
        {
            for(int i=0;i<12;i++)
            {
                float a=i*PI/12,b=(i+1)*PI/12;
                var v=A(side*Sin(a),0,Cos(a));var w=A(side*Sin(b),0,Cos(b));
                m.Tri(up*.041f,v*.226f+up*.04f,w*.226f+up*.04f,0xDA8E2B);
                m.Quad(v*.226f,v*.226f+up*.04f,w*.226f+up*.04f,w*.226f,Reeds);
                m.Rod(v*.21f+up*.049f,w*.21f+up*.049f,.016f,.016f,Honey,5);
            }
            m.Rod(A(side*.02f,.058f,-.178f),A(side*.02f,.058f,.174f),.018f,.018f,Linen,4);
            m.Rod(A(side*.02f,.058f,-.034f),A(side*.116f,.058f,.023f),.021f,.019f,Linen,4);
            m.Rod(A(side*.116f,.058f,.023f),A(side*.116f,.058f,.147f),.019f,.007f,Linen,4);
        }
        // Keep the walkable strip between the benches empty even after the door opens.
        for(int s=-1;s<=1;s+=2)
        {
            var bench=A(-44.56f+s*2.16f,.84f,30);
            PlaceWork("Larder · boat tags",bench,m=>{
                m.Box(A(0,.014f,0),A(.61f,.026f,3.53f),s==1?Teal:Chestnut);
                for(int j=0;j<5;j++)
                {
                    var floor=A(.033f*Sin(13*j),.03f,(j-2)*.682f);
                    float h=.55f+.135f*Sin(3.72f*j+s);
                    m.Lathe(floor,Quaternion.identity,9,j%3==1?0xC89E65:0xE5C082,
                        new(.202f,0,.205f),new(.274f,h*.27f,.265f),new(.222f,h*.82f,.227f),new(.101f,h,.102f),
                        new(.156f,h+.116f,.158f));
                    m.Rod(floor+up*(h-.004f),floor+up*(h+.04f),.123f,.121f,j%2==0?Lacquer:Teal,9);
                    var tag=floor+A(-s*.19f,h*.83f,-.111f);
                    m.Box(tag,A(.09f,.187f,.123f),Linen,Quaternion.Euler(0,s*15,-s*22));
                    m.Box(tag+right*(-s*.044f),A(.065f,.051f,.102f),Teal);
                    if(j%2==1)for(int i=0;i<7;i++)Wheat(m,floor+up*(h+.08f),i);
                }
            });
            var lamp=bench+A(0,.03f,-1.82f);
            PlaceWork("Larder · pilot light",lamp,m=>Lantern(m,zero));
            sunlight.AddLamp(Expand(lamp+up*.33f));
        }
        PlaceWork("Seed · entrusted grain",A(-44.13f,.448f,31.82f),m=>{
            m.Lathe(zero,Quaternion.identity,12,Chestnut,new(.16f,0,.16f),new(.305f,.192f,.305f));
            m.Rod(up*.172f,up*.236f,.315f,.314f,Honey,12);
            for(int i=0;i<12;i++)Wheat(m,up*.2f,i);
        },Seed);

        PlaceWork("Stone hearth · pilot fire",A(-44.62f,0,17.62f),m=>{
            m.Box(A(0,1.255f,.991f),A(1.473f,.81f,.092f),BlueBlack);
            m.Box(A(0,1.213f,1.046f),A(1.224f,.429f,.027f),LiveCoals);
            for(int i=-5;i<=5;i++)
            {
                float a=i*.273f;
                m.Box(A(.731f*Sin(a),1.168f+.772f*Cos(a),1.024f),A(.193f,.242f,.222f),
                    i%2==0?Reeds:0xD58C47,Quaternion.Euler(0,0,-i*15.63f));
            }
            for(int i=-2;i<=2;i++)m.Rod(A(i*.246f,1.101f,1.09f),A(i*.28f,1.48f+.158f*Cos(i*2.45f),1.095f),.137f,.008f,LiveCoals);
            m.Lathe(up*3.26f,Quaternion.identity,10,Chestnut,new(1.12f,0,.679f),new(.686f,.297f,.494f),new(.27f,.364f,.259f));
            m.Rod(up*3.61f,up*4.013f,.295f,.232f,BlueBlack,9);
            m.Rod(up*3.996f,up*4.10f,.288f,.284f,Reeds,9);
        });
        sunlight.AddLamp(P(-42.98f,17.55f,1.61f));
        PlaceWork("Kiln · ash rake",A(-43.125f,0,17.62f),m=>{
            m.Box(A(0,1.27f,0),A(.166f,.937f,1.174f),BlueBlack);
            for(int i=-4;i<=4;i++)
            {
                float a=i*.338f;
                m.Box(A(.054f,1.262f+.756f*Cos(a),.593f*Sin(a)),A(.243f,.246f,.224f),i%2==0?Honey:Reeds,Quaternion.Euler(i*19,0,0));
            }
            for(int i=-2;i<=2;i++)m.Rod(A(.092f,.978f,i*.183f),A(.098f,1.38f+.158f*Cos(i*2.51f),i*.21f),.113f,.007f,LiveCoals);
            m.Box(A(.095f,.922f,0),A(.342f,.135f,1.206f),Cord);
        });
        PlaceWork("Baker · split loaves",A(-44.58f,1.016f,19.28f),m=>{
            m.Box(A(-.041f,.017f,.031f),A(2.13f,.036f,1.037f),Linen);
            for(int i=-1;i<=1;i+=2)for(int j=0;j<2;j++)
            {
                var p=A(i*.699f,.115f,j*.49f-.23f);
                m.Ball(p,A(.297f,.125f,.194f),j==0?Reeds:0xD89038,9);
                for(int r=-1;r<=1;r++)m.Rod(p+A(r*.125f-.055f,.107f,.092f),p+A(r*.125f+.036f,.107f,-.087f),.017f,.014f,Honey);
            }
            for(int i=0;i<11;i++)m.Ball(A(.316f*Cos(i*1.6f),.051f,.387f*Sin(3.74f*i)),A(.037f,.011f,.022f),Reeds,5);
        });
        PlaceWork("Seal · flame",A(-44.65f,1.069f,19.26f),m=>Seal(m,1),Flour);
        PlaceWork("Seal · ledger",A(-39.02f,1.079f,18.4f),m=>Seal(m,-1),Ledger);
        PlaceWork("Ledger · reed and ink",A(-39,1.016f,18.41f),m=>{
            m.Rod(A(-1.02f,.012f,-.31f),A(-1.02f,.21f,-.31f),.122f,.088f,BlueBlack);
            m.Rod(A(-1.02f,.16f,-.31f),A(-.79f,.527f,-.192f),.019f,.014f,Honey,5);
            m.Leaf(A(-.883f,.386f,-.235f),A(-.644f,.713f,-.17f),forward*.096f,right*.056f,Reeds,Linen);
            for(int i=0;i<2;i++)m.Rod(A(.454f,.092f,.407f+i*.092f),A(.927f,.092f,.407f+i*.092f),.067f,.067f,Linen);
            Lantern(m,A(1.046f,.02f,-.274f));
        });
        sunlight.AddLamp(P(-37.95f,18.13f,1.31f));
        for(int index=0;index<4;index++)
        {
            bool wool=index<2;
            var top=index switch
            {
                0=>A(-84.31f,.98f,15.08f),1=>A(-84.31f,.98f,20.52f),
                2=>A(-60.19f,.98f,24.04f),_=>A(-63.19f,.98f,24.04f)
            };
            PlaceWork(wool?"Wool · dyed skeins":"Oars · pitch jars",top,m=>{
                var along=wool?forward:right;
                int yarn=index%2==0?Lacquer:Teal;
                m.Box(up*.009f,A(1.766f,.02f,.837f),Cord);
                for(int i=-1;i<=1;i++)
                {
                    var p=along*(i*.537f)+up*.021f;
                    if(wool)
                    {
                        m.Rod(p,p+up*.62f,.084f,.081f,Reeds,7);
                        m.Rod(p+up*.037f,p+up*.533f,.2f,.205f,i==0?Linen:yarn,9);
                        for(int j=0;j<5;j++)m.Rod(p+up*(.084f+j*.084f),p+up*(.105f+j*.084f),.215f,.214f,i==0?Reeds:j%2==0?Honey:Chestnut,9);
                        m.Rod(p+up*.515f,p+up*.586f,.234f,.223f,Cord,9);
                    }
                    else
                    {
                        m.Lathe(p,Quaternion.identity,10,i==0?Teal:Chestnut,new(.125f,0,.125f),new(.226f,.28f,.226f),
                            new(.208f,.422f,.208f),new(.109f,.492f,.109f),new(.129f,.591f,.129f));
                        m.Rod(p+up*.271f,p+up*.335f,.235f,.233f,Honey,10);
                        m.Rod(p+up*.57f,p+up*.619f,.151f,.151f,Reeds,10);
                        m.Rod(p+up*.62f,p+up*.624f,.102f,.102f,BlueBlack,10);
                    }
                }
                Lantern(m,A(.781f,.053f,-.182f));
            });
            sunlight.AddLamp(Expand(top+A(.781f,.333f,-.182f)));
        }
        PlaceWork("Loom · red weft",A(-84.894f,.17f,17.996f),m=>{
            for(int side=-1;side<=1;side+=2)
            {
                m.Rod(A(.05f,0,side*1.26f),A(0,2.576f,side*1.26f),.078f,.061f,Cord);
                m.Rod(A(0,1.637f+side*1.012f,-1.42f),A(0,1.637f+side*1.012f,1.42f),.072f,.072f,Reeds);
            }
            for(int i=-10;i<=10;i++)
            {
                var p=A(.064f,.64f,i*.106f);
                m.Rod(p,p+up*1.96f,.013f,.013f,i%2==0?Linen:Honey,4);
                m.Rod(p+right*.013f,p+right*.013f+up*(1.24f-.48f*Abs(i/10f)),.055f,.056f,i%3==0?Lacquer:Teal,5);
            }
        });
    }
    void ReleaseCraft()
    {
        foreach(var mesh in craftMeshes)Destroy(mesh);
        if(ceramic)Destroy(ceramic);
    }
}
