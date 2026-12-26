using System.Collections.Generic;
using UnityEngine;

// Roof silhouettes. The new meshes follow their original cutaway groups. No collision
// geometry or walkable surfaces are added. Dimensions are metres in each group's space.
public sealed class EmberLandmarks : MonoBehaviour
{
    const int Patina = 0x30636B, Bronze = 0xAF7141, Gold = 0xEFB866, Glint = 0xFFDA88;
    const int Cord = 0x7D4B32, Ink = 0x263A44, Sea = 0x387477, Ivory = 0xFFF1C9;
    static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
    const float Tau = Mathf.PI * 2;

    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly List<int> triangles = new();
    readonly List<Mesh> meshes = new();
    readonly List<GameObject> parts = new();
    readonly List<MeshRenderer> originals = new();
    readonly Material[] materials = new Material[5];
    Transform balance, cloth, chime;
    Quaternion clothRest;

    public static bool Artifact(Renderer r) =>
        r.name.StartsWith("Ember · ", System.StringComparison.Ordinal);

    public void Install()
    {
        if (meshes.Count != 0) return;
        var shader = Resources.Load<Shader>("Ember/Relief");
        if (!shader) { Debug.LogWarning("Landmark shader missing"); return; }
        for (int i = 0; i < materials.Length; i++)
        {
            var mat = new Material(shader) { name = "Ember · finish " + i, color = Color.white };
            mat.SetFloat("_Kind", i);
            mat.SetFloat("_Deck",1);
            materials[i] = mat;
        }
        var court = GameObject.Find("Overway / weighhouse");
        var ward = GameObject.Find("Overway / infirmary");
        var gallery = GameObject.Find("Bell ledge");
        var house = GameObject.Find("Loft / violet");
        var roof = GameObject.Find("Loft / saffron");
        if (court) Scale(court.transform);
        if (ward) Herbarium(ward.transform);
        if (gallery) Casting(gallery.transform);
        if (house) DyeHouse(house.transform);
        if (roof) Cistern(roof.transform);
    }

    void OnDestroy()
    {
        foreach (var r in originals) if (r) r.enabled = true;
        foreach (var part in parts) if (part) Destroy(part);
        foreach (var mesh in meshes) Destroy(mesh);
        foreach (var mat in materials) if (mat) Destroy(mat);
    }

    void LateUpdate()
    {
        float t = Time.time;
        if (balance) balance.localRotation = Quaternion.AngleAxis(-5 + 2.4f * Mathf.Sin(t * 1.32f), Z);
        if (chime) chime.localRotation = Quaternion.AngleAxis(3.2f * Mathf.Sin(t * 2.2f), Z);
        if (cloth) cloth.localRotation = clothRest * Quaternion.AngleAxis(
            7 + 5 * Mathf.Sin(t * 2.4f) + 2 * Mathf.Sin(t * 3.9f), X);
    }

    Transform Bake(Transform parent, string name, int kind, Vector3 localOrigin)
    {
        var go = new GameObject("Ember · " + name);
        var tr = go.transform;
        tr.SetParent(parent, false);
        tr.localPosition = localOrigin;
        var mesh = new Mesh { name = go.name };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.UploadMeshData(true);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = materials[kind];
        meshes.Add(mesh);
        parts.Add(go);
        vertices.Clear(); colors.Clear(); triangles.Clear();
        return tr;
    }

