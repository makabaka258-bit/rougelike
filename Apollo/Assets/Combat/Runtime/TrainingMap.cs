using System.Collections.Generic;
using UnityEngine;
using static Apollo.Combat.Blocks;

using static Apollo.Combat.Balance;

namespace Apollo.Combat
{
    // A fixture for combat and navigation tests, independent of B's run generator.
    public sealed class TrainingMap
    {
        public const int W = 35, H = 27;
        public const int Middle = W * (H / 2) + W / 2;
        public readonly Transform root;
        public readonly Texture2D chart;
        public readonly int seed;
        public readonly List<EnemySpawn> spawns = new();
        public int Walkable { get; private set; }
        public int Connected { get; private set; }
        readonly int[] cells = new int[W * H]; // 0 chasm, 1 bridge, 2+ court, -1 cover
        readonly int[] next = new int[W * H];
        readonly int[] queue = new int[W * H];
        readonly int[] directions = { 1,-1,W,-W };
        readonly System.Random rng;
        readonly Material material;
        int target = -1;
        readonly string[] floorColors = { "000000","79604B","394463","33465A","444266","264960",
            "3A435C","284B50","45415A","334763","46405D" };
        static int Id(int x,int z) => Middle + x + W*z;
        static Vector3 World(int i) => new Vector3((i%W-W/2)*2,0,(i/W-H/2)*2);
        static int Cell(Vector3 v) => Id(Mathf.RoundToInt(v.x/2),Mathf.RoundToInt(v.z/2));
#if UNITY_EDITOR || DEBUG
        internal bool CanStand(Vector3 point) =>
            Mathf.Abs(point.x)<W-1 && Mathf.Abs(point.z)<H-1 && cells[Cell(point)]>0;
#endif

        TrainingMap(int number)
        {
            seed = number;
            rng = new System.Random(seed);
            Layout();
            RouteTo(Vector3.zero);
        }

        public static bool Reachable(int number)
        {
            var plan = new TrainingMap(number);
            foreach (var spawn in plan.spawns)
                if (plan.next[Cell(spawn.at)] < 0) return false;
            return plan.Walkable == plan.Connected;
        }

        public TrainingMap(Material stone, int number) : this(number)
        {
            material = stone;
            root = Group(null, "Archipelago " + seed, Vector3.zero);
            chart = new Texture2D(W,H,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point };
            Draw();
        }

        void Fill(int x,int z,int width,int height,int value)
        {
            for(int j=z;j<z+height;j++)
                for(int i=x;i<x+width;i++) cells[Id(i,j)] = value;
        }

        void Layout()
        {
            // A connected ring and four spokes. Each crossing can shift independently.
            for(int i=-1; i<=1; i++)
            {
                for(int k=-1;k<=0;k++)
                {
                    Fill(12*k,9*i + rng.Next(-1,1),13,rng.Next(GameData.Map.bridgeMin,GameData.Map.bridgeMax+1),1);
                    Fill(12*i + rng.Next(-1,1),9*k, rng.Next(GameData.Map.bridgeMin,GameData.Map.bridgeMax+1),10,1);
                }
            }
            int theme = 2;
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
            {
                int x=12*i,z=9*j;
                bool center = i==0 && j==0;
                int w=center ? 5 : 4;
                Fill(x-w,z-3,2*w+1,7,theme++);
                foreach(int side in new[]{-1,1})
                {
                    int sign = rng.Next(2)==0 ? 1 : -1;
                    if (!center)
                    {
                        cells[Id(x+side*w,z+sign*3)] = 0;
                        Fill(x+(side<0?-3:2),z+sign*2, rng.Next(1,GameData.Map.cover+1),1,-1);
                        if (rng.Next(GameData.Map.postChance)==GameData.Map.postChance-1) cells[Id(x+side*3,z-sign*2)]=-1;
                    }
                    else cells[Id(side*3,side*1)]=-1;
                }
                // Side courts split around fissures. Corner courts shelter an L-shaped gallery.
                if (i == 0 && j != 0)
                {
                    Fill(x-2,z-1,1,3,0);
                    Fill(x+2,z-1,1,3,0);
                    for (int side=-1;side<=1;side+=2)
                        for (int sideZ=-1;sideZ<=1;sideZ+=2) cells[Id(x+side*2,z+sideZ*2)] = 4;
                }
                else if (i != 0 && j == 0)
                {
                    Fill(x-1,z+1,3,1,-1);
                    Fill(x-1,z-1,3,1,-1);
                }
                else if (!center)
                {
                    Fill(x+2*i,z-1,1,3,-1);
                    cells[Id(x+i,z+j)]=-1;
                    cells[Id(x+1,z-1)]=theme-1;
                    Fill(x+3*i,z-1,1,3,0);
                }
                if (center)
                {
                    spawns.Add(new EnemySpawn(EnemyKind.Pursuer,-GameData.Trial.meleeX,GameData.Trial.meleeZ));
                    spawns.Add(new EnemySpawn(EnemyKind.Pursuer,GameData.Trial.meleeX,GameData.Trial.meleeZ));
                    spawns.Add(new EnemySpawn(EnemyKind.Oracle,0,GameData.Trial.rangedZ));
                }
                else
                {
                    spawns.Add(new EnemySpawn((i+j)%2==0 ? EnemyKind.Oracle : EnemyKind.Pursuer,x*2,z*2));
                    if (i*j!=0 && GameData.Map.cornerGuard==1) spawns.Add(new EnemySpawn(EnemyKind.Pursuer,x*2+2,z*2-2));
                }
            }
            // Trim isolated pieces behind broken parapets.
            RouteTo(Vector3.zero);
            for (int index=0;index<cells.Length;index++)
                if (cells[index] > 0)
                {
                    if (next[index] < 0) cells[index]=0;
                    else Walkable++;
                }
        }

