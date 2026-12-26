using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// B streets. Replace repetitive block props only on the original shelves and counters.
// Everything stays outside the footpath. A fixture follows its support during cutaways.
public sealed class EmberMarket : MonoBehaviour
{
    public readonly List<Vector3> Lamps = new();
    readonly List<(MeshRenderer support, MeshRenderer decor)> fixtures = new();
    readonly List<Mesh> meshes = new();
    readonly Dictionary<int,Material> materials = new();
    readonly List<MeshRenderer> retired = new();
    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly Dictionary<int,List<int>> faces = new();
    MeshRenderer[] street;
    Shader shader;
    int kind;

    const int Glaze = 0, Bronze = 2, Wool = 3, Foliage = 4, Ember = 6;
    const int Umber = 0x68382B, Gold = 0xE2AD53, Ivory = 0xE8C98F, Ink = 0x21464D;
    const int Clay = 0xBE5934, Brass = 0xA06632;
    static Color32 Pigment(int hex) => new((byte)(hex>>16), (byte)(hex>>8), (byte)hex, 255);

    public void Install()
    {
        if (fixtures.Count != 0) return;
        var quarter = GameObject.Find("82 Lamps");
        shader = Resources.Load<Shader>("Ember/Relief");
        if (!quarter || !shader) return;
        street = quarter.GetComponentsInChildren<MeshRenderer>();

        // Oil shop and salt seller. Lamps hang against the back wall, never over the doors.
        Shop(-80, 3.4f, true);
        Shop(-75, 7.4f, false);
        Rug();
        Counter(-77, -6, 1.145f, 6, true);
        Counter(-62, -8, 1.145f, 4, false);
        Counter(-65, -1, 2.585f, 6, false);
        street = null;
    }

    MeshRenderer Anchor(string label, Vector3 center)
    {
        foreach (var r in street)
            if ((r.bounds.center-center).sqrMagnitude < .019f && r.name == label) return r;
        return null;
    }

    void RetirePots(float x,float z,float width)
    {
        foreach (var r in street)
        {
            var p = r.bounds.center;
            if (Abs(p.z-z)>.42f || Abs(p.x-x)>width*.5f || !r.enabled) continue;
            if (r.name!="Amphora" && r.name!="Neck" && r.name!="Mouth" && r.name!="Handle") continue;
            retired.Add(r);
            r.enabled = false;
        }
    }

    void Shop(float x,float z,bool oil)
    {
        var shelf = Anchor("Shelf",new Vector3(x,1.15f,z+.02f));
        if (!shelf) return;
        RetirePots(x,z,3);
        var p = new Vector3(x,1.22f,z-.025f);
        Vase(p-left*.74f,.67f,oil ? Clay : Ink);
        Vase(p,.84f,oil ? Ink : Clay);
        Vase(p+left*.74f,.55f,oil ? 0xCE7438 : 0xBA864C);
        Herb(p+left*1.45f);
        Mount(shelf, "Painted oil jars");
        var lintel = Anchor("Lintel",new Vector3(x,2.94f,z+.36f));
        if (!lintel) return;
        Lamp(new Vector3(x-(oil ? 2.84f : 2.37f),2.02f,z-.41f),lintel);
        if (oil) Lamp(new Vector3(x+2.84f,2.02f,z-.41f),lintel);
    }

    void Counter(float x, float z, float y, float width, bool fruit)
    {
        var rim = Anchor("Rim",new Vector3(x,y-.045f,z));
        if (!rim) return;
        RetirePots(x,z,width);
        var p = new Vector3(x,y+.004f,z-.09f);
        float stride = width/6;
        Vase(p-left*(1.25f*stride),.63f,Clay);
        Vase(p-left*(1.96f*stride),.48f,Ink);
        if (fruit)
        {
            Fruit(p+left*1.68f,0xE6902D);
            Fruit(p+left*.66f,0xBA3628);
        }
        else
        {
            Vase(p+left*(1.71f*stride),.69f,0xCE7238);
            Herb(p+left*(.61f*stride));
        }
        Mount(rim,fruit ? "Pomegranates and citron" : "Lamp market");
    }

