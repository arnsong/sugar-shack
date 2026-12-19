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

        /// <summary>Where floating text and the focus ring appear.</summary>
        public virtual Vector3 PopupPoint => transform.position + Vector3.up * 2.5f;

        public void Punch() => punch = 1f;

        protected virtual void LateUpdate()
        {
            if (punch <= 0) return;
            punch = Mathf.Max(0, punch - Time.deltaTime * 5f);
            float s = 1f + Mathf.Sin(punch * Mathf.PI) * 0.08f;
            transform.localScale = Vector3.one * s;
        }
    }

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

            bucket = new GameObject("Bucket");
            bucket.transform.SetParent(transform, false);
            // Hang the bucket on the side of the trunk that faces the isometric camera.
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

    public class SugarShackBuilding : Interactable
    {
        Transform fire;
        Steam steam;

        public void Build()
        {
            var wall = Shapes.Primitive(PrimitiveType.Cube, "Walls", transform, new Vector3(0, 1.1f, 0), new Vector3(3.2f, 2.2f, 2.6f), Palette.ShackWall);
            Shapes.MeshObject("Roof", transform, Shapes.Prism, new Vector3(0, 2.2f, 0), new Vector3(3.8f, 1.3f, 3.0f), Palette.Roof);
            Shapes.Primitive(PrimitiveType.Cube, "Cupola", transform, new Vector3(0, 3.6f, 0), new Vector3(0.9f, 0.6f, 0.9f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "Door", transform, new Vector3(-0.6f, 0.8f, -1.31f), new Vector3(0.8f, 1.6f, 0.05f), Palette.Wood);
            fire = Shapes.Primitive(PrimitiveType.Cube, "FireGlow", transform, new Vector3(0.7f, 0.5f, -1.31f), new Vector3(0.6f, 0.4f, 0.05f), Palette.Fire).transform;
            Shapes.Primitive(PrimitiveType.Cube, "Woodpile", transform, new Vector3(2.1f, 0.35f, -0.4f), new Vector3(0.7f, 0.7f, 1.6f), Palette.Wood);

            var steamGo = new GameObject("Steam");
            steamGo.transform.SetParent(transform, false);
            steamGo.transform.localPosition = new Vector3(0, 4.0f, 0);
            steam = steamGo.AddComponent<Steam>();

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.7f, 0);
            col.size = new Vector3(3.8f, 3.6f, 3.0f);
            _ = wall;
        }

        public void Refresh(GameState s)
        {
            bool boiling = s.tankSap > 0.001;
            steam.Intensity = boiling ? (s.stokeTimer > 0 ? 1f : 0.5f) : 0f;
            float flicker = boiling ? 1f + Mathf.Sin(Time.time * (s.stokeTimer > 0 ? 18f : 7f)) * 0.12f : 0.6f;
            fire.localScale = new Vector3(0.6f, 0.4f * flicker, 0.05f);
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 4.5f;

        public override void Interact(GameManager gm) => gm.OnShackClicked(this);

        public override string Prompt(GameState s) =>
            s.tankSap > 0.001 ? "Stoke the fire to boil faster" : "Collect sap so there's something to boil";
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

    public class FarmStand : Interactable
    {
        const int MaxShownJars = 12;
        readonly GameObject[] jars = new GameObject[MaxShownJars];

        public void Build()
        {
            Shapes.Primitive(PrimitiveType.Cube, "Counter", transform, new Vector3(0, 0.5f, 0), new Vector3(2.4f, 1.0f, 1.0f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "PostL", transform, new Vector3(-1.1f, 1.3f, 0.4f), new Vector3(0.1f, 2.6f, 0.1f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "PostR", transform, new Vector3(1.1f, 1.3f, 0.4f), new Vector3(0.1f, 2.6f, 0.1f), Palette.Wood);
            Shapes.Primitive(PrimitiveType.Cube, "Awning", transform, new Vector3(0, 2.55f, 0.1f), new Vector3(2.7f, 0.08f, 1.4f), Palette.Awning)
                .transform.localRotation = Quaternion.Euler(-12, 0, 0);
            for (int i = 0; i < MaxShownJars; i++)
            {
                float x = -0.95f + (i % 6) * 0.38f;
                float z = i < 6 ? -0.2f : 0.2f;
                jars[i] = Shapes.Primitive(PrimitiveType.Cylinder, "Jar", transform, new Vector3(x, 1.12f, z), new Vector3(0.22f, 0.12f, 0.22f), Palette.Syrup);
            }

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.3f, 0);
            col.size = new Vector3(2.8f, 2.6f, 1.6f);
        }

        public void Refresh(GameState s)
        {
            int shown = Mathf.Min(MaxShownJars, s.Jars);
            for (int i = 0; i < MaxShownJars; i++) jars[i].SetActive(i < shown);
        }

        public override Vector3 PopupPoint => transform.position + Vector3.up * 3.2f;

        public override void Interact(GameManager gm) => gm.OnStandClicked(this);

        public override string Prompt(GameState s) =>
            s.Jars > 0 ? $"Sell a jar for {GameBalance.JarPrice:0} coins" : "Boil sap into syrup to fill jars";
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