        Transform Tile(Vector3 v,Vector3 size, Color c,float angle=0,bool solid=false)
        {
            var t = Box(root,material,c,v,size,angle);
            if (solid) t.gameObject.AddComponent<BoxCollider>();
            return t;
        }

        void Draw()
        {
            var bronze=Hex("B88A55");
            var dark=Hex("1A2138");
            var trim=Hex("56718C");
            for(int i=0;i<cells.Length;i++)
            {
                int cell=cells[i];
                chart.SetPixel(i%W,i/W,cell==0 ? Hex("101729") : cell<0 ? Hex("29314A") :
                    cell==1 ? bronze : Hex("546587"));
                if (cell==0) continue;
                var pos=World(i);
                if (cell<0)
                {
                    float h=rng.Next(2)==1 ? 1.35f : 1.9f;
                    Tile(pos+Vector3.up*(h*.5f-.4f),new Vector3(2,h+.8f,2),dark,0,true);
                    Tile(pos+Vector3.up*h,new Vector3(2.06f,.16f,2.06f),trim);
                    Tile(pos+Vector3.up*(h+.09f),new Vector3(1,.07f,1),bronze,45);
                    Tile(pos+Vector3.up*(h+.13f),new Vector3(.74f,.06f,.74f),dark,45);
                    continue;
                }
                var tint = Hex(floorColors[cell]) * (rng.Next(2)==1 ? 1 : .925f);
                Tile(pos-Vector3.up*.61f,new Vector3(1.99f,1.22f,1.99f),tint);
                if (cell==1)
                    Tile(pos+Vector3.up*.014f,new Vector3(.43f,.025f,.43f),bronze,45);
                foreach(var offset in directions)
                {
                    if (cells[i+offset]!=0) continue;
                    var dir = (World(i+offset)-pos)*.5f;
                    var edge = pos+dir*.985f;
                    float yaw=dir.x==0 ? 0 : 90;
                    // A rail catches movement and projectiles before the drop.
                    var rail=Tile(edge+Vector3.up*.18f,new Vector3(2,.35f,.15f),dark,yaw,true);
                    var box=rail.GetComponent<BoxCollider>();
                    box.size=new Vector3(1,5,1);
                    box.center=Vector3.up*1.65f;
                    Tile(edge+Vector3.up*.38f,new Vector3(2,.065f,.16f),cell==1?Gold:trim,yaw);
                    if (rng.Next(GameData.Map.detail)==0)
                    {
                        Tile(edge+Vector3.up*.63f,new Vector3(.44f,1.38f,.44f),dark);
                        Tile(edge+Vector3.up*1.38f,new Vector3(.52f,.14f,.52f),bronze);
                        Tile(edge+Vector3.up*1.68f,Vector3.one*.37f,Ice,45);
                    }
                }
            }
            chart.Apply();
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
            {
                var center=new Vector3(i*24,.025f,j*18);
                Color accent = i==0 && j==0 ? Gold : bronze;
                for(int a=0;a<24;a++)
                {
                    var dir=Turn(Vector3.forward,a*15);
                    Tile(center+dir*2.35f,new Vector3(.58f,.027f,.055f),accent,a*15);
                    if(a%2==0) Tile(center+dir*1.29f,new Vector3(.13f,.025f,a%4==0?1.25f:.76f),bronze,a*15);
                }
                Tile(center,new Vector3(.81f,.025f,.81f),accent,45);
            }
            Tile(new Vector3(0,.04f,-5.8f),new Vector3(1.24f,.05f,1.24f),Gold,45);
            Tile(new Vector3(0,.08f,-5.8f),new Vector3(.87f,.05f,.87f),dark,45);
            Tile(new Vector3(0,.12f,-5.8f),new Vector3(.42f,.05f,.42f),Ice,45);
        }

        // One reverse breadth-first search per player cell, shared by the whole group.
        public void RouteTo(Vector3 player)
        {
            int id = Cell(player);
            if (id==target || id<0 || id>=cells.Length || cells[id]<=0) return;
            target=id;
            System.Array.Fill(next,-1);
            next[id]=id;
            queue[0]=id;
            Connected=1;
            for(int i=0;i<Connected;i++)
                foreach(int d in directions)
                {
                    int n=queue[i]+d;
                    if (cells[n]<=0 || next[n]>=0) continue;
                    next[n]=queue[i];
                    queue[Connected++]=n;
                }
        }

        public Vector3 Guide(Vector3 from, Vector3 fallback)
        {
            int id=Cell(from);
            if (id<0 || id>=next.Length || next[id]<0 || id==target) return fallback;
            return Flat(World(next[id])-from).normalized;
        }

        public void Dispose()
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
            Object.Destroy(chart);
        }
    }
}