    void Lamp(Vector3 p,MeshRenderer lintel)
    {
        kind = Bronze;
        var hook = p+up*.85f;
        Rod(hook,hook+forward*.54f,.047f,Umber);
        Rod(hook+forward*.48f-up*.31f,hook+forward*.08f,.035f,Brass);
        Rod(hook,p+up*.37f,.026f,Gold);
        Turn(p,8,(.03f,-.49f,Umber),(.12f,-.35f,Gold),(.25f,-.28f,Brass),(.25f,-.22f,Gold));
        Turn(p,8,(.29f,.23f,Gold),(.29f,.28f,Gold),(.12f,.4f,Brass),(.06f,.45f,Gold));
        for(int i=0;i<4;i++)
        {
            var rib=p+Radial(i,4)*.217f;
            Rod(rib-up*.24f,rib+up*.25f,.022f,Brass);
        }
        kind = Ember;
        Turn(p,8,(.17f,-.25f,0xD16519),(.21f,-.12f,0xFF971F),(.21f,.14f,0xFFDA73),(.18f,.25f,0xFFAB32));
        Lamps.Add(p);
        Mount(lintel,"Hammered lamp");
    }

    void Vase(Vector3 p,float h,int body)
    {
        kind=Glaze;
        int trim = body==Ink ? Gold : 0x442D29;
        Turn(p,10,(.14f*h,0,Umber),(.15f*h,.07f*h,trim),(.27f*h,.4f*h,body),
            (.275f*h,.47f*h,trim),(.275f*h,.54f*h,Ivory),(.265f*h,.59f*h,trim),
            (.13f*h,.76f*h,body),(.115f*h,.9f*h,body),(.16f*h,.93f*h,trim),
            (.16f*h,h,body),(.095f*h,h,Ivory),(.085f*h,.81f*h,Umber));
        for(int side=-1;side<=1;side+=2)
        {
            var grip=p+(right*(side*.31f)+up*.77f)*h;
            Rod(p+(right*(side*.12f)+up*.85f)*h,grip,.044f*h,body);
            Rod(grip,p+(right*(side*.235f)+up*.54f)*h,.041f*h,body);
        }
    }

    void Herb(Vector3 p)
    {
        kind=Glaze;
        Turn(p,8,(.13f,0,Umber),(.19f,.22f,Clay),(.21f,.24f,Umber),(.21f,.29f,0xD88B60),(.17f,.29f,Ivory));
        kind=Foliage;
        for(int i=0;i<11;i++)
        {
            Vector3 d=Radial(i*4,11), side=Cross(up,d)*.067f;
            Vector3 basePoint=p+up*.27f+d*.045f;
            Vector3 fold=basePoint+up*(.22f+i%3*.055f)+d*.125f;
            Vector3 tip=fold+up*(i%3*.112f-.06f)+d*.17f;
            var hue = i%2==0 ? 0x688C55 : 0x9EB657;
            Quad(basePoint,fold-side,tip,fold+side,hue);
            Quad(basePoint,fold+side,tip,fold-side,0x48745A);
        }
    }

    void Fruit(Vector3 p,int color)
    {
        kind=Glaze;
        Turn(p,10,(.24f,0,Umber),(.38f,.165f,0xAA6837),(.39f,.205f,Ivory),(.34f,.215f,Brass));
        for (int i=0;i<8;i++)
        {
            var center=p+up*(i==7 ? .303f : .215f)+(i==7 ? zero : Radial(i,7)*.226f);
            Turn(center,6,(.035f,-.08f,Umber),(.098f,-.012f,color),(.079f,.065f,color),(.026f,.097f,color));
        }
    }