    void Triangle(Vector3 a, Vector3 b, Vector3 c, int color)
    {
        var tint = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
        triangles.Add(vertices.Count); vertices.Add(a); colors.Add(tint);
        triangles.Add(vertices.Count); vertices.Add(b); colors.Add(tint);
        triangles.Add(vertices.Count); vertices.Add(c); colors.Add(tint);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
    {
        Triangle(a,b,c,color);
        Triangle(a,c,d,color);
    }

    static Vector3 Ray(float angle) => X * Mathf.Cos(angle) + Z * Mathf.Sin(angle);

    // A faceted frustum. Open ends are used for hollow vessels and bell lips.
    void Lathe(Vector3 a, Vector3 b, float from, float to, int tint,
               int sides = 12, bool closed = true)
    {
        var ring = Quaternion.FromToRotation(Y, b - a);
        Vector3 u = ring * X;
        for (int j = 1; j <= sides; j++)
        {
            Vector3 v = ring * Ray(j * Tau / sides);
            Quad(a + u * from, b + u * to, b + v * to, a + v * from, tint);
            if (closed)
            {
                Triangle(a, a + u * from, a + v * from, tint);
                Triangle(b, b + v * to, b + u * to, tint);
            }
            u = v;
        }
    }

    void Link(Vector3 a, Vector3 b, float radius, int tint, int sides = 6)
        => Lathe(a, b, radius, radius, tint, sides);

    void Scale(Transform court)
    {
        // Entire silhouette sits on the end cap to the left of the medical footbridge.
        Vector3 foot = new(-16.26f, 6.87f, 33.49f);
        Vector3 axle = Y * 2.5f;
        Lathe(Vector3.zero, Y * .32f, .31f, .19f, Patina);
        Link(Y * .27f, Y * .38f, .23f, Gold);
        Lathe(Y * .34f, axle + Y * .12f, .14f, .073f, Patina);
        for (int j = 0; j < 3; j++)
            Link(Y * (.41f + j * .12f), Y * (.47f + j * .12f), .151f, Bronze, 12);
        Link(axle + Z * .11f, axle - Z * .23f, .13f, Bronze, 12);
        Link(axle - Z * .225f, axle - Z * .28f, .09f, Glint);
        Lathe(axle + Y * .05f, axle + Y * .28f, .11f, .22f, Gold);
        Lathe(axle + Y * .28f, axle + Y * .57f, .22f, .014f, Glint);
        Bake(court, "counterweight", 2, foot);

        foreach (int sign in new[] { -1, 1 })
        {
            var end = X * (sign * 1.38f);
            Lathe(Vector3.zero, end, .084f, .054f, Bronze, 8);
            Link(end * .05f + Y * .24f, end, .021f, Gold);
            Link(end - Y * .085f, end + Y * .09f, .086f, Glint);
            var pan = end - Y * 1.22f;
            for (int i = 0; i < 3; i++)
                Link(end, pan + .467f * Ray(i * Tau / 3), .014f, Cord);
            Lathe(pan - Y * .16f, pan, .19f, .47f, Bronze);
            Link(pan - Y * .018f, pan + Y * .033f, .49f, Gold, 12);
            Link(pan + Y * .03f, pan + Y * .039f, .44f, Patina, 12);
            if (sign == 1)
            {
                Lathe(pan + Y * .04f, pan + Y * .27f, .2f, .11f, Ink);
                Link(pan + Y * .268f, pan + Y * .32f, .08f, Glint);
            }
        }
        balance = Bake(court, "missing measure", 2, foot + axle - Z * .15f);
    }

    void Casting(Transform gallery)
    {
        // The back wall supports a suspended trial casting above the chisels.
        Vector3 cap = new(48.62f, 7.9f, 54.15f);
        foreach (int side in new[] { -1, 1 })
        {
            var toe = X * (side * 1.19f);
            Lathe(toe - Y * .03f, toe + Y * 2.12f, .14f, .09f, Patina, 8);
            Link(toe + Y * .12f, toe + Y * .29f, .16f, Gold, 8);
            Link(toe + Y * 1.5f, toe * .58f + Y * 2, .075f, Bronze);
            Link(toe + Y * 2.05f, toe + Y * 2.23f, .12f, Gold);
        }
        Link(Y * 2.02f - X * 1.45f, Y * 2.02f + X * 1.45f, .117f, Bronze, 8);
        Link(Y * 2.09f, Y * 1.77f, .12f, Ink);
        Bake(gallery, "casting yoke", 2, cap);

        Vector3 D(float amount) => -Y * amount;
        Lathe(D(.43f), D(.087f), .49f, .18f, Bronze, 20);
        Link(D(.14f), D(.05f), .24f, Gold, 16);
        Lathe(D(1.18f), D(.42f), .61f, .48f, Patina, 20, false);
        Lathe(D(.51f), D(.39f), .53f, .49f, Gold, 20, false);
        Lathe(D(1.24f), D(1.02f), .74f, .6f, Bronze, 20, false);
        Link(D(1.32f), D(1.22f), .755f, Gold, 20);
        Link(D(1.33f), D(1.314f), .69f, Ink, 20);
        Link(D(1.57f), D(1.3f), .092f, Cord);
        Lathe(D(1.67f), D(1.51f), .178f, .09f, Gold);
        for (int i = 0; i < 20; i++)
        {
            var v = Ray(i * Tau / 20);
            Lathe(v * .564f + D(i % 2 == 0 ? .88f : .72f), v * .49f + D(.52f),
                .021f, .064f, i % 2 == 0 ? Gold : Bronze, 5);
        }
        chime = Bake(gallery, "silent bell", 2, cap + Y * 1.93f);
    }

    void ReplaceDetail(Transform group, string piece)
    {
        foreach (var r in group.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.name != piece) continue;
            originals.Add(r);
            r.enabled = false;
        }
    }

