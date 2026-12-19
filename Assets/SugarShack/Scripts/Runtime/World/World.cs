using System.Collections.Generic;
using SugarShack.Core;
using UnityEngine;

namespace SugarShack
{
    /// <summary>The game's screens. Each is its own little isometric scene.</summary>
    public enum Area
    {
        Woodlot,
        SugarhouseOutside,
        SugarhouseInside,
        FarmStand,
    }

    /// <summary>
    /// Builds the placeholder low-poly world in code. Each screen is a separate set
    /// built far apart in the same scene; switching screens moves the camera.
    /// </summary>
    public class World
    {
        // Where each screen is built. Far enough apart that they never share the view.
        static readonly Vector3 WoodlotOrigin = new Vector3(0, 0, 0);
        static readonly Vector3 OutsideOrigin = new Vector3(100, 0, 0);
        static readonly Vector3 InsideOrigin = new Vector3(200, 0, 0);
        static readonly Vector3 StandOrigin = new Vector3(300, 0, 0);

        public Camera Camera { get; private set; }

        /// <summary>Signposts and the screen each stands on, so the HUD can label them.</summary>
        public readonly List<(Signpost sign, Area area)> Signs = new List<(Signpost, Area)>();

        Transform root;
        CameraFit rig;
        readonly Dictionary<Area, List<Interactable>> interactables = new Dictionary<Area, List<Interactable>>();
        readonly List<MapleTree> trees = new List<MapleTree>();
        readonly List<SapTank> tanks = new List<SapTank>();
        SugarShackBuilding shack;
        BoilingArch arch;
        JarShelf shelf;
        FarmStand stand;
        Transform focusRing;
        Transform woodlotRoot;
        Vector3[] treeSlots;

        public static World Build(Transform parent, GameState state)
        {
            var w = new World();
            w.root = new GameObject("World").transform;
            w.root.SetParent(parent, false);
            foreach (Area a in System.Enum.GetValues(typeof(Area))) w.interactables[a] = new List<Interactable>();
            w.BuildCommon();
            w.BuildWoodlot();
            w.BuildSugarhouseOutside();
            w.BuildSugarhouseInside();
            w.BuildFarmStand();
            return w;
        }

        public List<Interactable> InteractablesIn(Area area) => interactables[area];

        public void ShowArea(Area area)
        {
            switch (area)
            {
                case Area.Woodlot: rig.SetView(WoodlotOrigin + new Vector3(-1.5f, 0.5f, 5f), 8.5f, 13f, Palette.Sky); break;
                case Area.SugarhouseOutside: rig.SetView(OutsideOrigin + new Vector3(0f, 1f, 1f), 6.5f, 9f, Palette.Sky); break;
                case Area.SugarhouseInside: rig.SetView(InsideOrigin + new Vector3(0f, 1f, 0f), 5.5f, 7.5f, Palette.Interior); break;
                case Area.FarmStand: rig.SetView(StandOrigin + new Vector3(0f, 1f, 0.5f), 6f, 8.5f, Palette.Sky); break;
            }
        }

        // ---- Shared -----------------------------------------------------------

        void BuildCommon()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(root, false);
            Camera = camGo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.orthographic = true;
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            rig = camGo.AddComponent<CameraFit>();

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            // Strong ambient and a modest sun keep colors close to the palette; hard shadows read as pixels.
            sun.intensity = 0.7f;
            sun.shadows = LightShadows.Hard;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.78f, 0.78f, 0.80f);

