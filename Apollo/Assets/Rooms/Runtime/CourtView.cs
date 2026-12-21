using Apollo.Combat;
using UnityEngine;
using static Apollo.Combat.Blocks;

namespace Apollo.Rooms
{
    public sealed class CourtView : MonoBehaviour
    {
        CombatRoom room;
        Transform court, bars, path;
        Vector3 cameraHome;
        Vector3 follow;
        bool sanctuary;
        public bool Locked => bars && bars.gameObject.activeSelf;

        public void Prepare(CombatRoom combat, bool boss)
        {
            room = combat;
            if (court)
            {
                court.gameObject.SetActive(false);
                Destroy(court.gameObject);
            }
            var cam = room.view;
            sanctuary = boss;
            cam.orthographic = true;
            cam.transform.rotation = Quaternion.Euler(30, -45, 0);
            cameraHome = Vector3.up * (boss ? 1.28f : .92f) - cam.transform.forward * 30;
            follow = Vector3.zero;
            cam.transform.position = cameraHome;
            room.AppliedKick = Vector3.zero;
            court = Group(transform, boss ? "Tide sanctum" : "Sun court", Vector3.zero);
            bars = path = null;
            BuildIsland(boss);
            if (!boss) BuildGate();
        }

        void LateUpdate()
        {
            if (!room) return;
            var cam = room.view;
            // Leave the far corners and attack warnings within the HUD's safe area.
            cam.orthographicSize = Mathf.Max(sanctuary ? 9.35f : 8.65f, 14.4f / cam.aspect);
            var player = room.Player.transform.position;
            var right = cam.transform.right;
            var up = cam.transform.up;
            var target = right * Mathf.Clamp(Vector3.Dot(player,right)*.20f,-1.1f,1.1f)
                       + up * Mathf.Clamp(Vector3.Dot(player,up)*.15f,-.38f,.38f);
            follow = Vector3.Lerp(follow,target,1-Mathf.Exp(-6*Time.deltaTime));
            room.AppliedKick = room.Finished ? Vector3.zero : room.CameraKick;
            cam.transform.position = cameraHome + follow + room.AppliedKick;
        }

        Transform Tile(Color tint, float x, float y, float z, float w, float h, float d,
                       float yaw = 0, Transform parent = null) =>
            Box(parent ? parent : court, room.stone, tint, new Vector3(x,y,z), new Vector3(w,h,d), yaw);

        void Wall(float x, float z, float w, float d, float h)
        {
            var wall = Tile(Hex("242D49"), x, h/2, z, w,h,d);
            wall.gameObject.AddComponent<BoxCollider>();
            Tile(Hex("687391"), x,h,z, w+.04f,.08f,d+.04f);
        }

        void BuildIsland(bool boss)
        {
            Color brass = Hex("BC8652"), trim = boss ? Hex("4EB8CB") : Hex("DAA45D");
            Color inlay = Hex(boss ? "305678" : "514965");
            Tile(Hex("0B2138"), 0,-1.5f,0, 90,.1f,60);
            var rng = new System.Random(boss ? 31 : 71);
            for (int i=0;i<165;i++)
            {
                float x = rng.Next(-210,211)*.1f, z = rng.Next(-125,126)*.1f;
                if (Mathf.Abs(x)<12 && Mathf.Abs(z)<8) continue;
                Tile(Hex(i%4==0 ? "23607A" : "103550"), x,-1.4f+i*.001f,z,
                    rng.Next(6,40)*.1f,.02f,i%4==0 ? .055f : .35f);
            }
            Tile(Hex("17213C"),0,-.74f,0, 23.4f,1.4f,15.4f);
            var tileA = Hex(boss ? "244766" : "404362");
            var tileB = Hex(boss ? "213F60" : "3B3F5C");
            for (int x=-5;x<=5;x++)
                for (int z=-3;z<=3;z++)
                    Tile((x+z)%2==0 ? tileA : tileB, 2*x,-.05f,2*z, 1.97f,.1f,1.97f);

            for (int i=0;i<32;i++)
            {
                float angle = i*11.25f;
                Vector3 v = Turn(Vector3.forward,angle);
                Tile(inlay, v.x*3,.009f,v.z*3, .57f,.014f,.09f,angle);
                Tile(inlay, v.x*2.15f,.01f,v.z*2.15f, .106f,.015f,i%4==0 ? 1.3f : .46f,angle);
            }
            Tile(inlay,0,.01f,0,1.65f,.012f,1.65f,45);
            Tile(tileB,0,.021f,0,1.25f,.012f,1.25f,45);
            Tile(inlay,0,.03f,0,.7f,.012f,.7f,45);
            Wall(0,-7.25f,22,.5f,.36f);
            if (boss) Wall(0,7.25f,22,.5f,.86f);
            foreach (int side in new[]{-1,1})
            {
                Wall(11.25f*side,0,.5f,15,side>0 ? .36f : 1);
                if (!boss) Wall(6.35f*side,7.25f,9.3f,.5f,1);
                Tile(trim,side*10.72f,.012f,0,.055f,.018f,13.5f);
                Tile(trim,0,.012f,side*6.72f,21.5f,.018f,.055f);
                for (int j=-2;j<=2;j++)
                {
                    float x=side*11.55f, z=j*3.5f;
                    bool front = side>0 || j==-2;
                    float h=front ? .38f : j%2==0 ? 2.4f : 1.6f;
                    Tile(Hex("182640"),x,front ? -.75f : -.4f,z,1.6f,2,1.6f);
                    Tile(Hex("606485"),x,h*.5f,z,1,h,1);
                    Tile(brass,x,h,z,1.27f,.16f,1.27f);
                    Tile(trim,x,h+(front ? .13f : .37f),z,.48f,front ? .1f : .58f,.48f,45);
                }
                if (!boss)
                {
                    Wall(side*7,-1,1.6f,1.6f,1.15f);
                    Tile(brass,side*7,1.22f,-1,1.22f,.08f,1.22f);
                    Tile(tileB,side*7,1.28f,-1,.66f,.08f,.66f,45);
                }
            }
        }

        void BuildGate()
        {
            bars = Group(court, "Sealed gate", Vector3.zero);
            path = Group(court, "Passage", Vector3.zero);
            foreach (int s in new[]{-1,1})
            {
                Tile(Hex("192643"),s*2,1.2f,7.18f,.78f,2.4f,.76f);
                Tile(Gold,s*2,2.42f,7.18f,1,.14f,1);
                for (int i=0;i<3;i++)
                    Tile(Ice,s*.26f,.064f,5+i*.6f,.7f,.05f,.12f,35*s,path);
            }
            Tile(Hex("30243F"),0,1,6.94f,3.36f,2,.36f,0,bars)
                .gameObject.AddComponent<BoxCollider>();
            for(int i=-3;i<=3;i++)
                Tile(Rose,i*.46f,1,6.72f,.08f,1.9f,.05f,0,bars);
            Tile(Gold,0,1,6.64f,.55f,.55f,.12f,45,bars).localRotation=Quaternion.Euler(0,0,45);
            Tile(Ice,0,.04f,6.82f,3.36f,.06f,.22f,0,path);
            path.gameObject.SetActive(false);
        }

        public void OpenGate()
        {
            bars.gameObject.SetActive(false);
            path.gameObject.SetActive(true);
        }
    }
}
