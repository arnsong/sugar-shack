using System.Collections.Generic;
using UnityEngine;

namespace SugarShack
{
    /// <summary>Placeholder palette for the low-poly look. Swap for real art later.</summary>
    public static class Palette
    {
        public static readonly Color Sky = new Color(0.78f, 0.86f, 0.93f);
        public static readonly Color Snow = new Color(0.93f, 0.95f, 0.98f);
        public static readonly Color Bark = new Color(0.36f, 0.27f, 0.22f);
        public static readonly Color[] Canopy =
        {
            new Color(0.66f, 0.29f, 0.24f),
            new Color(0.74f, 0.38f, 0.26f),
            new Color(0.58f, 0.26f, 0.28f),
        };
        public static readonly Color Pine = new Color(0.20f, 0.36f, 0.30f);
        public static readonly Color Metal = new Color(0.70f, 0.72f, 0.75f);
        public static readonly Color Sap = new Color(0.85f, 0.80f, 0.55f);
        public static readonly Color Syrup = new Color(0.78f, 0.45f, 0.12f);
        public static readonly Color ShackWall = new Color(0.55f, 0.24f, 0.18f);
        public static readonly Color Roof = new Color(0.30f, 0.30f, 0.33f);
        public static readonly Color Wood = new Color(0.62f, 0.46f, 0.30f);
        public static readonly Color Fire = new Color(1.00f, 0.55f, 0.15f);
        public static readonly Color Steam = new Color(1f, 1f, 1f, 0.8f);
        public static readonly Color Focus = new Color(1.00f, 0.85f, 0.35f);
        public static readonly Color Awning = new Color(0.85f, 0.30f, 0.25f);
        public static readonly Color Interior = new Color(0.14f, 0.10f, 0.09f);
        public static readonly Color InteriorWall = new Color(0.58f, 0.42f, 0.30f);
        public static readonly Color Floorboards = new Color(0.45f, 0.33f, 0.24f);
        public static readonly Color Road = new Color(0.55f, 0.52f, 0.50f);
        public static readonly Color SignBoard = new Color(0.86f, 0.74f, 0.52f);
        public static readonly Color Stone = new Color(0.55f, 0.55f, 0.57f);
        public static readonly Color Iron = new Color(0.20f, 0.20f, 0.22f);
        public static readonly Color Brick = new Color(0.60f, 0.28f, 0.22f);
        public static readonly Color BoilingSap = new Color(0.90f, 0.70f, 0.35f);
        public static readonly Color SapFoam = new Color(0.98f, 0.92f, 0.75f);
        public static readonly Color Skin = new Color(0.95f, 0.78f, 0.65f);
        public static readonly Color[] Coats =
        {
            new Color(0.25f, 0.42f, 0.65f),
            new Color(0.75f, 0.25f, 0.25f),
            new Color(0.35f, 0.55f, 0.35f),
        };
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
