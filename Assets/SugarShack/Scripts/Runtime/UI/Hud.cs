using System.Collections.Generic;
using SugarShack.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SugarShack
{
    /// <summary>
    /// Placeholder HUD built entirely in code: stats, calendar, hints, the shop,
    /// popups, and the welcome / "while you were away" card.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        // 8-bit styling: palette colors, square panels with hard borders, a pixel font.
        static readonly Color PanelColor = new Color(Palette.DarkBlue.r, Palette.DarkBlue.g, Palette.DarkBlue.b, 0.94f);
        static readonly Color BorderColor = Palette.White;
        static readonly Color ButtonColor = Palette.Orange;
        static readonly Color ButtonDisabled = Palette.DarkGrey;
        static readonly Color Cream = Palette.White;
        static readonly Color ButtonText = Palette.Black;

        GameManager gm;
        Font font;
        float fontScale = 1f;
        readonly List<WorldLabel> worldLabels = new List<WorldLabel>();
        RectTransform canvasRect;
        Text stats, calendar, hint;
        GameObject shopPanel, modal;
        Text modalTitle, modalBody;
        Button modalButton, shopButton;
        Button navWoodlot, navSugarhouse, navStand, navInOut;
        Text navInOutLabel;
        Area area;
        readonly Dictionary<UpgradeId, ShopRow> rows = new Dictionary<UpgradeId, ShopRow>();
        readonly List<PopupItem> popups = new List<PopupItem>();
        float refreshTimer;

        public bool ShopOpen => shopPanel.activeSelf;
        public bool IsModalOpen => modal.activeSelf;

        class ShopRow
        {
            public GameObject root;
            public Button button;
            public Image image;
            public Text label;
        }

        class WorldLabel
        {
            public Transform anchor;
            public Area area;
            public GameObject root;
        }

        class PopupItem
        {
            public Text text;
            public Vector3 world;
            public float age;
        }

        public static Hud Build(GameManager gm)
        {
            var go = new GameObject("HUD");
            go.transform.SetParent(gm.transform, false);
            var hud = go.AddComponent<Hud>();
            hud.gm = gm;
            hud.Create();
            return hud;
        }

        void Create()
        {
            font = Resources.Load<Font>("Fonts/PressStart2P-Regular");
            if (font != null) fontScale = 0.62f; // the pixel font runs wide
            else font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            canvasRect = (RectTransform)transform;

            // Stats (top left)
            var statsPanel = Panel("Stats", transform, new Vector2(0, 1), new Vector2(24, -24), new Vector2(480, 210));
            stats = Label(statsPanel.transform, "", 30, TextAnchor.UpperLeft, new Vector2(20, 14));

            // Calendar and weather (top right)
            var calPanel = Panel("Calendar", transform, new Vector2(1, 1), new Vector2(-24, -24), new Vector2(440, 120));
            calendar = Label(calPanel.transform, "", 28, TextAnchor.UpperRight, new Vector2(20, 14));

            // Hint (bottom centre)
            var hintPanel = Panel("Hint", transform, new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(900, 64));
            hint = Label(hintPanel.transform, "", 28, TextAnchor.MiddleCenter, new Vector2(16, 8));

            // Shop button (bottom right)
            shopButton = MakeButton("ShopButton", transform, "Shop  (Tab / Y)", new Vector2(1, 0), new Vector2(-24, 24), new Vector2(300, 80), ToggleShop);

            BuildNav();
            BuildShop();
            BuildModal();
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform.parent, false);
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildNav()
        {
            var bar = Panel("Nav", transform, new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(820, 84));
            navWoodlot = MakeButton("Woodlot", bar.transform, "Woodlot", new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(180, 64), () => gm.GoTo(Area.Woodlot));
            navSugarhouse = MakeButton("Sugarhouse", bar.transform, "Sugarhouse", new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(200, 64), () => gm.GoTo(Area.SugarhouseOutside));
            navStand = MakeButton("FarmStand", bar.transform, "Farm stand", new Vector2(0, 0.5f), new Vector2(410, 0), new Vector2(180, 64), () => gm.GoTo(Area.FarmStand));
            navInOut = MakeButton("InOut", bar.transform, "Go inside", new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(200, 64),
                () => gm.GoTo(area == Area.SugarhouseInside ? Area.SugarhouseOutside : Area.SugarhouseInside));
            navInOutLabel = navInOut.GetComponentInChildren<Text>();
            foreach (var b in new[] { navWoodlot, navSugarhouse, navStand, navInOut })
                b.GetComponentInChildren<Text>().fontSize = Scaled(24);
        }

        public void SetArea(Area a)
        {
            area = a;
            bool inSugarhouse = a == Area.SugarhouseOutside || a == Area.SugarhouseInside;
            SetNavColor(navWoodlot, a == Area.Woodlot);
            SetNavColor(navSugarhouse, inSugarhouse);
            SetNavColor(navStand, a == Area.FarmStand);
            navInOut.gameObject.SetActive(inSugarhouse);
            navInOutLabel.text = a == Area.SugarhouseInside ? "Step outside" : "Go inside";
        }

        static void SetNavColor(Button b, bool current)
        {
            b.GetComponent<Image>().color = current ? ButtonColor : ButtonDisabled;
        }

        void BuildShop()
        {
            int count = Upgrades.All.Length;
            float rowH = 84, pad = 16;
            shopPanel = Panel("Shop", transform, new Vector2(1, 0.5f), new Vector2(-24, 30), new Vector2(680, 90 + (count + 1) * (rowH + 8)));
            Label(shopPanel.transform, "Shop", 38, TextAnchor.UpperCenter, new Vector2(pad, 14));

            for (int i = 0; i < count; i++)
            {
                var id = Upgrades.All[i];
                var b = MakeButton(id.ToString(), shopPanel.transform, "", new Vector2(0.5f, 1), new Vector2(0, -80 - i * (rowH + 8)), new Vector2(640, rowH), () => gm.OnBuy(id));
                var label = b.GetComponentInChildren<Text>();
                label.fontSize = Scaled(24);
                label.alignment = TextAnchor.MiddleLeft;
                label.lineSpacing = 1.3f;
                rows[id] = new ShopRow { root = b.gameObject, button = b, image = b.GetComponent<Image>(), label = label };
            }

            Button reset = null;
            bool armed = false;
            reset = MakeButton("Reset", shopPanel.transform, "Start over (erase save)", new Vector2(0.5f, 1), new Vector2(0, -80 - count * (rowH + 8)), new Vector2(640, 60), () =>
            {
                var resetLabel = reset.GetComponentInChildren<Text>();
                if (!armed)
                {
                    armed = true;
                    resetLabel.text = "Sure? Click again to erase";
                    return;
                }
                armed = false;
                resetLabel.text = "Start over (erase save)";
                gm.ResetGame();
            });
            reset.GetComponent<Image>().color = ButtonDisabled;
            reset.GetComponentInChildren<Text>().fontSize = Scaled(22);
            shopPanel.SetActive(false);
        }

        void BuildModal()
        {
            modal = Panel("Modal", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1160, 520));
            modalTitle = Label(modal.transform, "", 44, TextAnchor.UpperCenter, new Vector2(30, 26));
            modalBody = Label(modal.transform, "", 28, TextAnchor.UpperCenter, new Vector2(40, 100));
            modalButton = MakeButton("OK", modal.transform, "Lovely!", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(280, 80), CloseModal);
            modal.SetActive(false);
        }

        // ---- Public API -----------------------------------------------------

        public void ToggleShop()
        {
            if (IsModalOpen) return;
            shopPanel.SetActive(!shopPanel.activeSelf);
            if (ShopOpen) RefreshShop(gm.State);
            if (ShopOpen && GameInput.UsingDirectionalInput)
                Select(FirstAvailableRow());
            else
                Select(null);
        }

        public void ShowWelcome()
        {
            ShowModal("Welcome to Sugar Shack",
                "Late winter, and the sap is starting to run.\n\n" +
                "Tap maples and collect sap in the woodlot, boil it into\n" +
                "syrup in the sugarhouse, and sell jars at the farm stand.\n" +
                "Use the buttons at the top to move between places.\n\n" +
                "Mouse or touch: click things.  Gamepad: bumpers to choose,\nA to use, triggers to move, Y for the shop.");
        }

        public void ShowAwaySummary(OfflineReport r)
        {
            double hours = r.secondsAway / 3600.0;
            string away = hours >= 1 ? $"{hours:0.#} hours" : $"{r.secondsAway / 60.0:0} minutes";
            string capped = r.secondsAway > r.secondsSimulated + 1 ? $"\n(Progress is capped at {GameBalance.OfflineCapSeconds / 3600:0} hours for now.)" : "";
            ShowModal("While you were away",
                $"You were gone {away}.\n\n" +
                $"Sap gathered: {r.sapCollected:0.#} L\n" +
                $"Syrup made: {r.syrupMade / GameBalance.JarLiters:0.#} jars\n" +
                $"Jars sold: {r.jarsSold}   Coins earned: {r.coinsEarned:0}\n" +
                $"Days passed: {r.daysPassed}{capped}");
        }

        public void CloseModal()
        {
            modal.SetActive(false);
            Select(null);
        }

        public void Popup(Vector3 world, string message, Color color)
        {
            PopupItem p = null;
            foreach (var existing in popups)
                if (!existing.text.gameObject.activeSelf) { p = existing; break; }
            if (p == null)
            {
                var t = Label(transform, "", 30, TextAnchor.MiddleCenter, Vector2.zero);
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.sizeDelta = new Vector2(500, 50);
                t.raycastTarget = false;
                var outline = t.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0, 0, 0, 0.6f);
                p = new PopupItem { text = t };
                popups.Add(p);
            }
            p.text.text = message;
            p.text.color = color;
            p.world = world;
            p.age = 0;
            p.text.gameObject.SetActive(true);
            p.text.transform.SetAsLastSibling();
        }

        /// <summary>A crisp HUD label that follows something in the world (signposts).</summary>
        public void AddWorldLabel(Transform anchor, string text, Area area)
        {
            var panel = Panel("WorldLabel", transform, Vector2.zero, Vector2.zero, new Vector2(40 + text.Length * 20 * fontScale, 46));
            ((RectTransform)panel.transform).pivot = new Vector2(0.5f, 0f);
            panel.GetComponent<Image>().color = Palette.Peach;
            panel.GetComponent<Image>().raycastTarget = false;
            panel.GetComponent<Outline>().effectColor = Palette.Brown;
            var label = Label(panel.transform, text, 24, TextAnchor.MiddleCenter, new Vector2(6, 4));
            label.color = Palette.Black;
            panel.transform.SetAsFirstSibling(); // under the other HUD panels
            worldLabels.Add(new WorldLabel { anchor = anchor, area = area, root = panel });
        }

        void UpdateWorldLabels(Area here)
        {
            var cam = Camera.main;
            if (cam == null) return;
            float scale = canvasRect.rect.width / Mathf.Max(1, Screen.width);
            foreach (var w in worldLabels)
            {
                bool show = w.area == here && !IsModalOpen;
                w.root.SetActive(show);
                if (!show) continue;
                Vector2 sp = gm.Pixels.RenderToScreen(cam.WorldToScreenPoint(w.anchor.position + Vector3.up * 1.9f));
                ((RectTransform)w.root.transform).anchoredPosition = sp * scale;
            }
        }

        int Scaled(int size) => Mathf.Max(8, Mathf.RoundToInt(size * fontScale));

        public void Refresh(GameState s, Area here, string focusPrompt)
        {
            UpdatePopups();
            UpdateWorldLabels(here);

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0) return;
            refreshTimer = 0.1f;

            stats.text =
                $"Coins: {s.coins:0}\n" +
                $"Syrup: {s.Jars} jars\n" +
                $"Sap tank: {s.tankSap:0} / {s.TankCapacity:0} L\n" +
                $"Taps: {s.TappedCount} hung, {s.spareTaps} spare\n" +
                $"{s.BoilerName}{(s.stokeTimer > 0 ? "  (stoked!)" : "")}";

            var weather = Weather.ForDay(s.year, s.day);
            calendar.text = $"Year {s.year}, day {s.day} of {GameBalance.DaysPerSeason}\n{Weather.Describe(weather)}";

            hint.text = focusPrompt ?? GuideHint(s, here);

            if (ShopOpen) RefreshShop(s);
        }

        // ---- Internals ------------------------------------------------------

        string GuideHint(GameState s, Area here)
        {
            bool sold = s.lifetimeJarsSold > 0;
            switch (here)
            {
                case Area.Woodlot:
                    if (s.TappedCount == 0) return "Click a maple tree to tap it";
                    if (!sold && s.tankSap < 2 && s.syrupLiters <= 0) return "Wait for sap to drip, then click the tree to collect it";
                    if (!sold && s.Jars > 0) return "Syrup's ready! Head to the farm stand to sell it";
                    if (!sold) return "Sap is in the tank. Head to the sugarhouse to boil it";
                    break;
                case Area.SugarhouseOutside:
                    if (!sold && s.Jars > 0) return "Take the path to the farm stand to sell your syrup";
                    if (!sold) return "Go inside to tend the fire";
                    return "Steam means the sugarhouse is boiling";
                case Area.SugarhouseInside:
                    if (s.tankSap < 0.01) return "No sap to boil. Collect more in the woodlot";
                    if (!sold) return "Click the fire to stoke it and boil faster";
                    return "Stoke the fire to boil faster";
                case Area.FarmStand:
                    if (s.Jars > 0) return "Click the stand to sell a jar";
                    return "No jars yet. Boil sap in the sugarhouse";
            }
            if (s.tapsBought == 0) return "Open the shop and buy another spile and bucket";
            return "Find the slowest step and upgrade it";
        }

        void RefreshShop(GameState s)
        {
            foreach (var kv in rows)
            {
                var id = kv.Key;
                var row = kv.Value;
                bool available = Upgrades.IsAvailable(s, id);
                row.root.SetActive(available);
                if (!available) continue;
                bool afford = Upgrades.CanBuy(s, id);
                row.button.interactable = afford;
                row.image.color = afford ? ButtonColor : ButtonDisabled;
                row.label.text = $"  {Upgrades.Name(id)}  -  {Upgrades.Cost(s, id):0} coins\n  <size={Scaled(20)}>{Upgrades.Description(id)}</size>";
            }
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (GameInput.UsingDirectionalInput && (selected == null || !selected.activeInHierarchy))
                Select(FirstAvailableRow());
        }

        GameObject FirstAvailableRow()
        {
            foreach (var id in Upgrades.All)
                if (rows[id].root.activeSelf) return rows[id].root;
            return null;
        }

        void ShowModal(string title, string body)
        {
            shopPanel.SetActive(false);
            modalTitle.text = title;
            modalBody.text = body;
            modal.SetActive(true);
            modal.transform.SetAsLastSibling();
            Select(modalButton.gameObject);
        }

        static void Select(GameObject go)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        }

        void UpdatePopups()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float scale = canvasRect.rect.width / Mathf.Max(1, Screen.width);
            foreach (var p in popups)
            {
                if (!p.text.gameObject.activeSelf) continue;
                p.age += Time.deltaTime;
                if (p.age > 1.2f) { p.text.gameObject.SetActive(false); continue; }
                Vector2 sp = gm.Pixels.RenderToScreen(cam.WorldToScreenPoint(p.world + Vector3.up * p.age * 1.2f));
                p.text.rectTransform.anchoredPosition = sp * scale;
                var c = p.text.color;
                c.a = Mathf.Clamp01(1.6f - p.age * 1.4f);
                p.text.color = c;
            }
        }

        GameObject Panel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = PanelColor;
            var border = go.AddComponent<Outline>();
            border.effectColor = BorderColor;
            border.effectDistance = new Vector2(4, -4);
            border.useGraphicAlpha = false;
            return go;
        }

        Text Label(Transform parent, string text, int size, TextAnchor align, Vector2 padding)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding.x, padding.x * 0.5f);
            rt.offsetMax = new Vector2(-padding.x, -padding.y);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = Scaled(size);
            t.alignment = align;
            t.color = Cream;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        Button MakeButton(string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = Panel(name, parent, anchor, pos, size);
            go.GetComponent<Image>().color = ButtonColor;
            var b = go.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 0.9f, 0.7f);
            colors.selectedColor = new Color(1f, 0.85f, 0.45f);
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.8f);
            b.colors = colors;
            b.onClick.AddListener(onClick);
            var label = Label(go.transform, text, 28, TextAnchor.MiddleCenter, new Vector2(8, 4));
            label.color = ButtonText;
            return b;
        }
    }
}
