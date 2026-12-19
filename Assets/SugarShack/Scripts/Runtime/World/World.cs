using System.Collections.Generic;
using SugarShack.Core;
using UnityEngine;

namespace SugarShack
{
    /// <summary>
    /// Builds the placeholder low-poly scene in code: camera, light, snowy ground,
    /// the woodlot, the sugar shack, the sap tank and the farm stand.
    /// </summary>
    public class World
    {
        public Camera Camera { get; private set; }
        public readonly List<Interactable> Interactables = new List<Interactable>();

        Transform root;
        readonly List<MapleTree> trees = new List<MapleTree>();
        SugarShackBuilding shack;
        SapTank tank;
        FarmStand stand;
        Transform focusRing;
        Vector3[] treeSlots;

        public static World Build(Transform parent, GameState state)
        {
            var w = new World();
            w.root = new GameObject("World").transform;
            w.root.SetParent(parent, false);
            w.BuildEnvironment();
            w.BuildBuildings();
            w.treeSlots = TreeSlots(GameBalance.MaxTrees);
            return w;
        }

        void BuildEnvironment()
        {
            // Camera: isometric (orthographic, 30 degrees down, 45 degrees around).
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(root, false);
            Camera = camGo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Palette.Sky;
            Camera.orthographic = true;
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFit>();

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.74f);

            var ground = Shapes.Primitive(PrimitiveType.Plane, "Snow", root, Vector3.zero, new Vector3(6f, 1f, 6f), Palette.Snow);
            ground.transform.localPosition = new Vector3(0, 0, 4);

            // A ring of pines frames the scene.
            var rng = new System.Random(7);
            for (int i = 0; i < 22; i++)
            {
                float x = -18f + i * 1.7f + (float)rng.NextDouble();
                float z = 15f + (float)rng.NextDouble() * 4f;
                float h = 3f + (float)rng.NextDouble() * 2.5f;
                Shapes.MeshObject("Pine", root, Shapes.Cone, new Vector3(x, 0, z), new Vector3(h * 0.5f, h, h * 0.5f), Palette.Pine);
            }
            for (int i = 0; i < 6; i++)
            {
                float z = 2f + i * 2.2f;
                float h = 3f + (float)rng.NextDouble() * 2f;
                Shapes.MeshObject("Pine", root, Shapes.Cone, new Vector3(-15f + (float)rng.NextDouble(), 0, z), new Vector3(h * 0.5f, h, h * 0.5f), Palette.Pine);
                Shapes.MeshObject("Pine", root, Shapes.Cone, new Vector3(15f + (float)rng.NextDouble(), 0, z), new Vector3(h * 0.5f, h, h * 0.5f), Palette.Pine);
            }

            focusRing = Shapes.Primitive(PrimitiveType.Cylinder, "FocusRing", root, Vector3.zero, new Vector3(2f, 0.02f, 2f), Palette.Focus).transform;
            focusRing.gameObject.SetActive(false);
        }

        void BuildBuildings()
        {
            var shackGo = new GameObject("Sugar Shack");
            shackGo.transform.SetParent(root, false);
            shackGo.transform.localPosition = new Vector3(6.5f, 0, 5f);
            shackGo.transform.localRotation = Quaternion.identity;
            shack = shackGo.AddComponent<SugarShackBuilding>();
            shack.Build();

            var tankGo = new GameObject("Sap Tank");
            tankGo.transform.SetParent(root, false);
            tankGo.transform.localPosition = new Vector3(3.6f, 0, 3.2f);
            tank = tankGo.AddComponent<SapTank>();
            tank.Build();

            var standGo = new GameObject("Farm Stand");
            standGo.transform.SetParent(root, false);
            standGo.transform.localPosition = new Vector3(6.5f, 0, -1.5f);
            standGo.transform.localRotation = Quaternion.identity;
            stand = standGo.AddComponent<FarmStand>();
            stand.Build();
        }

        /// <summary>Make sure there is one tree object per tree in the save.</summary>
        public void SyncTrees(GameState s)
        {
            while (trees.Count > s.trees.Count)
            {
                Object.Destroy(trees[trees.Count - 1].gameObject);
                trees.RemoveAt(trees.Count - 1);
            }
            for (int i = trees.Count; i < s.trees.Count; i++)
            {
                var go = new GameObject($"Maple {i + 1}");
                go.transform.SetParent(root, false);
                go.transform.localPosition = treeSlots[i];
                var rng = new System.Random(1000 + i);
                go.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 40f - 20f, 0);
                var tree = go.AddComponent<MapleTree>();
                tree.Build(i, rng);
                trees.Add(tree);
            }

            // Gamepad focus order: trees left to right, then shack, then stand.
            Interactables.Clear();
            var ordered = new List<MapleTree>(trees);
            ordered.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
            Interactables.AddRange(ordered);
            Interactables.Add(shack);
            Interactables.Add(stand);
        }

        public void Refresh(GameState s)
        {
            for (int i = 0; i < trees.Count && i < s.trees.Count; i++) trees[i].Refresh(s.trees[i]);
            shack.Refresh(s);
            tank.Refresh(s);
            stand.Refresh(s);
        }

        public void SetFocus(Interactable target, Camera cam)
        {
            focusRing.gameObject.SetActive(target != null);
            if (target == null) return;
            var p = target.transform.position;
            focusRing.position = new Vector3(p.x, 0.03f, p.z);
            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            float size = target is MapleTree ? 2f : 4.2f;
            focusRing.localScale = new Vector3(size * pulse, 0.02f, size * pulse);
        }

        /// <summary>Loose rows of tree spots in the woodlot on the left, front rows first.</summary>
        static Vector3[] TreeSlots(int count)
        {
            var slots = new Vector3[count];
            var rng = new System.Random(42);
            const int perRow = 6;
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, col = i % perRow;
                float x = -11f + col * 2.4f + (row % 2) * 1.2f + (float)(rng.NextDouble() - 0.5) * 0.8f;
                float z = -1f + row * 2.6f + (float)(rng.NextDouble() - 0.5) * 0.8f;
                slots[i] = new Vector3(x, 0, z);
            }
            return slots;
        }
    }

    /// <summary>
    /// Isometric camera rig. Keeps the whole homestead in view on any screen shape,
    /// from wide monitors to phones in portrait.
    /// </summary>
    public class CameraFit : MonoBehaviour
    {
        public const float Pitch = 30f;
        public const float Yaw = 45f;

        // The ground point the camera centres on, and how much of the scene must stay visible.
        public Vector3 Focus = new Vector3(-1f, 0.5f, 4f);
        public float MinHalfHeight = 8.5f;
        public float MinHalfWidth = 13f;

        Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            cam.orthographicSize = Mathf.Max(MinHalfHeight, MinHalfWidth / Mathf.Max(0.1f, cam.aspect));
            transform.position = Focus - transform.forward * 60f;
        }
    }
}