    // A folded leaf with an explicit underside, so the backlit silhouette survives
    // throughout the view transition. The midrib gives each blade two colour planes.
    void Leaf(Vector3 root, Vector3 tip, float width, int sun, int shade)
    {
        var tangent = (tip - root).normalized;
        var side = Vector3.Cross(tangent, Z).normalized * width;
        var mid = Vector3.Lerp(root, tip, .42f);
        var spine = mid - Z * (width * .48f);
        Quad(root, mid + side, tip, spine, sun);
        Quad(root, spine, tip, mid - side, shade);
        Quad(root, spine, tip, mid + side, shade);
        Quad(root, mid - side, tip, spine, shade);
    }

    void Herbarium(Transform ward)
    {
        ReplaceDetail(ward, "Herb");
        var wall = new Vector3(-.5f, 11.15f, 42.7f);
        foreach (int sign in new[] { -1, 1 })
        {
            var rack = X * (2.61f * sign);
            var ledge = rack - Z * .44f;
            Link(rack - .96f * X, rack + .96f * X, .094f, Cord);
            Link(ledge - .96f * X, ledge + .96f * X, .07f, Bronze);
            for (int r = -1; r <= 1; r++)
            {
                Link(rack + .87f * r * X, ledge + .87f * r * X, .066f, Patina);
                Link(ledge + .87f * r * X - .09f * Y, ledge + .87f * r * X + .12f * Y, .07f, Gold);
            }
            for (int j = 0; j < 5; j++)
            {
                var origin = ledge + (j - 2) * X * .381f;
                Vector3 Stem(int i) => origin + X * (.111f * Mathf.Sin(i * .8f + j) * sign)
                    - Z * (.034f * i) - Y * (i * .206f);
                int count = 5 + ((j * 2 + sign + 1) % 4);
                for (int i = 0; i < count; i++)
                {
                    var stem = Stem(i);
                    Link(i == 0 ? origin : stem, Stem(i + 1), .019f, 0x647640, 4);
                    var offset = X * ((i % 2 == 0 ? 1 : -1) * .255f) - .239f * Y - .08f * Z;
                    Leaf(stem, stem + offset, .108f, i % 3 == 0 ? 0x97B760 : 0x6AA066,
                        i % 3 == 0 ? 0x4D844F : 0x33705C);
                }
                if (j % 2 == 0)
                {
                    Vector3 flower = Stem(count);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 dir = X * Mathf.Cos(i * Tau / 5) + Y * Mathf.Sin(i * Tau / 5);
                        Leaf(flower, flower + .15f * dir - .055f * Z, .066f, Ivory, 0xDEC1B0);
                    }
                    Link(flower, flower - .083f * Z, .048f, Gold);
                }
            }
        }
        Bake(ward, "angelica drying racks", 4, wall);
    }

    void DyeHouse(Transform house)
    {
        // Replaces nine cuboid tassels at the awning's outer seam, above the dye vats.
        ReplaceDetail(house, "Tassels");
        var a = new Vector3(-5.49f, 5.35f, 10.24f);
        var b = new Vector3(-1.66f, 5.84f, 9.68f);
        Link(Vector3.zero, b - a, .06f, Bronze);
        Bake(house, "dye spindle", 2, a);

        float length = (b - a).magnitude;
        float[] falls = { .58f, .79f, 1.08f, .74f, .53f, .68f, .98f, .66f, .56f };
        for (int panel = 0; panel < falls.Length; panel++)
        {
            var tint = panel == 2 || panel == 6 ? 0xF2D691 : panel % 2 == 0 ? 0xB03539 : 0xDA503A;
            Vector3 Fold(int j, float drop)
            {
                float u = j / 4f;
                return X * ((panel + .02f + .96f * u) * length / falls.Length)
                    - Y * (falls[panel] * (drop + .12f * drop * Mathf.Sin(u * Mathf.PI)))
                    - Z * (.077f * Mathf.Sin(u * Tau + panel) * drop + .086f * drop);
            }
            void Seam(float top, float bottom, int dye)
            {
                for (int j = 0; j < 4; j++)
                {
                    var v0 = Fold(j, top); var v1 = Fold(j + 1, top);
                    var v2 = Fold(j + 1, bottom); var v3 = Fold(j, bottom);
                    Quad(v0, v1, v2, v3, dye);
                    Quad(v0, v3, v2, v1, dye);
                }
            }
            Seam(0, .77f, tint);
            Seam(.77f, .84f, Gold);
            Seam(.84f, 1, tint);
            var tip = Fold(2, 1);
            Lathe(tip - Y * .115f, tip, .039f, .017f, Bronze, 6);
        }
        cloth = Bake(house, "crimson hems", 3, a);
        clothRest = Quaternion.FromToRotation(X, (b - a).normalized);
        cloth.localRotation = clothRest;
    }

    void Cistern(Transform roof)
    {
        // Reuse the existing water and collision curb. A faceted rolled rim with
        // seven bronze stitches follows the original heptagon.
        Vector3 centre = new(21.44f, 5.33f, 14.02f);
        for (int j = 0; j < 7; j++)
        {
            Vector3 v = Ray(j * Tau / 7);
            Vector3 a = Ray((j - .5f) * Tau / 7);
            Vector3 b = Ray((j + .5f) * Tau / 7);
            Link(a * 1.25f, b * 1.25f, .064f, Bronze, 8);
            Link(a * .907f, b * .907f, .055f, Sea, 8);
            Link(v * .79f + Y * .027f, v * 1.23f + Y * .027f, .06f, Gold);
            Lathe(v * 1.22f - Y * .34f, v * 1.22f + Y * .088f, .039f, .097f, Patina, 6);
            Link(v * 1.22f + Y * .086f, v * 1.22f + Y * .122f, .064f, Glint);
        }
        // Swan-neck pipe, confined to the back half of the cistern.
        var stem = Z * .97f;
        Lathe(stem, stem + Y * .65f, .17f, .087f, Patina);
        Link(stem + Y * .12f, stem + Y * .22f, .17f, Gold, 10);
        var centreArc = stem + Y * .64f - Z * .315f;
        Vector3 Arch(int i) => centreArc + .315f *
            (Z * Mathf.Cos(i * Mathf.PI / 9) + Y * Mathf.Sin(i * Mathf.PI / 9));
        for (int j = 0; j < 9; j++) Link(Arch(j), Arch(j + 1), .096f, j == 4 ? Gold : Patina, 10);
        Lathe(Arch(9) - Y * .12f, Arch(9) + Y * .06f, .136f, .102f, Bronze);
        Link(Arch(9) - Y * .12f, Arch(9) - Y * .155f, .14f, Gold, 12);
        Bake(roof, "rain collector", 2, centre);
    }
}
