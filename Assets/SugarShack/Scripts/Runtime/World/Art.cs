using System.Collections.Generic;
using UnityEngine;

namespace SugarShack
{
    /// <summary>
    /// 8-bit palette (PICO-8 style, 16 colors). Every object uses one of these, and
    /// the screen image is snapped back to them after lighting (see PixelRenderer).
    /// </summary>
    public static class Palette
    {
        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);

        public static readonly Color Black = C(0, 0, 0);
        public static readonly Color DarkBlue = C(29, 43, 83);
        public static readonly Color DarkPurple = C(126, 37, 83);
        public static readonly Color DarkGreen = C(0, 135, 81);
        public static readonly Color Brown = C(171, 82, 54);
        public static readonly Color DarkGrey = C(95, 87, 79);
        public static readonly Color LightGrey = C(194, 195, 199);
        public static readonly Color White = C(255, 241, 232);
        public static readonly Color Red = C(255, 0, 77);
        public static readonly Color Orange = C(255, 163, 0);
        public static readonly Color Yellow = C(255, 236, 39);
        public static readonly Color Green = C(0, 228, 54);
        public static readonly Color Blue = C(41, 173, 255);
        public static readonly Color Lavender = C(131, 118, 156);
        public static readonly Color Pink = C(255, 119, 168);
        public static readonly Color Peach = C(255, 204, 170);

        // What each thing in the world is painted with.
        public static readonly Color Sky = Blue;
        public static readonly Color Snow = White;
        public static readonly Color Bark = DarkGrey;
        public static readonly Color[] Canopy = { Red, Orange, DarkPurple };
        public static readonly Color Pine = DarkGreen;
        public static readonly Color Metal = LightGrey;
        public static readonly Color Sap = Peach;
        public static readonly Color Syrup = Orange;
        public static readonly Color ShackWall = Red;
        public static readonly Color Roof = DarkBlue;
        public static readonly Color Wood = Brown;
        public static readonly Color Fire = Orange;
        public static readonly Color Steam = White;
        public static readonly Color Focus = Yellow;
        public static readonly Color Awning = Red;
        public static readonly Color Interior = Black;
        public static readonly Color InteriorWall = Brown;
        public static readonly Color Floorboards = DarkGrey;
        public static readonly Color Road = DarkGrey;
        public static readonly Color SignBoard = Peach;
        public static readonly Color Stone = LightGrey;
        public static readonly Color Iron = DarkBlue;
        public static readonly Color Brick = Brown;
        public static readonly Color BoilingSap = Yellow;
        public static readonly Color SapFoam = White;
        public static readonly Color Skin = Peach;
        public static readonly Color[] Coats = { Blue, Red, Green };
    }

    /// <summary>
    /// Colored materials cloned from Unity's default material, so they work in the
    /// built-in pipeline and URP and survive shader stripping in builds.
    /// </summary>
    public static class MaterialFactory
    {
        static Material baseMaterial;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        public static Material Get(Color color)
        {
            if (cache.TryGetValue(color, out var m)) return m;
            if (baseMaterial == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseMaterial = probe.GetComponent<Renderer>().sharedMaterial;
                Object.Destroy(probe);
            }
            m = new Material(baseMaterial) { color = color };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            cache[color] = m;
            return m;
        }

        public static void Paint(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = Get(color);
        }
    }

    /// <summary>Small helpers for building flat-shaded low-poly shapes in code.</summary>
    public static class Shapes
    {
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 scale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MaterialFactory.Paint(go, color);
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.Destroy(c);
            }
            return go;
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get(color);
            return go;
        }

        static Mesh cone, blob, prism;

        /// <summary>Low-poly cone, base radius 0.5 at y=0, tip at y=1.</summary>
        public static Mesh Cone => cone != null ? cone : (cone = BuildCone(7));

        /// <summary>Faceted sphere of radius 0.5, for tree canopies and steam puffs.</summary>
        public static Mesh Blob => blob != null ? blob : (blob = BuildBlob(6, 4));

        /// <summary>Triangular prism for roofs: width 1 (x), height 1 (y), depth 1 (z), base at y=0.</summary>
        public static Mesh Prism => prism != null ? prism : (prism = BuildPrism());

        static Mesh BuildCone(int sides)
        {
            var verts = new List<Vector3>();
            var tip = new Vector3(0, 1, 0);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                verts.Add(p0); verts.Add(tip); verts.Add(p1);           // side
                verts.Add(p1); verts.Add(Vector3.zero); verts.Add(p0);  // base
            }
            return Flat(verts, "LowPolyCone");
        }

        static Mesh BuildBlob(int lon, int lat)
        {
            var verts = new List<Vector3>();
            Vector3 P(int i, int j)
            {
                float u = i * Mathf.PI * 2 / lon;
                float v = j * Mathf.PI / lat;
                return new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)) * 0.5f;
            }
            for (int j = 0; j < lat; j++)
            {
                for (int i = 0; i < lon; i++)
                {
                    var a = P(i, j); var b = P(i + 1, j); var c = P(i + 1, j + 1); var d = P(i, j + 1);
                    if (j != 0) { verts.Add(a); verts.Add(b); verts.Add(d); }
                    if (j != lat - 1) { verts.Add(b); verts.Add(c); verts.Add(d); }
                }
            }
            return Flat(verts, "LowPolyBlob");
        }

        static Mesh BuildPrism()
        {
            var l0 = new Vector3(-0.5f, 0, -0.5f); var r0 = new Vector3(0.5f, 0, -0.5f); var t0 = new Vector3(0, 1, -0.5f);
            var l1 = new Vector3(-0.5f, 0, 0.5f); var r1 = new Vector3(0.5f, 0, 0.5f); var t1 = new Vector3(0, 1, 0.5f);
            var verts = new List<Vector3>
            {
                l0, t0, r0,           // front gable
                r1, t1, l1,           // back gable
                l0, l1, t1, l0, t1, t0, // left slope
                r0, t0, t1, r0, t1, r1, // right slope
                l0, r0, r1, l0, r1, l1, // floor
            };
            return Flat(verts, "LowPolyPrism");
        }

        /// <summary>Unshared vertices per triangle give the faceted, flat-shaded look.</summary>
        static Mesh Flat(List<Vector3> verts, string name)
        {
            var tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
