using UnityEngine;

namespace Apollo.Combat
{
    // A shared cube mesh and material. No colliders on cosmetic pieces.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Blocks
    {
        static Mesh cube;
        static MaterialPropertyBlock Tint;
        public static readonly Color Gold = Hex("FFCC63"), Ice = Hex("59EBEB"),
            Rose = Hex("FF5368"), White = Hex("FFF4D4"), Purple = Hex("BE8AFF");
        public static Color Hex(string rgb)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out Color c);
            return c;
        }

        public static Transform Group(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static Transform Box(Transform parent, Material mat, Color color, Vector3 pos,
                                    Vector3 size, float yaw = 0, string name = "Block")
        {
            if (!cube) cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var t = Group(parent, name, pos);
            t.localScale = size;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = cube;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            Paint(t, color);
            return t;
        }

        public static void Paint(Transform t, Color color)
        {
            Tint ??= new MaterialPropertyBlock();
            Tint.SetColor("_Color", color);
            t.GetComponent<Renderer>().SetPropertyBlock(Tint);
        }

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        public static Vector3 Turn(Vector3 v, float degrees) => Quaternion.Euler(0, degrees, 0) * v;
    }
}
