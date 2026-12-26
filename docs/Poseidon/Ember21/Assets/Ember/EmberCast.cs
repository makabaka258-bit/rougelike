using System;
using System.Collections.Generic;
using UnityEngine;
using Apollo.KiteCombat;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Presentation only. Read the existing B street controller, never feed its
// transforms, hit windows or character dimensions back into combat.
internal sealed partial class EmberCast : MonoBehaviour
{
    const int Skin=0xC77B4E, LightSkin=0xEDAC73, Sable=0x422431, Ink=0x172637,
        Cream=0xFAE7C2, Bone=0xD7B786, Bronze=0xA05A26, Gold=0xE79E31,
        Sun=0xFFE395, Red=0xB92727, Orange=0xF65B25, White=0xFFFAE6,
        Sea=0x139794, Glass=0x60E7D0, Steel=0xB9DAD5, Dusk=0x38455B,
        Night=0x172030, Plum=0x53203A, Wine=0x9F2044, Rose=0xF75853;
    static readonly Quaternion I=Quaternion.identity;
    readonly Dictionary<string,Mesh> shapes=new();
    Material pigment;
    Transform BoneAt(Transform owner,string id,Vector3 local,Action<EmberChisel> build=null)
    {
        var o=new GameObject(id);
        o.layer=owner.gameObject.layer;
        o.transform.SetParent(owner,false);
        o.transform.localPosition=local;
        if(build!=null)
        {
            if(!shapes.TryGetValue(id,out var shape))
            {
                var art=new EmberChisel();
                build(art);
                shape=art.Bake(id);
                shapes.Add(id,shape);
            }
            o.AddComponent<MeshFilter>().sharedMesh=shape;
            var r=o.AddComponent<MeshRenderer>();
            r.sharedMaterial=pigment;
            r.receiveShadows=true;
        }
        return o.transform;
    }
    void OnDestroy()
    {
        if(court)Destroy(court.gameObject);
        foreach(var mesh in shapes.Values)Destroy(mesh);
        if(pigment)Destroy(pigment);
    }
    sealed class Figure
    {
        public ApolloPlayer hero;
        public CombatEnemy foe;
        public Transform owner,root,spine,neck,robe,weapon,shell;
        public Transform[] gear;
        public Transform highString,lowString,arrow;
        public float draw,pulse;
        public Renderer chest,edge;
        public MaterialPropertyBlock light=new();
        public readonly Transform[] arms=new Transform[4],legs=new Transform[4],boots=new Transform[2];
        public Vector3 last,travel,drift;
        public float stride,pace,hit,clock,fall;
        public int life;
        public bool active;
    }
    readonly List<Figure> figures=new();
    public void Bind(CombatRoom room)
    {
        if(!pigment)
        {
            pigment=new Material(Resources.Load<Shader>("Ember/Relief")){enableInstancing=true};
            pigment.SetFloat("_Kind",7);
        }
        figures.Clear();
        Add(room.Player,null);
        foreach(var e in room.Enemies)Add(null,e);
        Tick(0);
    }
    Figure Add(ApolloPlayer hero,CombatEnemy enemy,Transform studio=null)
    {
        var owner=studio?studio:hero?hero.transform:enemy.transform;
        var rig=new Figure {owner=owner,hero=hero,foe=enemy,last=owner.position,life=hero?hero.Life:enemy.Life};
        // Leave combat's mark symbol and warning geometry in place.
        foreach(var mesh in owner.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(!hero && (mesh.transform.parent?.name!="Shell"||mesh.transform.localPosition.y>1.88f))continue;
            mesh.enabled=false;
        }
        if(!hero)rig.shell=owner.Find("Shell");
        string id=hero?"Sun":enemy.Kind==EnemyKind.Oracle?"Tide":"Guard";
        bool archer=id=="Tide";
        rig.root=BoneAt(owner,id+" · stance",zero);
        rig.root.localScale=one*(hero?1.06f:archer?.95f:.98f);
        rig.spine=BoneAt(rig.root,id+" · cuirass",up*.87f,m=>Torso(m,hero,archer));
        rig.neck=BoneAt(rig.spine,id+" · face",up*.79f,m=>Head(m,hero,archer));
        rig.robe=BoneAt(rig.spine,id+" · mantle",new Vector3(0,.62f,-.21f),m=>Cape(m,hero,archer));
        rig.weapon=BoneAt(rig.root,id+" · hand pivot",up*1.04f);
        if(hero)rig.gear=new[]{
            BoneAt(rig.weapon,"Moon reaper",zero,Scythe),
            BoneAt(rig.weapon,"Daybreak",zero,Bow),
            BoneAt(rig.weapon,"Right edge",zero,m=>Blade(m,1)),
            BoneAt(rig.weapon,"Seven strings",zero,Lyre),
            BoneAt(rig.weapon,"Left edge",zero,m=>Blade(m,-1))};
        else rig.gear=new[]{BoneAt(rig.weapon,id+" · arms",zero,m=>GuardArms(m,archer))};
        rig.chest=rig.spine.GetComponent<MeshRenderer>();
        rig.edge=rig.gear[0].GetComponent<MeshRenderer>();
        if(hero||archer)
        {
            var bow=rig.gear[hero?1:0];
            rig.highString=BoneAt(bow,"Bowstring",zero,StringMesh);
            rig.lowString=BoneAt(bow,"Bowstring",zero,StringMesh);
            rig.arrow=BoneAt(bow,"Nocked arrow",zero,ArrowMesh);
        }
        for(int k=0;k<2;k++)
        {
            rig.arms[k*2]=BoneAt(rig.root,id+" · sleeve",zero,m=>UpperArm(m,hero,archer));
            rig.arms[k*2+1]=BoneAt(rig.root,id+" · bracer",zero,m=>Forearm(m,hero));
            rig.legs[k*2]=BoneAt(rig.root,id+" · thigh",zero,m=>Thigh(m,hero));
            rig.legs[k*2+1]=BoneAt(rig.root,id+" · greave",zero,m=>Shin(m,hero));
            rig.boots[k]=BoneAt(rig.root,id+" · sandal",zero,m=>{
                m.Box(new Vector3(0,-.078f,.049f),new Vector3(.174f,.062f,.275f),Ink);
                m.Ball(new Vector3(0,-.028f,.037f),new Vector3(.089f,.077f,.145f),hero?Sable:Night);
                m.Box(new Vector3(0,.003f,.084f),new Vector3(.177f,.068f,.048f),hero?Gold:Bronze);
            });
        }
        if(!studio)figures.Add(rig);
        return rig;
    }
}