            focusRing = Shapes.Primitive(PrimitiveType.Cylinder, "FocusRing", root, Vector3.zero, new Vector3(2f, 0.02f, 2f), Palette.Focus).transform;
            focusRing.gameObject.SetActive(false);
        }

        Transform AreaRoot(string name, Vector3 origin)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = origin;
            return t;
        }

        static void Pines(Transform parent, int seed, Vector3[] spots)
        {
            var rng = new System.Random(seed);
            foreach (var p in spots)
            {
                float h = 3f + (float)rng.NextDouble() * 2.5f;
                var jitter = new Vector3((float)rng.NextDouble() - 0.5f, 0, (float)rng.NextDouble() - 0.5f);
                Shapes.MeshObject("Pine", parent, Shapes.Cone, p + jitter, new Vector3(h * 0.5f, h, h * 0.5f), Palette.Pine);
            }
        }

        void AddTank(Transform parent, Vector3 pos, float scale)
        {
            var go = new GameObject("Sap Tank");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            var t = go.AddComponent<SapTank>();
            t.Build();
            tanks.Add(t);
        }

        void AddSign(Transform parent, Area from, Area to, string label, Vector3 pos)
        {
            var go = new GameObject("Sign to " + label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var s = go.AddComponent<Signpost>();
            s.Build(to, label);
            interactables[from].Add(s);
            Signs.Add((s, from));
        }

        // ---- Woodlot: tapping and collecting --------------------------------

        void BuildWoodlot()
        {
            woodlotRoot = AreaRoot("Woodlot", WoodlotOrigin);
            Shapes.Primitive(PrimitiveType.Plane, "Snow", woodlotRoot, new Vector3(-3, 0, 4), new Vector3(4f, 1f, 4f), Palette.Snow);
            var spots = new List<Vector3>();
            for (int i = 0; i < 14; i++) spots.Add(new Vector3(-16f + i * 1.8f, 0, 14f));
            for (int i = 0; i < 6; i++) { spots.Add(new Vector3(-16f, 0, -2f + i * 2.6f)); spots.Add(new Vector3(9f, 0, 3f + i * 2.2f)); }
            Pines(woodlotRoot, 7, spots.ToArray());

            // The gathering tank at the edge of the woods holds the same sap as the sugarhouse tank.
            AddTank(woodlotRoot, new Vector3(4.5f, 0, 2f), 0.8f);
            AddSign(woodlotRoot, Area.Woodlot, Area.SugarhouseOutside, "Sugarhouse", new Vector3(5.5f, 0, -1.5f));
            treeSlots = TreeSlots(GameBalance.MaxTrees);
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
                go.transform.SetParent(woodlotRoot, false);
                go.transform.localPosition = treeSlots[i];
                var rng = new System.Random(1000 + i);
                go.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 30f - 15f, 0);
                var tree = go.AddComponent<MapleTree>();
                tree.Build(i, rng);
                trees.Add(tree);
            }

            // Gamepad focus order: trees left to right as seen on screen, then the sign.
            var list = interactables[Area.Woodlot];
            list.RemoveAll(x => x is MapleTree);
            var ordered = new List<MapleTree>(trees);
            ordered.Sort((a, b) => ScreenX(a.transform.position).CompareTo(ScreenX(b.transform.position)));
            list.InsertRange(0, ordered);
        }

        static float ScreenX(Vector3 p) => p.x - p.z;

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

        // ---- Sugarhouse, outside ----------------------------------------------

        void BuildSugarhouseOutside()
        {
            var a = AreaRoot("Sugarhouse Outside", OutsideOrigin);
            Shapes.Primitive(PrimitiveType.Plane, "Snow", a, new Vector3(0, 0, 2), new Vector3(3f, 1f, 3f), Palette.Snow);
            Pines(a, 11, new[]
            {
                new Vector3(-7, 0, 9), new Vector3(-4, 0, 10), new Vector3(-1, 0, 10.5f), new Vector3(2.5f, 0, 10),
                new Vector3(6, 0, 9), new Vector3(9, 0, 7), new Vector3(9.5f, 0, 3), new Vector3(-9, 0, 5),
            });

            var shackGo = new GameObject("Sugar Shack");
            shackGo.transform.SetParent(a, false);
            shackGo.transform.localPosition = new Vector3(0.5f, 0, 3.5f);
            shack = shackGo.AddComponent<SugarShackBuilding>();
            shack.Build();
            interactables[Area.SugarhouseOutside].Add(shack);

            AddTank(a, new Vector3(-3f, 0, 2f), 1f);
            AddSign(a, Area.SugarhouseOutside, Area.Woodlot, "Woodlot", new Vector3(-4.5f, 0, -2.5f));
            AddSign(a, Area.SugarhouseOutside, Area.FarmStand, "Farm stand", new Vector3(4f, 0, -2.5f));
        }

        // ---- Sugarhouse, inside: boiling --------------------------------------

        void BuildSugarhouseInside()
        {
            var a = AreaRoot("Sugarhouse Inside", InsideOrigin);
            const float halfX = 5f, halfZ = 4f, wallH = 3.6f;
            Shapes.Primitive(PrimitiveType.Cube, "Floor", a, new Vector3(0, -0.05f, 0), new Vector3(halfX * 2, 0.1f, halfZ * 2), Palette.Floorboards);
            // Only the two far walls are built, so the isometric camera can see in (a cutaway).
            NoShadow(Shapes.Primitive(PrimitiveType.Cube, "Back Wall", a, new Vector3(0, wallH / 2, halfZ), new Vector3(halfX * 2, wallH, 0.2f), Palette.InteriorWall));
            NoShadow(Shapes.Primitive(PrimitiveType.Cube, "Side Wall", a, new Vector3(halfX, wallH / 2, 0), new Vector3(0.2f, wallH, halfZ * 2), Palette.InteriorWall));
            NoShadow(Shapes.Primitive(PrimitiveType.Cube, "Window", a, new Vector3(1.5f, 2.2f, halfZ - 0.12f), new Vector3(1.4f, 1.0f, 0.05f), Palette.Sky));
            NoShadow(Shapes.Primitive(PrimitiveType.Cube, "Beam", a, new Vector3(0, wallH - 0.2f, 0), new Vector3(halfX * 2, 0.25f, 0.3f), Palette.Wood));

            var archGo = new GameObject("Arch");
            archGo.transform.SetParent(a, false);
            archGo.transform.localPosition = new Vector3(-0.5f, 0, 0.8f);
            arch = archGo.AddComponent<BoilingArch>();
            arch.Build();
            interactables[Area.SugarhouseInside].Add(arch);

            AddTank(a, new Vector3(3.6f, 0, 2.7f), 0.75f);

            var shelfGo = new GameObject("Jar Shelf");
            shelfGo.transform.SetParent(a, false);
            shelfGo.transform.localPosition = new Vector3(halfX - 0.35f, 0, -1.8f);
            shelf = shelfGo.AddComponent<JarShelf>();
            shelf.Build();

            var doorGo = new GameObject("Door");
            doorGo.transform.SetParent(a, false);
            doorGo.transform.localPosition = new Vector3(-3.4f, 0, halfZ - 0.12f);
            var door = doorGo.AddComponent<ExitDoor>();
            door.Build();
            interactables[Area.SugarhouseInside].Add(door);

            var lamp = new GameObject("Lantern").AddComponent<Light>();
            lamp.transform.SetParent(a, false);
            lamp.transform.localPosition = new Vector3(1f, 3f, -0.5f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.82f, 0.6f);
            lamp.range = 10f;
            lamp.intensity = 1.2f;
        }

        static void NoShadow(GameObject go)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---- Farm stand: selling ----------------------------------------------

        void BuildFarmStand()
        {
            var a = AreaRoot("Farm Stand", StandOrigin);
            Shapes.Primitive(PrimitiveType.Plane, "Snow", a, new Vector3(0, 0, 2), new Vector3(3f, 1f, 3f), Palette.Snow);
            Shapes.Primitive(PrimitiveType.Cube, "Road", a, new Vector3(0, 0.01f, -3.2f), new Vector3(30f, 0.02f, 2.4f), Palette.Road);
            Pines(a, 23, new[]
            {
                new Vector3(-7, 0, 8), new Vector3(-3, 0, 9), new Vector3(1, 0, 9.5f), new Vector3(5, 0, 8.5f),
                new Vector3(8.5f, 0, 6), new Vector3(-9, 0, 4),
            });

            var standGo = new GameObject("Farm Stand");
            standGo.transform.SetParent(a, false);
            standGo.transform.localPosition = new Vector3(0, 0, 1f);
            stand = standGo.AddComponent<FarmStand>();
            stand.Build();
            interactables[Area.FarmStand].Add(stand);

            AddSign(a, Area.FarmStand, Area.SugarhouseOutside, "Sugarhouse", new Vector3(-4.5f, 0, -0.8f));
        }

        // ---- Per-frame ----------------------------------------------------------

        public void Refresh(GameState s)
        {
            for (int i = 0; i < trees.Count && i < s.trees.Count; i++) trees[i].Refresh(s.trees[i]);
            foreach (var t in tanks) t.Refresh(s);
            shack.Refresh(s);
            arch.Refresh(s);
            shelf.Refresh(s);
            stand.Refresh(s);
        }

        public void SetFocus(Interactable target)
        {
            focusRing.gameObject.SetActive(target != null);
            if (target == null) return;
            var p = target.transform.position;
            focusRing.position = new Vector3(p.x, 0.03f, p.z);
            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            float size = target.FocusSize;
            focusRing.localScale = new Vector3(size * pulse, 0.02f, size * pulse);
        }
    }

    /// <summary>
    /// Isometric camera rig: orthographic, 30 degrees down, 45 degrees around.
    /// Keeps the current screen in view on any shape of display.
    /// </summary>
    public class CameraFit : MonoBehaviour
    {
        public const float Pitch = 30f;
        public const float Yaw = 45f;

        Camera cam;
        Vector3 focus;
        float minHalfHeight = 8f, minHalfWidth = 12f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        }

        public void SetView(Vector3 focusPoint, float halfHeight, float halfWidth, Color background)
        {
            focus = focusPoint;
            minHalfHeight = halfHeight;
            minHalfWidth = halfWidth;
            cam.backgroundColor = background;
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            cam.orthographicSize = Mathf.Max(minHalfHeight, minHalfWidth / Mathf.Max(0.1f, cam.aspect));
            transform.position = focus - transform.forward * 60f;
        }
    }
}
