using System;
using System.Collections.Generic;
using SugarShack.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SugarShack
{
    /// <summary>
    /// Owns the game state, runs the simulation, routes input to the world, and saves.
    /// Created automatically at startup by <see cref="Bootstrap"/>, so no scene setup is needed.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        const float AutosaveSeconds = 30f;

        public GameState State { get; private set; }
        public PixelRenderer Pixels { get; private set; }
        public Area CurrentArea { get; private set; } = Area.Woodlot;

        World world;
        Hud hud;
        Camera cam;
        int focusIndex = -1;
        float autosaveTimer;
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;

            State = SaveSystem.LoadOrNew(out bool loaded);
            world = World.Build(transform, State);
            cam = world.Camera;
            Pixels = PixelRenderer.Create(transform, cam);
            hud = Hud.Build(this);
            foreach (var (sign, area) in world.Signs) hud.AddWorldLabel(sign.transform, sign.label, area);

            if (loaded && State.lastSavedUtcTicks > 0)
            {
                double away = (DateTime.UtcNow - new DateTime(State.lastSavedUtcTicks, DateTimeKind.Utc)).TotalSeconds;
                var report = Simulation.ApplyOffline(State, away);
                if (report.secondsSimulated >= GameBalance.OfflineSummaryMinSeconds)
                    hud.ShowAwaySummary(report);
            }
            else
            {
                hud.ShowWelcome();
            }

            world.SyncTrees(State);
            GoTo(Area.Woodlot);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            HandleInput();
            Simulation.Tick(State, Time.deltaTime);
            world.Refresh(State);
            hud.Refresh(State, CurrentArea, FocusedPrompt());

            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= AutosaveSeconds) Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        public void Save()
        {
            autosaveTimer = 0;
            if (State != null) SaveSystem.Save(State);
        }

        /// <summary>Wipe progress and start over (used by the shop's reset button and the editor menu).</summary>
        public void ResetGame()
        {
            SaveSystem.Delete();
            State = GameState.NewGame();
            world.SyncTrees(State);
            GoTo(Area.Woodlot);
            Save();
            hud.ShowWelcome();
        }

        // ---- Input ----------------------------------------------------------

        void HandleInput()
        {
            if (GameInput.ShopTogglePressed()) hud.ToggleShop();
            if (GameInput.CancelPressed())
            {
                if (hud.IsModalOpen) hud.CloseModal();
                else if (hud.ShopOpen) hud.ToggleShop();
            }

            // While a menu is open, the UI's own navigation handles the gamepad.
            if (hud.ShopOpen || hud.IsModalOpen)
            {
                world.SetFocus(null);
                return;
            }

            int areaDelta = GameInput.AreaDelta();
            if (areaDelta != 0)
            {
                // Triggers / Q and E step along the path: woodlot, sugarhouse, farm stand.
                if (CurrentArea == Area.SugarhouseInside) GoTo(Area.SugarhouseOutside);
                else if (CurrentArea == Area.Woodlot && areaDelta > 0) GoTo(Area.SugarhouseOutside);
                else if (CurrentArea == Area.SugarhouseOutside) GoTo(areaDelta > 0 ? Area.FarmStand : Area.Woodlot);
                else if (CurrentArea == Area.FarmStand && areaDelta < 0) GoTo(Area.SugarhouseOutside);
            }

            var here = world.InteractablesIn(CurrentArea);
            int delta = GameInput.CycleDelta();
            if (delta != 0 && here.Count > 0)
            {
                int n = here.Count;
                focusIndex = focusIndex < 0 ? 0 : ((focusIndex + delta) % n + n) % n;
            }

            var area = CurrentArea;
            if (GameInput.ConfirmPressed() && focusIndex >= 0 && focusIndex < here.Count)
                here[focusIndex].Interact(this);
            if (area != CurrentArea) return; // the interaction moved us to another screen

            if (GameInput.TryGetPointerPress(out Vector2 screenPos) && !IsOverUi(screenPos))
            {
                var ray = cam.ScreenPointToRay(Pixels.ScreenToRender(screenPos));
                if (Physics.Raycast(ray, out RaycastHit hit, 200f))
                {
                    var target = hit.collider.GetComponentInParent<Interactable>();
                    if (target != null) target.Interact(this);
                }
            }

            here = world.InteractablesIn(CurrentArea);
            world.SetFocus(GameInput.UsingDirectionalInput && focusIndex >= 0 && focusIndex < here.Count ? here[focusIndex] : null);
        }

        bool IsOverUi(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            uiHits.Clear();
            es.RaycastAll(data, uiHits);
            return uiHits.Count > 0;
        }

        string FocusedPrompt()
        {
            var here = world.InteractablesIn(CurrentArea);
            if (!GameInput.UsingDirectionalInput || focusIndex < 0 || focusIndex >= here.Count) return null;
            return here[focusIndex].Prompt(State);
        }

        // ---- World interactions ---------------------------------------------

        public void OnTreeClicked(MapleTree tree)
        {
            var t = State.trees[tree.index];
            tree.Punch();
            if (!t.tapped)
            {
                if (Simulation.TryTap(State, tree.index))
                    hud.Popup(tree.PopupPoint, "Tapped!", Palette.Focus);
                else
                    hud.Popup(tree.PopupPoint, "Need a spile (Shop)", Color.white);
                return;
            }

            if (State.tankSap >= State.TankCapacity - 0.001)
            {
                hud.Popup(tree.PopupPoint, "Tank full!", Color.white);
                return;
            }
            double moved = Simulation.CollectBucket(State, tree.index);
            hud.Popup(tree.PopupPoint, moved > 0.05 ? $"+{moved:0.0} L sap" : "Bucket's empty", moved > 0.05 ? Palette.Sap : Color.white);
        }

        /// <summary>Move to another screen.</summary>
        public void GoTo(Area area)
        {
            CurrentArea = area;
            focusIndex = GameInput.UsingDirectionalInput ? 0 : -1;
            world.ShowArea(area);
            world.SetFocus(null);
            hud.SetArea(area);
        }

        public void OnStoke(BoilingArch arch)
        {
            arch.Punch();
            Simulation.Stoke(State);
            hud.Popup(arch.PopupPoint, State.tankSap > 0.001 ? "Stoked! Boiling faster" : "Stoked, but there's no sap", Palette.Fire);
        }

        public void OnStandClicked(FarmStand stand)
        {
            stand.Punch();
            if (Simulation.TrySellJar(State))
                hud.Popup(stand.PopupPoint, $"+{GameBalance.JarPrice:0} coins", Palette.Focus);
            else
                hud.Popup(stand.PopupPoint, "No jars yet", Color.white);
        }

        public void OnBuy(UpgradeId id)
        {
            int treesBefore = State.trees.Count;
            if (!Upgrades.TryBuy(State, id)) return;
            if (State.trees.Count != treesBefore) world.SyncTrees(State);
            Save();
        }
    }
}
