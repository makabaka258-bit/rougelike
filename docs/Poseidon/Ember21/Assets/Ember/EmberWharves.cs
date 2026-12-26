using UnityEngine;
using static UnityEngine.Mathf;

// The cargo stands on five existing retaining walls. Read the cap after
// sectioning the street so the display always meets the visible surface.
public sealed partial class KiteWalk
{
    void DressWharves(Transform town)
    {
        var anchors=new[]{P(-72,-23),P(-10,-20),P(68,17),P(-6,43),P(-90,69)};
        var meshes=town.GetComponentsInChildren<MeshRenderer>();
        for(int i=0;i<anchors.Length;i++)
        {
            var at=anchors[i];
            float y=float.NegativeInfinity;
            bool cross=false;
            foreach(var r in meshes)
            {
                if(!r.enabled||r.forceRenderingOff||r.name is not ("Retaining wall" or "Rim" or "Cut stone · Retaining wall"))continue;
                var b=r.bounds;
                if(Gap(at,b.center)>.12f||b.max.y<y)continue;
                y=b.max.y;cross=b.size.z>b.size.x;
            }
            if(float.IsNegativeInfinity(y)){Debug.LogWarning("B21 missing cargo ledge "+i);continue;}
            at.y=y;
            var art=new EmberChisel();
            int cloth=i switch{0=>0x246A61,1=>0x485471,2=>0xA14426,3=>0x186D85,_=>0x933736};
            art.Box(A(0,.021f,0),A(3.83f,.047f,1.12f),cloth);
            foreach(int side in new[]{-1,1})
            {
                art.Box(A(side*1.74f,.052f,0),A(.082f,.022f,1.105f),Linen);
                art.Box(A(side*1.61f,.052f,0),A(.034f,.022f,1.105f),Honey);
            }
            void Coil(float x,float z,float radius,float height,int colour)
            {
                var prev=A(x+radius,height,z);
                for(int k=1;k<=36;k++)
                {
                    float t=k*PI/7;
                    float r=radius*(1-.018f*k);
                    var p=A(x+r*Cos(t),height,z+r*Sin(t));
                    art.Rod(prev,p,.035f,.035f,colour,5);prev=p;
                }
            }
            if(i==0)
            {
                // Cork floats and the net maker's knotted mesh.
                Coil(-1.17f,0,.4f,.093f,Reeds);
                for(int k=0;k<=9;k++)
                {
                    float x=-.59f+k*.224f;
                    art.Rod(A(x,.074f,-.46f),A(x+.19f,.076f,.46f),.023f,.023f,Linen,4);
                    if(k%2==0)art.Ball(A(x,.137f,-.453f),A(.094f,.105f,.122f),Honey);
                }
                for(int k=0;k<=4;k++)
                    art.Rod(A(-.59f+.047f*k,.078f,-.46f+k*.23f),A(1.43f+.047f*k,.078f,-.46f+k*.23f),.024f,.024f,Reeds,4);
            }
            else if(i==1)
            {
                // Broken fetters with a pair of keys.
                for(int k=0;k<8;k++)
                {
                    float x=k*.32f-1.31f,z=.2f*Sin(2*x);
                    var prev=A(x+.245f,.11f,z);
                    for(int j=1;j<=10;j++)
                    {
                        float angle=j*PI*.2f;
                        var p=A(x+.245f*Cos(angle),.11f+(k%2)*.071f*Sin(angle),z+.166f*Sin(angle));
                        art.Rod(prev,p,.044f,.044f,k%2==0?0x67777C:0x404D57,6);prev=p;
                    }
                }
                for(int k=0;k<2;k++)
                {
                    float x=1.06f+.32f*k;
                    art.Rod(A(x,.115f,-.31f),A(x,.115f,.27f),.043f,.043f,Honey);
                    art.Rod(A(x,.075f,.28f),A(x,.158f,.28f),.124f,.124f,Reeds);
                    art.Box(A(x+.075f,.11f,-.28f),A(.174f,.1f,.102f),Honey);
                }
            }
            else if(i==2)
            {
                foreach(int s in new[]{-1,1})
                {
                    float h=.102f+(s+1)*.066f;
                    art.Rod(A(-1.66f*s,h,-.21f),A(.85f*s,h,.115f),.065f,.049f,Reeds);
                    art.Leaf(A(.67f*s,h,.08f),A(1.62f*s,h,.198f),A(0,0,.204f),A(0,.074f,0),Honey,Linen);
                    art.Rod(A(-1.57f*s,h,-.2f),A(-1.3f*s,h,-.16f),.076f,.076f,Cord);
                }
            }
            else if(i==3)
            {
                Coil(-.9f,0,.47f,.114f,Honey);
                Coil(.06f,-.22f,.263f,.089f,Linen);
                var p=A(.94f,.045f,0);
                art.Lathe(p,Quaternion.identity,10,Reeds,new(.26f,0,.26f),new(.364f,.277f,.364f));
                art.Rod(p+A(0,.277f,0),p+A(0,.29f,0),.307f,.307f,Teal,10);
            }
            else
            {
                for(int k=0;k<3;k++)
                {
                    float z=(k-1)*.31f;
                    art.Rod(A(-1.48f,.175f,z),A(1.46f,.175f,z),.151f,.149f,k==1?0xBC4D37:Lacquer,9);
                    foreach(int s in new[]{-1,1})art.Rod(A(s*.95f,.175f,z),A(s*1.064f,.175f,z),.164f,.164f,Linen,9);
                }
            }
            var mesh=art.Bake(moorings[i]+" · cargo");craftMeshes.Add(mesh);
            var t=new GameObject(mesh.name).transform;
            t.SetParent(town,false);t.position=at;t.localScale=A(1/Span,1,1/Span);
            if(cross)t.rotation=Quaternion.Euler(0,90,0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=ceramic;
        }
    }
}
