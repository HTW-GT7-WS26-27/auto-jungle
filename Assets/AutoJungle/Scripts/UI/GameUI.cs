using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AutoJungle
{
    /// <summary>Root of the canvas. Passes state from <see cref="GameController"/> to the views and opens screens.
    /// Every element is laid out in the scene or in Prefabs/UI; the views only fill in values.</summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject hudRoot;
        [SerializeField] HudView hud;
        [SerializeField] ShopView shop;
        [SerializeField] InspectorView inspector;
        [SerializeField] OverlayView overlay;
        [SerializeField] Tooltip tooltip;
        [SerializeField] Toast toast;
        [SerializeField] Banner banner;
        [SerializeField] Image ghost;

        [Header("Screens")]
        [SerializeField] TitleScreen title;
        [SerializeField] HelpScreen help;
        [SerializeField] PauseScreen pause;
        [SerializeField] ResultScreen result;
        [SerializeField] DraftScreen draft;
        [SerializeField] EndScreen end;
        [SerializeField] CollectionScreen collections;
        [SerializeField] RunHistoryScreen runs;

        ScreenView open; bool draggingItem;

        public Tooltip Tooltip => tooltip;
        public ItemDef HeldItem { get; private set; }
        RectTransform Root => (RectTransform)transform;

        public void Init()
        {
            hud.Init(game); shop.Init(game); inspector.Init(game);
            foreach (var s in new ScreenView[] { title, help, pause, result, draft, end, collections, runs }) s.Init(game);
            overlay.gameObject.SetActive(true); toast.gameObject.SetActive(true); banner.gameObject.SetActive(true); tooltip.Hide(); Hold(null);
        }

        void Update() { if (ghost.gameObject.activeSelf && Pointer.current != null) PlaceGhost(Pointer.current.position.ReadValue()); }

        // ---- pointer ----
        static Camera EventCamera(Canvas c) => c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        Camera EventCam => EventCamera(GetComponent<Canvas>());
        /// <summary>Pointer position from (0, 0) at the bottom left to (1, 1) at the top right.</summary>
        public Vector2 Viewport(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, e.position, EventCam, out var p); return Rect.PointToNormalized(Root.rect, p);
        }
        public bool OverShop(PointerEventData e) => game.Phase == Phase.Shop && RectTransformUtility.RectangleContainsScreenPoint(shop.Panel, e.position, EventCam);
        public void PlayClick() => game.Sfx.Play("click");

        // ---- items held by the pointer ----
        public void PressItem(ItemDef item) { if (HeldItem == item) { Hold(null); return; } Hold(item); draggingItem = true; }
        public void ReleaseItem(PointerEventData e) { if (!draggingItem) return; draggingItem = false; game.DropItem(Viewport(e), OverShop(e), SlotTarget(e)); }
        public void ClearHeld() => Hold(null);
        /// <summary>Shows a shop animal at the pointer while it is dragged, or nothing for null.</summary>
        public void Carry(AnimalDef d) { Hold(null); if (d != null) ShowGhost(d.Model, 1.5f); }
        /// <summary>Shows a shop item at the pointer while it is dragged, or nothing for null.</summary>
        public void Carry(ItemDef item) { Hold(null); if (item != null) ShowGhost(item.Icon, 1); }
        /// <summary>The animal whose empty item slot in the inspector is under the pointer, or null.</summary>
        public OwnedAnimal SlotTarget(PointerEventData e) => inspector.SlotTarget(e);
        /// <summary>Something is in hand, so tooltips stay out of the way.</summary>
        public bool Carrying => ghost.gameObject.activeSelf;

        void Hold(ItemDef item)
        {
            HeldItem = item; draggingItem = false; ghost.gameObject.SetActive(false); hud.ShowArmed(item); if (item != null) ShowGhost(item.Icon, 1);
        }
        void ShowGhost(string icon, float scale)
        {
            tooltip.Hide(); ghost.gameObject.SetActive(true); ghost.sprite = game.Catalog.Icon(icon); ghost.rectTransform.localScale = Vector3.one * scale; if (Pointer.current != null) PlaceGhost(Pointer.current.position.ReadValue());
        }
        void PlaceGhost(Vector2 screen) { if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, EventCam, out var p)) ghost.rectTransform.localPosition = p; }

        // ---- refresh ----
        public void Refresh()
        {
            bool inRun = game.Run != null && game.Phase != Phase.Title; hudRoot.SetActive(inRun); overlay.gameObject.SetActive(inRun); if (!inRun) return;
            hud.Refresh(); shop.Refresh(); inspector.Refresh();
        }
        public void RefreshSelection() { inspector.Refresh(); shop.RefreshInspected(); }
        public void ShowSell(OwnedAnimal a, bool hover) => shop.ShowSell(a, hover);
        public void TickOverlay(float dt) { if (overlay.gameObject.activeSelf) overlay.Tick(dt); }
        public void AddBar(AnimalView v, bool enemy) => overlay.AddBar(v, enemy);
        public void RemoveBar(AnimalView v) => overlay.RemoveBar(v);
        /// <summary>Bonds to draw between animals on the board; null hides them.</summary>
        public void ShowBonds(List<(AnimalView A, AnimalView B, BondDef Def, bool Enemy)> links) => overlay.ShowBonds(links);

        // ---- feedback ----
        public void Toast(string s) => toast.Show(s);
        public void Banner(string titleText, string sub, float seconds = 1.3f) => banner.Show(titleText, sub, seconds);
        public void PopGold() => hud.PopGold();
        public void Number(Vector3 at, string s, Color c, float size = 26) => overlay.Number(at, s, c, size);

        // ---- screens ----
        public void Show(ScreenView s) { if (open && open != s) open.Close(); ClearHeld(); tooltip.Hide(); banner.Hide(); open = s; s.Open(); }
        public void CloseScreen() { if (open) open.Close(); open = null; }
        public void ShowHelp(ScreenView from) { help.From = from; Show(help); }
        public void ShowRunHistory() { runs.Show(RunLog.Load()); Show(runs); }
        public void ShowTitle(int best) { title.Show(best); Show(title); }
        public void ShowPause() => Show(pause);
        public void ShowResult(RunState.Payout pay, BattleReport report) { result.Show(pay, report); Show(result); }
        public void ShowDraft(List<RelicDef> relics, bool egg) { draft.Show(relics, egg); Show(draft); }
        public void ShowCollections(Tribe[] chosen) { collections.Show(chosen); Show(collections); }
        public void ShowEnd(bool victory, int wins, int best) { end.Show(victory, wins, best); Show(end); }
    }
}