    // The woven border leaves the centre unmarked, so it cannot be mistaken for a telegraph.
    void Rug()
    {
        var mat=Anchor("Inlaid mat",new Vector3(-80,.1f,1));
        if(!mat) return;
        var c=mat.bounds.center;
        foreach(var r in street)
            if (r.enabled && (r==mat || (r.bounds.center-c).sqrMagnitude<1.4f && r.name=="Stitches"))
            {
                r.enabled=false;
                retired.Add(r);
            }
        kind=Wool;
        Vector3 o=new(c.x,mat.bounds.max.y+.008f,c.z);
        // Adjacent strips share edges; no stacked coplanar decals.
        Vector3 a=right*1.7f,b=forward*1.2f;
        foreach((float inset,int color) in new[]{(.075f,Ink),(.05f,Ivory),(.185f,0xB5743F),(.05f,Ivory)})
        {
            Vector3 u=a-right*inset,v=b-forward*inset;
            for(int s=-1;s<=1;s+=2)
            {
                Quad(o+(a+b)*s,o+(a-b)*s,o+(u-v)*s,o+(u+v)*s,color);
                Quad(o+(b-a)*s,o+(b+a)*s,o+(u+v)*s,o+(v-u)*s,color);
            }
            a=u;b=v;
        }
        Quad(o-a-b,o-a+b,o+a+b,o+a-b,0x286069);
        for(int s=-1;s<=1;s+=2)
            for(int i=-6;i<=6;i++)
            {
                var start=o+right*(1.7f*s)+forward*(i*.16f);
                var end=start+right*(.12f*s);
                Quad(start-forward*.039f*s,start+forward*.039f*s,end+forward*.039f*s,end-forward*.039f*s,Ivory);
            }
        Mount(mat,"Indigo runner");
    }

    static Vector3 Radial(int i,int n)
    {
        float theta=i*(2*PI/n);
        return new Vector3(Sin(theta),0,Cos(theta));
    }

    // Faceted surface of revolution. Each ring specifies its band colour.
    void Turn(Vector3 p,int sides,params (float radius,float height,int tint)[] rings)
    {
        for(int i=0;i<sides;i++)
        {
            Vector3 a=Radial(i,sides), b=Radial((i+1)%sides,sides);
            for(int j=1;j<rings.Length;j++)
            {
                var low=rings[j-1]; var high=rings[j];
                var bottom=p+up*low.height; var top=p+up*high.height;
                Quad(bottom+a*low.radius,bottom+b*low.radius,top+b*high.radius,top+a*high.radius,high.tint);
            }
            var last=rings[rings.Length-1];
            var end=p+up*last.height;
            Quad(end,end+a*last.radius,end+b*last.radius,end,last.tint);
        }
    }

    void Rod(Vector3 start,Vector3 end,float radius,int tint)
    {
        var dir=(end-start).normalized;
        var x=Cross(dir,Abs(dir.y)>.9f ? right : up).normalized*radius;
        var z=Cross(x,dir);
        for(int j=0;j<5;j++)
        {
            var a=Radial(j,5); var b=Radial(j+1,5);
            var u=x*a.x+z*a.z; var v=x*b.x+z*b.z;
            Quad(start+u,start+v,end+v,end+u,tint);
        }
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tint)
    {
        if(!faces.TryGetValue(kind,out var indices)) faces[kind]=indices=new List<int>();
        int first=vertices.Count;
        var color=Pigment(tint);
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        colors.Add(color); colors.Add(color); colors.Add(color);
        indices.Add(first); indices.Add(first+1); indices.Add(first+2);
        if(a==d) return;
        vertices.Add(d); colors.Add(color);
        indices.Add(first); indices.Add(first+2); indices.Add(first+3);
    }

    void Mount(MeshRenderer support,string label)
    {
        var obj=new GameObject(label);
        obj.transform.SetParent(transform,true);
        var mesh=new Mesh {name=label};
        meshes.Add(mesh);
        mesh.SetVertices(vertices); mesh.SetColors(colors);
        mesh.subMeshCount=faces.Count;
        var slots=new Material[faces.Count];
        int slot=0;
        foreach(var entry in faces)
        {
            if(!materials.TryGetValue(entry.Key,out var material))
            {
                material=new Material(shader){name="Market / "+entry.Key};
                material.SetColor("_Color",Color.white);
                material.SetFloat("_Kind",entry.Key);
                materials.Add(entry.Key,material);
            }
            slots[slot]=material;
            mesh.SetTriangles(entry.Value,slot++);
        }
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterials=slots;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        fixtures.Add((support,renderer));
        vertices.Clear(); colors.Clear(); faces.Clear();
    }

    void LateUpdate()
    {
        foreach (var (support,decor) in fixtures)
            decor.forceRenderingOff=!support || !support.enabled || support.forceRenderingOff;
    }

    void OnDestroy()
    {
        foreach(var fixture in fixtures) if(fixture.decor) Destroy(fixture.decor.gameObject);
        foreach(var mesh in meshes) Destroy(mesh);
        foreach(var material in materials.Values) Destroy(material);
        foreach(var r in retired) if(r) r.enabled=true;
    }
}
