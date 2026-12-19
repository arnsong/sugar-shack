using SugarShack.Core;
using UnityEngine;

namespace SugarShack
{
    /// <summary>Anything in the world the player can click, tap, or select with a gamepad.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        float punch;

        public abstract void Interact(GameManager gm);

        /// <summary>Short hint shown when this object has gamepad focus.</summary>
        public abstract string Prompt(GameState s);

        /// <summary>Where floating text appears.</summary>
        public virtual Vector3 PopupPoint => transform.position + Vector3.up * 2.5f;

        /// <summary>Diameter of the focus ring drawn under this object.</summary>
        public virtual float FocusSize => 2f;

        public void Punch() => punch = 1f;

        protected virtual void LateUpdate()
        {
            if (punch <= 0) return;
            punch = Mathf.Max(0, punch - Time.deltaTime * 5f);
            float s = 1f + Mathf.Sin(punch * Mathf.PI) * 0.08f;
            transform.localScale = Vector3.one * s;
        }
    }

    // ---- Woodlot ------------------------------------------------------------

    public class MapleTree : Interactable
    {
        public int index;
        GameObject bucket;
        Transform sapLevel;

        public void Build(int treeIndex, System.Random rng)
        {
            index = treeIndex;
            float height = 1.6f + (float)rng.NextDouble() * 0.6f;
            Shapes.Primitive(PrimitiveType.Cylinder, "Trunk", transform, new Vector3(0, height * 0.5f, 0),
                new Vector3(0.35f, height * 0.5f, 0.35f), Palette.Bark);
            var canopyColor = Palette.Canopy[rng.Next(Palette.Canopy.Length)];
            float c = 1.8f + (float)rng.NextDouble() * 0.5f;
            Shapes.MeshObject("Canopy", transform, Shapes.Blob, new Vector3(0, height + c * 0.35f, 0), new Vector3(c, c * 0.9f, c), canopyColor);
            Shapes.MeshObject("Canopy2", transform, Shapes.Blob, new Vector3(0.35f, height + c * 0.15f, 0.2f), Vector3.one * c * 0.6f, canopyColor);

            // Hang the bucket on the side of the trunk that faces the isometric camera.
            bucket = new GameObject("Bucket");
            bucket.transform.SetParent(transform, false);
            bucket.transform.localPosition = new Vector3(-0.23f, 0.75f, -0.23f);
            bucket.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            Shapes.Primitive(PrimitiveType.Cylinder, "Pail", bucket.transform, Vector3.zero, new Vector3(0.3f, 0.17f, 0.3f), Palette.Metal);
            Shapes.Primitive(PrimitiveType.Cube, "Lid", bucket.transform, new Vector3(0, 0.2f, 0.02f), new Vector3(0.34f, 0.03f, 0.3f), Palette.Metal)
                .transform.localRotation = Quaternion.Euler(-20, 0, 0);
            sapLevel = Shapes.Primitive(PrimitiveType.Cylinder, "Sap", bucket.transform, Vector3.zero, new Vector3(0.31f, 0.02f, 0.31f), Palette.Sap).transform;

            var col = gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, height * 0.75f, 0);
            col.height = height * 1.6f;
            col.radius = 0.9f;
        }

        public void Refresh(TreeState t)
        {
            bucket.SetActive(t.tapped);
            if (!t.tapped) return;
            float f = (float)(t.bucketSap / GameBalance.BucketCapacityLiters);
            sapLevel.localPosition = new Vector3(0, -0.15f + 0.32f * f, 0);
            sapLevel.gameObject.SetActive(f > 0.01f);
        }

        public override void Interact(GameManager gm) => gm.OnTreeClicked(this);

        public override string Prompt(GameState s)
        {
            var t = s.trees[index];
            if (!t.tapped) return s.spareTaps > 0 ? "Tap this maple" : "Buy a spile and bucket to tap this maple";
            return $"Collect sap ({t.bucketSap:0.0} L)";
        }
    }

    /// <summary>A wooden sign that walks the player to another screen.</summary>
    public class Signpost : Interactable
    {
        public Area target;
        public string label;

        public void Build(Area to, string text)
        {
            target = to;
            label = text;
            Shapes.Primitive(PrimitiveType.Cube, "Post", transform, new Vector3(0, 0.8f, 0), new Vector3(0.15f, 1.6f, 0.15f), Palette.Wood);
            var board = Shapes.Primitive(PrimitiveType.Cube, "Board", transform, new Vector3(0, 1.45f, 0), new Vector3(1.9f, 0.5f, 0.08f), Palette.SignBoard);
            board.transform.localRotation = Quaternion.Euler(0, 45f, 0);

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(transform, false);
            textGo.transform.localPosition = new Vector3(-0.04f, 1.45f, -0.04f);
            textGo.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            var tm = textGo.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            textGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.05f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = Palette.Bark;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.1f, 0);
            col.size = new Vector3(1.6f, 2.2f, 1.6f);
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 2.2f;

        public override void Interact(GameManager gm) => gm.GoTo(target);

        public override string Prompt(GameState s) => $"Walk to the {label.ToLowerInvariant()}";
    }

    // ---- Sugarhouse -----------------------------------------------------------

    /// <summary>The sugarhouse seen from outside. Clicking it goes inside.</summary>
    public class SugarShackBuilding : Interactable
    {
        Transform window;
        Steam steam;

        public void Build()
        {
            Shapes.Primitive(PrimitiveType.Cube, "Walls", transform, new Vector3(0, 1.1f, 0), new Vector3(3.2f, 2.2f, 2.6f), Palette.ShackWall);
            Shapes.MeshObject("Roof", transform, Shapes.Prism, new Vector3(0, 2.2f, 0), new Vector3(3.8f, 1.3f, 3.0f), Palette.Roof);
            Shapes.Primitive(PrimitiveType.Cube, "Cupola", transform, new Vector3(0, 3.6f, 0), new Vector3(0.9f, 0.6f, 0.9f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "Door", transform, new Vector3(-0.6f, 0.8f, -1.31f), new Vector3(0.8f, 1.6f, 0.05f), Palette.Wood);
            window = Shapes.Primitive(PrimitiveType.Cube, "Window", transform, new Vector3(0.7f, 1.3f, -1.31f), new Vector3(0.7f, 0.6f, 0.05f), Palette.Fire).transform;
            Shapes.Primitive(PrimitiveType.Cube, "Woodpile", transform, new Vector3(-2.1f, 0.35f, -0.2f), new Vector3(0.7f, 0.7f, 1.8f), Palette.Wood);

            var steamGo = new GameObject("Steam");
            steamGo.transform.SetParent(transform, false);
            steamGo.transform.localPosition = new Vector3(0, 4.0f, 0);
            steam = steamGo.AddComponent<Steam>();

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.7f, 0);
            col.size = new Vector3(3.8f, 3.6f, 3.0f);
        }

        public void Refresh(GameState s)
        {
            bool boiling = s.tankSap > 0.001;
            steam.Intensity = boiling ? (s.stokeTimer > 0 ? 1f : 0.5f) : 0f;
            window.gameObject.SetActive(boiling);
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 4.5f;
        public override float FocusSize => 4.6f;

        public override void Interact(GameManager gm) => gm.GoTo(Area.SugarhouseInside);

        public override string Prompt(GameState s) => "Go inside the sugarhouse";
    }

    /// <summary>The door inside the sugarhouse, back out to the yard.</summary>
    public class ExitDoor : Interactable
    {
        public void Build()
        {
            Shapes.Primitive(PrimitiveType.Cube, "Door", transform, new Vector3(0, 1.0f, 0), new Vector3(1.0f, 2.0f, 0.08f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "Handle", transform, new Vector3(0.35f, 1.0f, -0.06f), new Vector3(0.08f, 0.08f, 0.06f), Palette.Metal);
            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1f, -0.3f);
            col.size = new Vector3(1.2f, 2.2f, 0.8f);
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 2.5f;
        public override float FocusSize => 1.6f;

        public override void Interact(GameManager gm) => gm.GoTo(Area.SugarhouseOutside);

        public override string Prompt(GameState s) => "Step outside";
    }

    /// <summary>
    /// The boiling rig. Shows a different setup for each boiler tier: a kettle over a
    /// fire, a flat pan on a block arch, then a wood-fired evaporator with a stack.
    /// Clicking it stokes the fire.
    /// </summary>
    public class BoilingArch : Interactable
    {
        class Tier
        {
            public GameObject root;
            public Transform glow;
            public Transform surface;
            public Steam steam;
            public Vector3 glowScale;
        }

        Tier[] tiers;
        Light fireLight;
        Transform[] bubbles;
        int shownTier = -1;

        public void Build()
        {
            tiers = new[] { BuildKettle(), BuildFlatPan(), BuildEvaporator() };

            fireLight = new GameObject("Fire Light").AddComponent<Light>();
            fireLight.transform.SetParent(transform, false);
            fireLight.type = LightType.Point;
            fireLight.color = Palette.Fire;
            fireLight.range = 5f;

            bubbles = new Transform[8];
            for (int i = 0; i < bubbles.Length; i++)
                bubbles[i] = Shapes.MeshObject("Bubble", transform, Shapes.Blob, Vector3.zero, Vector3.zero, Palette.SapFoam).transform;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1f, 0);
            col.size = new Vector3(4.6f, 2.4f, 1.8f);
        }

        Tier NewTier(string name)
        {
            var t = new Tier { root = new GameObject(name) };
            t.root.transform.SetParent(transform, false);
            var steamGo = new GameObject("Steam");
            steamGo.transform.SetParent(t.root.transform, false);
            t.steam = steamGo.AddComponent<Steam>();
            return t;
        }

        Tier BuildKettle()
        {
            var t = NewTier("Kettle");
            var r = t.root.transform;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Shapes.MeshObject("Stone", r, Shapes.Blob, new Vector3(Mathf.Cos(a) * 0.75f, 0.12f, Mathf.Sin(a) * 0.75f), new Vector3(0.4f, 0.28f, 0.4f), Palette.Stone);
            }
            Shapes.Primitive(PrimitiveType.Cube, "Tripod", r, new Vector3(0, 1.4f, 0), new Vector3(1.4f, 0.06f, 0.06f), Palette.Iron);
            Shapes.Primitive(PrimitiveType.Cylinder, "Kettle", r, new Vector3(0, 0.75f, 0), new Vector3(0.8f, 0.3f, 0.8f), Palette.Iron);
            t.surface = Shapes.Primitive(PrimitiveType.Cylinder, "Sap", r, new Vector3(0, 1.06f, 0), new Vector3(0.7f, 0.02f, 0.7f), Palette.BoilingSap).transform;
            t.glowScale = new Vector3(0.6f, 0.25f, 0.6f);
            t.glow = Shapes.Primitive(PrimitiveType.Cube, "Fire", r, new Vector3(0, 0.15f, 0), t.glowScale, Palette.Fire).transform;
            t.steam.transform.localPosition = new Vector3(0, 1.1f, 0);
            return t;
        }

        Tier BuildFlatPan()
        {
            var t = NewTier("Flat Pan");
            var r = t.root.transform;
            Shapes.Primitive(PrimitiveType.Cube, "Block Arch", r, new Vector3(0, 0.45f, 0), new Vector3(2.6f, 0.9f, 1.2f), Palette.Stone);
            Shapes.Primitive(PrimitiveType.Cube, "Pan", r, new Vector3(0, 0.98f, 0), new Vector3(2.4f, 0.16f, 1.0f), Palette.Metal);
            t.surface = Shapes.Primitive(PrimitiveType.Cube, "Sap", r, new Vector3(0, 1.075f, 0), new Vector3(2.25f, 0.02f, 0.85f), Palette.BoilingSap).transform;
            t.glowScale = new Vector3(0.05f, 0.4f, 0.6f);
            t.glow = Shapes.Primitive(PrimitiveType.Cube, "Firebox Door", r, new Vector3(-1.31f, 0.35f, 0), t.glowScale, Palette.Fire).transform;
            t.steam.transform.localPosition = new Vector3(0, 1.1f, 0);
            return t;
        }

        Tier BuildEvaporator()
        {
            var t = NewTier("Evaporator");
            var r = t.root.transform;
            Shapes.Primitive(PrimitiveType.Cube, "Arch", r, new Vector3(0, 0.5f, 0), new Vector3(4.2f, 1.0f, 1.4f), Palette.Brick);
            Shapes.Primitive(PrimitiveType.Cube, "Back Pan", r, new Vector3(0.9f, 1.1f, 0), new Vector3(2.2f, 0.2f, 1.25f), Palette.Metal);
            Shapes.Primitive(PrimitiveType.Cube, "Front Pan", r, new Vector3(-1.1f, 1.1f, 0), new Vector3(1.7f, 0.2f, 1.25f), Palette.Metal);
            t.surface = Shapes.Primitive(PrimitiveType.Cube, "Sap", r, new Vector3(0, 1.215f, 0), new Vector3(3.8f, 0.02f, 1.1f), Palette.BoilingSap).transform;
            Shapes.Primitive(PrimitiveType.Cube, "Hood", r, new Vector3(0.9f, 2.0f, 0), new Vector3(2.2f, 0.12f, 1.3f), Palette.Metal);
            Shapes.Primitive(PrimitiveType.Cylinder, "Stack", r, new Vector3(2.4f, 2.4f, 0), new Vector3(0.35f, 2.4f, 0.35f), Palette.Iron);
            t.glowScale = new Vector3(0.05f, 0.45f, 0.8f);
            t.glow = Shapes.Primitive(PrimitiveType.Cube, "Firebox Doors", r, new Vector3(-2.11f, 0.45f, 0), t.glowScale, Palette.Fire).transform;
            t.steam.transform.localPosition = new Vector3(0.9f, 2.1f, 0);
            return t;
        }

        public void Refresh(GameState s)
        {
            int tier = Mathf.Clamp(s.boilerTier, 0, tiers.Length - 1);
            if (tier != shownTier)
            {
                for (int i = 0; i < tiers.Length; i++) tiers[i].root.SetActive(i == tier);
                shownTier = tier;
            }

            var t = tiers[tier];
            bool boiling = s.tankSap > 0.001;
            bool stoked = s.stokeTimer > 0;
            t.steam.Intensity = boiling ? (stoked ? 1f : 0.5f) : 0f;
            t.surface.gameObject.SetActive(boiling);

            float flicker = 1f + Mathf.Sin(Time.time * (stoked ? 18f : 7f)) * (stoked ? 0.25f : 0.12f);
            t.glow.localScale = Vector3.Scale(t.glowScale, new Vector3(1f, boiling ? flicker : 0.7f, 1f));
            fireLight.transform.position = t.glow.position + Vector3.up * 0.3f;
            fireLight.intensity = boiling ? (stoked ? 2.2f : 1.3f) * flicker : 0.6f;

            // Bubbles pop on the sap surface while it boils, faster when stoked.
            var surf = t.surface;
            for (int i = 0; i < bubbles.Length; i++)
            {
                if (!boiling) { bubbles[i].localScale = Vector3.zero; continue; }
                float speed = stoked ? 3f : 1.6f;
                float phase = Mathf.Repeat(Time.time * speed + i * 0.37f, 1f);
                float u = Mathf.Repeat(i * 0.618f + Mathf.Floor(Time.time * speed + i * 0.37f) * 0.31f, 1f) - 0.5f;
                float v = Mathf.Repeat(i * 0.414f + Mathf.Floor(Time.time * speed + i * 0.37f) * 0.17f, 1f) - 0.5f;
                var local = surf.localPosition + new Vector3(u * surf.localScale.x * 0.9f, 0.02f, v * surf.localScale.z * 0.9f);
                bubbles[i].position = surf.parent.TransformPoint(local);
                bubbles[i].localScale = Vector3.one * Mathf.Sin(phase * Mathf.PI) * 0.16f;
            }
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 3f;
        public override float FocusSize => 4.4f;

        public override void Interact(GameManager gm) => gm.OnStoke(this);

        public override string Prompt(GameState s) =>
            s.tankSap > 0.001 ? "Stoke the fire to boil faster" : "No sap to boil. Collect some in the woodlot";
    }

    public class SapTank : MonoBehaviour
    {
        Transform level;

        public void Build()
        {
            Shapes.Primitive(PrimitiveType.Cylinder, "Tank", transform, new Vector3(0, 0.8f, 0), new Vector3(1.3f, 0.8f, 1.3f), Palette.Metal);
            level = Shapes.Primitive(PrimitiveType.Cylinder, "Level", transform, new Vector3(-0.44f, 0, -0.44f), new Vector3(0.25f, 0.01f, 0.1f), Palette.Sap).transform;
            level.localRotation = Quaternion.Euler(0, 45f, 0); // face the isometric camera
        }

        public void Refresh(GameState s)
        {
            float f = Mathf.Clamp01((float)(s.tankSap / s.TankCapacity));
            level.localScale = new Vector3(0.25f, Mathf.Max(0.01f, 0.78f * f), 0.1f);
            level.localPosition = new Vector3(-0.44f, 0.02f + 0.78f * f, -0.44f);
        }
    }

    /// <summary>Finished jars waiting inside the sugarhouse.</summary>
    public class JarShelf : MonoBehaviour
    {
        const int Shown = 15;
        readonly GameObject[] jars = new GameObject[Shown];

        public void Build()
        {
            for (int s = 0; s < 3; s++)
                Shapes.Primitive(PrimitiveType.Cube, "Shelf", transform, new Vector3(0, 0.5f + s * 0.7f, 0), new Vector3(0.5f, 0.06f, 2.2f), Palette.Wood);
            for (int i = 0; i < Shown; i++)
            {
                int shelf = i / 5, slot = i % 5;
                jars[i] = Shapes.Primitive(PrimitiveType.Cylinder, "Jar", transform,
                    new Vector3(0, 0.66f + shelf * 0.7f, -0.8f + slot * 0.4f), new Vector3(0.22f, 0.12f, 0.22f), Palette.Syrup);
            }
        }

        public void Refresh(GameState s)
        {
            int n = Mathf.Min(Shown, s.Jars);
            for (int i = 0; i < Shown; i++) jars[i].SetActive(i < n);
        }
    }

    // ---- Farm stand -------------------------------------------------------------

    public class FarmStand : Interactable
    {
        const int MaxShownJars = 12;
        const int MaxCustomers = 3;
        readonly GameObject[] jars = new GameObject[MaxShownJars];
        readonly Transform[] customers = new Transform[MaxCustomers];

        public void Build()
        {
            Shapes.Primitive(PrimitiveType.Cube, "Counter", transform, new Vector3(0, 0.5f, 0), new Vector3(2.4f, 1.0f, 1.0f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "PostL", transform, new Vector3(-1.1f, 1.3f, 0.4f), new Vector3(0.1f, 2.6f, 0.1f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "PostR", transform, new Vector3(1.1f, 1.3f, 0.4f), new Vector3(0.1f, 2.6f, 0.1f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "Awning", transform, new Vector3(0, 2.55f, 0.1f), new Vector3(2.7f, 0.08f, 1.4f), Palette.Awning)
                .transform.localRotation = Quaternion.Euler(-12, 0, 0);
            Shapes.Primitive(PrimitiveType.Cube, "Price Board", transform, new Vector3(1.6f, 0.6f, -0.3f), new Vector3(0.7f, 0.9f, 0.06f), Palette.SignBoard)
                .transform.localRotation = Quaternion.Euler(-10, 20, 0);
            for (int i = 0; i < MaxShownJars; i++)
            {
                float x = -0.95f + (i % 6) * 0.38f;
                float z = i < 6 ? -0.2f : 0.2f;
                jars[i] = Shapes.Primitive(PrimitiveType.Cylinder, "Jar", transform, new Vector3(x, 1.12f, z), new Vector3(0.22f, 0.12f, 0.22f), Palette.Syrup);
            }

            // Simple placeholder customers who line up when there's syrup to buy.
            for (int i = 0; i < MaxCustomers; i++)
            {
                var c = new GameObject("Customer").transform;
                c.SetParent(transform, false);
                c.localPosition = new Vector3(-0.3f - i * 0.9f, 0, -1.5f - i * 0.5f);
                var coat = Palette.Coats[i % Palette.Coats.Length];
                Shapes.Primitive(PrimitiveType.Capsule, "Body", c, new Vector3(0, 0.7f, 0), new Vector3(0.5f, 0.7f, 0.5f), coat);
                Shapes.Primitive(PrimitiveType.Sphere, "Head", c, new Vector3(0, 1.55f, 0), Vector3.one * 0.38f, Palette.Skin);
                Shapes.Primitive(PrimitiveType.Cylinder, "Hat", c, new Vector3(0, 1.78f, 0), new Vector3(0.36f, 0.08f, 0.36f), coat * 0.7f);
                customers[i] = c;
            }

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.3f, 0);
            col.size = new Vector3(2.8f, 2.6f, 1.6f);
        }

        public void Refresh(GameState s)
        {
            int shown = Mathf.Min(MaxShownJars, s.Jars);
            for (int i = 0; i < MaxShownJars; i++) jars[i].SetActive(i < shown);

            int waiting = Mathf.Min(MaxCustomers, s.Jars);
            for (int i = 0; i < MaxCustomers; i++)
            {
                customers[i].gameObject.SetActive(i < waiting);
                if (i < waiting)
                {
                    var p = customers[i].localPosition;
                    customers[i].localPosition = new Vector3(p.x, Mathf.Abs(Mathf.Sin(Time.time * 2f + i)) * 0.05f, p.z);
                }
            }
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 3.2f;
        public override float FocusSize => 3.6f;

        public override void Interact(GameManager gm) => gm.OnStandClicked(this);

        public override string Prompt(GameState s) =>
            s.Jars > 0 ? $"Sell a jar for {GameBalance.JarPrice:0} coins" : "No jars yet. Boil sap in the sugarhouse";
    }

    /// <summary>Cheap steam: a few faceted puffs that rise and fade.</summary>
    public class Steam : MonoBehaviour
    {
        public float Intensity;
        const int Count = 6;
        readonly Transform[] puffs = new Transform[Count];
        readonly float[] age = new float[Count];

        void Awake()
        {
            for (int i = 0; i < Count; i++)
            {
                puffs[i] = Shapes.MeshObject("Puff", transform, Shapes.Blob, Vector3.zero, Vector3.zero, Palette.Steam).transform;
                age[i] = i / (float)Count;
            }
        }

        void Update()
        {
            for (int i = 0; i < Count; i++)
            {
                age[i] += Time.deltaTime * (0.25f + Intensity * 0.35f);
                if (age[i] > 1f) age[i] -= 1f;
                float a = age[i];
                float size = Intensity <= 0 ? 0 : Mathf.Sin(a * Mathf.PI) * (0.6f + Intensity * 0.6f);
                puffs[i].localPosition = new Vector3(Mathf.Sin(a * 6f + i) * 0.3f, a * 2.5f, 0);
                puffs[i].localScale = Vector3.one * size;
            }
        }
    }
}
