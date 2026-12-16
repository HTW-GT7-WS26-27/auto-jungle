using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace AutoJungle
{
    /// <summary>Builds and refreshes every screen. Reads state from <see cref="GameController"/> and calls its public actions.</summary>
    public class GameUI
    {
        readonly GameController game; readonly VisualElement root, world, overlay, hud;
        readonly VisualElement hearts, track, relicRow, traits, bag, bagGrid, inspector, shop, cards, sellZone, battleBar;
        readonly Label gold, battleTitle, enemyName, sellText, toastText, bannerTitle, bannerSub, teamCount;
        readonly VisualElement toast, banner, tooltip, ghost;
        readonly Button reroll, freeze, expand, fight; readonly Button[] speeds = new Button[3];
        VisualElement screen;
        readonly Dictionary<AnimalView, Bar> bars = new Dictionary<AnimalView, Bar>();
        readonly List<FloatText> numbers = new List<FloatText>();
        ItemDef heldItem; bool heldDragging; int toastId, bannerId;

        class Bar { public VisualElement Root, Frame, Hp, Shield, Energy; public int Star; }
        class FloatText { public Label L; public Vector3 At; public float Age = 1, Drift; }

        public ItemDef HeldItem => heldItem;
        public bool HasScreen => screen != null;

        public GameUI(GameController g, VisualElement r)
        {
            game = g; root = r; root.AddToClassList("root");
            world = Box("fill"); root.Add(world);
            overlay = Box("fill"); overlay.pickingMode = PickingMode.Ignore; root.Add(overlay);
            hud = Box("fill"); hud.pickingMode = PickingMode.Ignore; root.Add(hud);

            // top bar
            var top = Box("topbar"); top.pickingMode = PickingMode.Ignore; hud.Add(top);
            var left = Box("row"); top.Add(left);
            hearts = Box("stat"); left.Add(hearts);
            var purse = Box("stat"); purse.Add(new Glyph(Glyph.Kind.Coin, Palette.Gold, 34)); gold = Text("0"); gold.style.marginLeft = 8; purse.Add(gold); left.Add(purse);
            Tip(purse, () => ("Gold", $"After each battle you earn {game.Run.PayoutFor(true).Base} gold, 2 more for winning, and 1 for every 10 you have saved (up to 3)."));
            var mid = Box(); mid.style.alignItems = Align.Center; top.Add(mid);
            var plate = Box("stat"); plate.style.marginRight = 0; plate.style.flexDirection = FlexDirection.Column; mid.Add(plate);
            battleTitle = Text(""); plate.Add(battleTitle); track = Box("track"); plate.Add(track);
            enemyName = Text("", "small"); enemyName.style.color = Palette.Gold; plate.Add(enemyName);
            var right = Box("row"); top.Add(right);
            relicRow = Box("row"); right.Add(relicRow);
            right.Add(Btn("Menu", game.TogglePause));

            traits = Box("traits"); traits.pickingMode = PickingMode.Ignore; hud.Add(traits);
            bag = Box("panel", "bag"); hud.Add(bag); bag.Add(Text("Bag", "small")); bagGrid = Box("bag__grid"); bag.Add(bagGrid);
            inspector = Box("panel", "inspector"); hud.Add(inspector);

            // shop
            shop = Box("panel", "shop"); hud.Add(shop);
            var side = Box("shop__side"); shop.Add(side);
            reroll = Btn("", game.Reroll, "btn--gold", "btn--reroll"); var again = Box("btn__icon"); again.pickingMode = PickingMode.Ignore; reroll.Add(again); freeze = Btn("", game.ToggleFreeze); expand = Btn("", game.Expand, "btn--green");
            side.Add(reroll); side.Add(freeze); side.Add(expand);
            Tip(reroll, () => ("Reroll", "Replace everything in the shop with new offers. Shortcut: R"));
            Tip(freeze, () => ("Freeze", "Keep these offers for the next shop."));
            Tip(expand, () => ("Bigger team", "Let one more animal join the fight."));
            cards = Box("shop__cards"); shop.Add(cards);
            var go = Box("shop__side"); shop.Add(go);
            teamCount = Text("", "h2"); teamCount.style.unityTextAlign = TextAnchor.MiddleCenter; go.Add(teamCount);
            fight = Btn("Fight!", game.StartBattle, "btn--red"); fight.style.fontSize = 36; fight.style.flexGrow = 3; go.Add(fight);
            sellZone = Box("fill", "sellzone"); sellText = Text(""); sellZone.Add(sellText); sellZone.pickingMode = PickingMode.Ignore; shop.Add(sellZone);

            battleBar = Box("battlebar"); battleBar.pickingMode = PickingMode.Ignore; hud.Add(battleBar);
            for (int i = 0; i < 3; i++) { int s = 1 << i; speeds[i] = Btn($"{s}x", () => game.SetSpeed(s)); battleBar.Add(speeds[i]); }

            toast = Box("toast"); toast.pickingMode = PickingMode.Ignore; toastText = Text("", "toast__text"); toast.Add(toastText); root.Add(toast);
            banner = Box("banner"); banner.pickingMode = PickingMode.Ignore; bannerTitle = Text("", "banner__title"); bannerSub = Text("", "banner__sub"); banner.Add(bannerTitle); banner.Add(bannerSub); root.Add(banner);
            ghost = Box("ghost", "hidden"); ghost.pickingMode = PickingMode.Ignore; root.Add(ghost);
            tooltip = Box("tooltip", "hidden"); tooltip.pickingMode = PickingMode.Ignore; root.Add(tooltip);

            world.RegisterCallback<PointerDownEvent>(e => { world.CapturePointer(e.pointerId); game.WorldDown(Viewport(e.position)); });
            world.RegisterCallback<PointerMoveEvent>(e => { MoveGhost(e.position); game.WorldMove(Viewport(e.position), OverShop(e.position)); });
            world.RegisterCallback<PointerUpEvent>(e => { world.ReleasePointer(e.pointerId); game.WorldUp(Viewport(e.position), OverShop(e.position)); });
            root.RegisterCallback<PointerMoveEvent>(e => MoveGhost(e.position), TrickleDown.TrickleDown);
        }

        // ---- helpers ----
        static VisualElement Box(params string[] cls) { var v = new VisualElement(); foreach (var c in cls) v.AddToClassList(c); return v; }
        static Label Text(string s, params string[] cls) { var l = new Label(s); l.style.paddingLeft = l.style.paddingRight = StyleKeyword.Null; l.pickingMode = PickingMode.Ignore; foreach (var c in cls) l.AddToClassList(c); return l; }
        Button Btn(string s, Action a, params string[] cls)
        {
            var b = new Button { text = s }; b.RemoveFromClassList(Button.ussClassName); b.AddToClassList("btn"); foreach (var c in cls) b.AddToClassList(c);
            b.clicked += () => { game.Sfx.Play("click"); a(); }; return b;
        }
        static void Show(VisualElement v, bool on) => v.EnableInClassList("hidden", !on);
        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        Vector2 Viewport(Vector2 p) { var b = root.worldBound; return new Vector2((p.x - b.x) / b.width, 1 - (p.y - b.y) / b.height); }
        Vector2 ToPanel(Vector3 at) { var v = game.Cam.WorldToViewportPoint(at); return new Vector2(v.x * root.layout.width, (1 - v.y) * root.layout.height); }
        bool OverShop(Vector2 p) => game.Phase == Phase.Shop && shop.worldBound.Contains(p);
        VisualElement Pic(string icon, params string[] cls) { var v = Box(cls); v.pickingMode = PickingMode.Ignore; v.style.backgroundImage = Background.FromRenderTexture((RenderTexture)game.Icons.Get(icon)); return v; }
        /// <summary>A model picture inside a UI pack frame.</summary>
        VisualElement Framed(string icon, params string[] cls) { var v = Box(cls); v.Add(Pic(icon, "pic")); return v; }
        static Label Chip(int trait) { var l = Text(GameData.Traits[trait].Name, "chip"); l.style.backgroundColor = Palette.Trait(trait); return l; }
        static VisualElement Stars(int n, float size) { var r = Box("row"); for (int i = 0; i < n; i++) r.Add(new Glyph(Glyph.Kind.Star, Palette.Gold, size)); r.pickingMode = PickingMode.Ignore; return r; }

        void Tip(VisualElement e, Func<(string title, string body)> text)
        {
            e.RegisterCallback<PointerEnterEvent>(_ =>
            {
                var (t, b) = text(); tooltip.Clear(); tooltip.Add(Text(t)); if (!string.IsNullOrEmpty(b)) tooltip.Add(Text(b, "body"));
                Show(tooltip, true); tooltip.style.opacity = 0;
                tooltip.schedule.Execute(() =>
                {
                    var a = e.worldBound; var s = tooltip.layout.size;
                    float x = Mathf.Clamp(a.center.x - s.x / 2, 10, root.layout.width - s.x - 10), y = a.yMin - s.y - 10;
                    if (y < 10) y = a.yMax + 10;
                    tooltip.style.translate = new Translate(x, y); tooltip.style.opacity = 1;
                }).StartingIn(20);
            });
            e.RegisterCallback<PointerLeaveEvent>(_ => Show(tooltip, false));
            e.RegisterCallback<DetachFromPanelEvent>(_ => Show(tooltip, false));
        }

        // ---- refresh ----
        public void Refresh()
        {
            var run = game.Run; bool inRun = run != null && game.Phase != Phase.Title;
            Show(hud, inRun); Show(overlay, inRun);
            if (!inRun) return;
            bool shopping = game.Phase == Phase.Shop;

            hearts.Clear();
            for (int i = 0; i < Mathf.Max(GameData.StartHearts, run.Hearts); i++)
                hearts.Add(new Glyph(Glyph.Kind.Heart, i < run.Hearts ? Palette.Red : Palette.Hex(0x56528A), 36));
            gold.text = run.Gold.ToString();
            battleTitle.text = run.Battle <= GameData.FinalBattle ? $"Battle {run.Battle} of {GameData.FinalBattle}" : $"Endless battle {run.Battle}";
            enemyName.text = run.IsBoss ? "Boss: " + EnemyGen.BossName(run.Battle) : ""; Show(enemyName, run.IsBoss);
            track.Clear();
            for (int b = 1; b <= GameData.FinalBattle; b++)
            {
                var p = Box("pip"); if (EnemyGen.IsBoss(b)) p.AddToClassList("pip--boss");
                if (b - 1 < game.History.Count) p.AddToClassList(game.History[b - 1] ? "pip--won" : "pip--lost");
                else if (b == run.Battle) p.AddToClassList("pip--now");
                track.Add(p);
            }
            relicRow.Clear();
            foreach (var r in run.Relics) { var v = Framed(r.Icon, "relic"); Tip(v, () => (r.Name, r.Description)); relicRow.Add(v); }

            RefreshTraits(); RefreshInspector();
            shop.EnableInClassList("shop--away", !shopping);
            Show(battleBar, game.Phase == Phase.Battle);
            for (int i = 0; i < 3; i++) speeds[i].EnableInClassList("btn--gold", game.Speed == 1 << i);
            Show(bag, shopping && run.Bag.Count > 0);
            bagGrid.Clear();
            foreach (var it in run.Bag) bagGrid.Add(BagItem(it));
            if (shopping) RefreshShop();
        }

        void RefreshTraits()
        {
            traits.Clear();
            var counts = game.Run.TraitCounts;
            foreach (int t in Enumerable.Range(0, counts.Length).Where(i => counts[i] > 0).OrderByDescending(i => GameData.Traits[i].LevelFor(counts[i])).ThenByDescending(i => counts[i]))
            {
                var def = GameData.Traits[t]; int n = counts[t], lv = def.LevelFor(n);
                var row = Box("trait"); if (lv >= 0) row.AddToClassList("trait--on");
                var c = Text(n.ToString(), "trait__count"); c.style.backgroundColor = lv >= 0 ? Palette.Trait(t) : Palette.Hex(0x56528A); row.Add(c);
                var col = Box("trait__text"); col.pickingMode = PickingMode.Ignore; col.Add(Text(def.Name));
                col.Add(Text(string.Join(" / ", def.Steps.Select((s, i) => i == lv ? $"<color=#FFCC00>{s}</color>" : s.ToString())), "trait__steps")); row.Add(col);
                Tip(row, () => (def.Name, TraitText(t, lv))); traits.Add(row);
            }
        }

        static string TraitText(int t, int lv)
        {
            var def = GameData.Traits[t];
            string who = def.TeamWide ? "Whole team" : def.Name + " animals";
            var lines = def.Steps.Select((s, i) => (i == lv ? "<color=#FFCC00>" : "<color=#DCD8F2>") + $"{s} different: {def.Bonus[i].Describe()}</color>");
            var members = GameData.Animals.Where(a => GameData.TraitIndex(a.Tribe) == t || GameData.TraitIndex(a.Role) == t).Select(a => a.Name);
            return $"{who}\n{string.Join("\n", lines)}\n\n{string.Join(", ", members)}";
        }

        VisualElement BagItem(ItemDef it)
        {
            var v = Framed(it.Icon, "item"); if (it == heldItem) v.AddToClassList("item--armed");
            Tip(v, () => (it.Name, it.Mods.Describe() + ".\nDrag it onto an animal, or click it and then click one."));
            v.RegisterCallback<PointerDownEvent>(e =>
            {
                if (heldItem == it) { Hold(null); return; }
                Hold(it); heldDragging = true; MoveGhost(e.position);
                world.CapturePointer(e.pointerId); e.StopPropagation();
            });
            return v;
        }

        void Hold(ItemDef it)
        {
            heldItem = it; heldDragging = false; Show(ghost, it != null);
            if (it != null) ghost.style.backgroundImage = Background.FromRenderTexture((RenderTexture)game.Icons.Get(it.Icon));
            int i = 0; foreach (var c in bagGrid.Children()) c.EnableInClassList("item--armed", it != null && game.Run.Bag[i++] == it);
        }
        public void ClearHeld() => Hold(null);
        /// <summary>True when this release ends a drag that began on a bag item.</summary>
        public bool EndItemDrag() { bool d = heldDragging; heldDragging = false; return d; }
        void MoveGhost(Vector2 p) { if (heldItem != null) ghost.style.translate = new Translate(p.x - 42, p.y - 42); }

        void RefreshShop()
        {
            var run = game.Run;
            reroll.text = run.FreeRerolls > 0 ? $"Free reroll x{run.FreeRerolls}" : $"Reroll ({RunState.RerollCost}g)";
            reroll.EnableInClassList("btn--off", run.FreeRerolls == 0 && run.Gold < RunState.RerollCost);
            freeze.text = run.Frozen ? "Unfreeze" : "Freeze";
            expand.text = run.CapCost < 0 ? "Team at max" : $"Team slot ({run.CapCost}g)";
            expand.EnableInClassList("btn--off", run.CapCost < 0 || run.Gold < run.CapCost);
            teamCount.text = $"Team {run.TeamCount}/{run.Cap}"; teamCount.style.color = run.TeamCount < run.Cap ? Palette.Hex(0xB00E2A) : Palette.Ink;
            fight.EnableInClassList("btn--off", run.TeamCount == 0);
            cards.Clear();
            for (int i = 0; i < run.Offers.Length; i++) cards.Add(AnimalCard(i));
            for (int i = 0; i < run.ItemOffers.Length; i++) cards.Add(ItemCard(i));
            ShowSell(null, false);
        }

        static VisualElement Cost(int c) { var v = Box("card__cost"); v.pickingMode = PickingMode.Ignore; v.Add(new Glyph(Glyph.Kind.Coin, Palette.Gold, 22)); v.Add(Text(c.ToString())); return v; }

        VisualElement AnimalCard(int i)
        {
            var run = game.Run; var d = run.Offers[i]; var card = Box("card");
            if (d == null) { card.AddToClassList("card--sold"); card.pickingMode = PickingMode.Ignore; return card; }
            card.AddToClassList("card--tier" + d.Tier);
            card.EnableInClassList("card--poor", run.Gold < d.Tier);
            int own = run.CopiesOf(d, 1), any = run.Animals.Count(a => a.Def == d); card.EnableInClassList("card--match", any > 0);
            card.Add(Pic(d.Model, "card__pic")); card.Add(Text(d.Name, "card__name"));
            var chips = Box("row"); chips.pickingMode = PickingMode.Ignore; chips.Add(Chip(GameData.TraitIndex(d.Tribe))); chips.Add(Chip(GameData.TraitIndex(d.Role))); card.Add(chips);
            card.Add(Text(d.AbilityName, "small", "soft")); card.Add(Cost(d.Tier));
            if (own > 0) { var s = Stars(Mathf.Min(own, 2), 22); s.AddToClassList("card__own"); card.Add(s); }
            Tip(card, () => ($"{d.Name}: {d.AbilityName}", d.AbilityText + (own == 2 ? "\n<color=#FFCC00>Buying this completes a star upgrade.</color>" : any > 0 ? "\n<color=#FFCC00>You own this one. Three copies merge into a stronger animal.</color>" : "")));
            card.RegisterCallback<ClickEvent>(_ => game.BuyAnimal(i));
            return card;
        }

        VisualElement ItemCard(int i)
        {
            var run = game.Run; var it = run.ItemOffers[i]; var card = Box("card", "card--item");
            if (it == null) { card.AddToClassList("card--sold"); card.pickingMode = PickingMode.Ignore; return card; }
            card.EnableInClassList("card--poor", run.Gold < run.ItemCost(it));
            var pic = Pic(it.Icon, "card__pic"); pic.style.height = pic.style.width = 100; card.Add(pic);
            card.Add(Text(it.Name, "small")); card.Add(Text(it.Mods.Describe(), "card__desc", "soft")); card.Add(Cost(run.ItemCost(it)));
            Tip(card, () => (it.Name, "Goes into your bag. Give it to any animal.")); card.RegisterCallback<ClickEvent>(_ => game.BuyItem(i));
            return card;
        }

        public void ShowSell(OwnedAnimal a, bool hover)
        {
            Show(sellZone, a != null); if (a == null) return;
            sellText.text = $"Drop here to sell {a.Def.Name} for {game.Run.SellValue(a)} gold"; sellZone.style.opacity = hover ? 1 : .94f;
        }

        public void RefreshInspector()
        {
            var v = game.Selected; Show(inspector, v != null && v.Spec != null); if (v == null || v.Spec == null) return;
            inspector.Clear(); var run = game.Run; var s = v.Spec; var own = v.Owned; var d = s.Def;
            var head = Box("row"); inspector.Add(head); head.Add(Framed(d.Model, "inspector__pic"));
            var col = Box(); head.Add(col); col.Add(Text(s.Boss ? EnemyGen.BossName(run.Battle) : d.Name, "h2")); col.Add(Stars(s.Star, 28));
            var chips = Box("row"); chips.Add(Chip(GameData.TraitIndex(d.Tribe))); chips.Add(Chip(GameData.TraitIndex(d.Role))); col.Add(chips);

            var counts = own != null ? run.TraitCounts : BattleSim.CountTraits(run.Enemies.Select(e => e.Def));
            var m = BattleSim.TotalMods(s, own != null && !own.OnBoard ? new int[counts.Length] : counts, own != null ? run.TeamMods : null);
            void Line(string a, string b) { var l = Box("statline"); l.Add(Text(a, "soft")); l.Add(Text(b)); inspector.Add(l); }
            Line("Health", $"{BattleSim.MaxHpOf(s, m):0}"); Line("Attack", $"{BattleSim.AtkOf(s, m):0}");
            Line("Attacks per second", $"{(1 + m.Haste) / d.Interval:0.00}"); Line("Reach", d.Melee ? "Melee" : "Ranged");
            if (s.Train > 0) Line("Training", $"{s.Train} of {GameData.MaxTrain}");
            var ab = Box("ability"); ab.Add(Text(d.AbilityName)); ab.Add(Text(d.AbilityText, "body")); inspector.Add(ab);

            var items = Box("row"); inspector.Add(items);
            for (int i = 0; i < (own != null ? GameData.MaxItems : s.Items.Count); i++)
            {
                if (i >= s.Items.Count) { var e = Box("item"); e.style.opacity = .5f; Tip(e, () => ("Empty item slot", "Drag an item here from your bag, onto the animal.")); items.Add(e); continue; }
                var it = s.Items[i]; var pic = Framed(it.Icon, "item"); Tip(pic, () => (it.Name, it.Mods.Describe())); items.Add(pic);
            }
            if (own == null || game.Phase != Phase.Shop) return;
            int cost = run.TrainCost(own);
            var train = Btn(cost < 0 ? "Fully trained" : $"Train +12% stats ({cost}g)", game.TrainSelected, "btn--green"); train.EnableInClassList("btn--off", cost < 0 || run.Gold < cost);
            inspector.Add(train); inspector.Add(Btn($"Sell for {run.SellValue(own)}g", game.SellSelected, "btn--red"));
        }

        // ---- feedback ----
        public void Toast(string s) { toastText.text = s; toast.AddToClassList("toast--on"); int id = ++toastId; toast.schedule.Execute(() => { if (id == toastId) toast.RemoveFromClassList("toast--on"); }).StartingIn(1900); }
        public void Banner(string title, string sub, long ms = 1300)
        {
            bannerTitle.text = title; bannerSub.text = sub; banner.AddToClassList("banner--on"); int id = ++bannerId;
            banner.schedule.Execute(() => { if (id == bannerId) banner.RemoveFromClassList("banner--on"); }).StartingIn(ms);
        }

        public void PopGold() { gold.style.scale = new Scale(Vector2.one * 1.4f); gold.schedule.Execute(() => gold.style.scale = new Scale(Vector2.one)).StartingIn(120); }

        public void Number(Vector3 at, string s, Color c, float size = 26)
        {
            var n = numbers.Find(x => x.Age >= 1);
            if (n == null) { n = new FloatText { L = Text("", "number") }; numbers.Add(n); overlay.Add(n.L); }
            n.L.text = s; n.L.style.color = c; n.L.style.fontSize = size; n.Age = 0; n.Drift = UnityEngine.Random.Range(-28f, 28f);
            n.At = at + Vector3.up * .5f; n.L.style.display = DisplayStyle.Flex; n.L.BringToFront();
        }

        public void AddBar(AnimalView v, bool enemy)
        {
            var b = new Bar { Root = Box("bar"), Frame = Box("bar__frame"), Hp = Box("bar__hp"), Shield = Box("bar__shield"), Energy = Box("bar__energy"), Star = -1 };
            if (enemy) b.Root.AddToClassList("bar--enemy");
            b.Frame.Add(b.Hp); b.Frame.Add(b.Energy); b.Frame.Add(b.Shield); b.Root.Add(Box("row")); b.Root.Add(b.Frame);
            foreach (var e in b.Root.Query().ToList()) e.pickingMode = PickingMode.Ignore;
            b.Root.style.display = DisplayStyle.None; overlay.Add(b.Root); bars[v] = b;
        }
        public void RemoveBar(AnimalView v) { if (bars.Remove(v, out var b)) b.Root.RemoveFromHierarchy(); }

        /// <summary>Follows the animals each frame. Call after the camera has moved.</summary>
        public void TickOverlay(float dt)
        {
            foreach (var (v, b) in bars)
            {
                bool battle = v.Unit != null, on = v && v.gameObject.activeSelf && (!battle || v.Unit.Alive) && game.Phase != Phase.Title;
                b.Root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) continue;
                var p = ToPanel(v.transform.position + Vector3.up * (v.Height + (v.Dragging ? .5f : 0))); b.Root.style.translate = new Translate(p.x - 46, p.y - 42);
                if (b.Star != v.Spec.Star) { b.Star = v.Spec.Star; var s = b.Root[0]; s.Clear(); s.Add(Stars(b.Star, 20)); }
                b.Frame.style.visibility = battle ? Visibility.Visible : Visibility.Hidden; if (!battle) continue;
                float full = Mathf.Max(v.Unit.MaxHp, v.Unit.Hp + v.Unit.Shield);
                b.Hp.style.width = Length.Percent(100 * v.Unit.Hp / full); b.Shield.style.left = 3 + 86 * v.Unit.Hp / full; b.Shield.style.width = 86 * v.Unit.Shield / full;
                b.Energy.style.width = Length.Percent(Mathf.Clamp(100 * v.Unit.Energy / v.Spec.Def.EnergyCost, 0, 100));
            }
            foreach (var n in numbers)
            {
                if (n.Age >= 1) continue;
                n.Age += dt / .8f; if (n.Age >= 1) { n.L.style.display = DisplayStyle.None; continue; }
                var p = ToPanel(n.At); float rise = 1 - (1 - n.Age) * (1 - n.Age);
                n.L.style.translate = new Translate(p.x - 20 + n.Drift * rise, p.y - 20 - 70 * rise); n.L.style.opacity = Mathf.Clamp01((1 - n.Age) * 3);
                n.L.style.scale = new Scale(Vector2.one * (1 + .5f * Mathf.Clamp01(1 - n.Age * 6)));
            }
        }

        // ---- screens ----
        VisualElement Open(bool dim)
        {
            CloseScreen(); ClearHeld(); Show(tooltip, false); bannerId++; banner.RemoveFromClassList("banner--on");
            screen = Box("fill", "screen"); if (dim) screen.AddToClassList("dim"); root.Insert(root.IndexOf(toast), screen);
            var s = screen; s.schedule.Execute(() => s.AddToClassList("screen--on")).StartingIn(20); return screen;
        }
        public void CloseScreen() { if (screen == null) return; var s = screen; screen = null; s.pickingMode = PickingMode.Ignore; s.Query().ForEach(e => e.pickingMode = PickingMode.Ignore); s.RemoveFromClassList("screen--on"); s.schedule.Execute(s.RemoveFromHierarchy).StartingIn(300); }

        public void ShowTitle(int best)
        {
            var s = Open(false); s.Add(Text("AutoJungle", "title__name")); s.Add(Text("Build a team of animals. Outlast twelve battles.", "title__tag"));
            s.Add(Btn("Start run", game.StartRun, "btn--red", "btn--big")); var row = Box("row"); s.Add(row);
            row.Add(Btn("How to play", () => ShowHelp(() => ShowTitle(best)))); if (!Application.isEditor) row.Add(Btn("Quit", Application.Quit));
            if (best > 0) { var b = Text($"Most battles won in a run: {best}", "title__tag"); b.style.marginBottom = 0; b.style.marginTop = 12; s.Add(b); }
        }

        void ShowHelp(Action back)
        {
            var p = Box("panel", "modal"); Open(true).Add(p); p.Add(Text("How to play", "h1"));
            foreach (var t in new[]
            {
                "<b>Buy animals</b> with gold. Each has a tribe and a role; field two or more different animals that share one to switch on its synergy.",
                "<b>Place your team</b> by dragging. The front row meets the enemy first. You can see the enemy line-up before you fight.",
                "<b>Upgrade</b> by collecting three copies of an animal to raise its star, or select one and pay to train it.",
                "<b>Give items</b> by dragging them from your bag onto an animal. Each can hold two.",
                "<b>Fight!</b> Animals act on their own. They gain energy as they fight and use their ability when it is full.",
                "<b>Survive.</b> Every battle is harder than the last. A loss costs a heart; beat the boss of battle 12 to win the run. Winning an even-numbered battle also earns a relic.",
            }) { var l = Text(t, "body"); l.style.fontSize = 21; l.style.marginBottom = 12; l.style.width = Length.Percent(100); p.Add(l); }
            p.Add(Btn("Got it", back, "btn--green"));
        }

        public void ShowPause()
        {
            var p = Box("panel", "modal"); Open(true).Add(p); p.Add(Text("Paused", "h1"));
            void Slide(string n, float v, Action<float> set) { var s = new Slider(n, 0, 1) { value = v }; s.AddToClassList("slider"); s.RegisterValueChangedCallback(e => set(e.newValue)); p.Add(s); }
            Slide("Music", game.Sfx.MusicVolume, v => game.Sfx.MusicVolume = v); Slide("Sounds", game.Sfx.SfxVolume, v => { game.Sfx.SfxVolume = v; game.Sfx.Play("click"); });
            p.Add(Btn("Resume", game.TogglePause, "btn--green", "btn--big")); p.Add(Btn("How to play", () => ShowHelp(ShowPause)));
            var row = Box("row"); p.Add(row); row.Add(Btn("Restart run", game.StartRun)); row.Add(Btn("Quit to title", game.ToTitle, "btn--red"));
        }

        public void ShowResult(bool won, RunState.Payout pay, List<Unit> team)
        {
            var p = Box("panel", "modal"); Open(true).Add(p); p.Add(Text(won ? "Victory!" : "Defeated", "h1"));
            if (!won) p.Add(Text(game.Run.Hearts == 1 ? "You lost a heart. Only one left." : $"You lost a heart. {game.Run.Hearts} left.", "soft"));
            var list = Box(); list.style.width = Length.Percent(100); list.style.marginTop = 14; p.Add(list);
            float max = Mathf.Max(1, team.Max(u => u.DamageDone));
            foreach (var u in team.OrderByDescending(u => u.DamageDone))
            {
                var r = Box("score"); r.Add(Pic(u.Def.Model, "score__pic")); var t = Box("score__track"); var f = Box("score__fill"); f.style.width = Length.Percent(100 * u.DamageDone / max); t.Add(f); r.Add(t);
                var n = Text($"{u.DamageDone:0} damage" + (u.HealingDone > 0 ? $", {u.HealingDone:0} healed" : ""), "small"); n.style.width = 230; r.Add(n); list.Add(r);
            }
            var row = Box("row"); row.style.marginTop = 12; p.Add(row); row.Add(new Glyph(Glyph.Kind.Coin, Palette.Gold, 34)); row.Add(Text($" +{pay.Total} gold", "h2"));
            p.Add(Text($"{pay.Base} income" + (pay.Win > 0 ? $", {pay.Win} for winning" : "") + (pay.Interest > 0 ? $", {pay.Interest} interest" : "") + (pay.Relics > 0 ? $", {pay.Relics} from relics" : ""), "soft", "small"));
            var b = Btn("Continue", game.AfterResult, "btn--green", "btn--big"); b.style.marginTop = 14; p.Add(b);
        }

        public void ShowDraft(List<RelicDef> choices)
        {
            var s = Open(true); s.Add(Text("Choose a relic", "banner__title")); s.Add(Text("It lasts for the rest of the run.", "banner__sub"));
            var row = Box("row"); row.style.marginTop = 34; row.style.alignItems = Align.Stretch; s.Add(row);
            foreach (var r in choices)
            {
                var c = Box("relic-card"); c.Add(Pic(r.Icon, "relic-card__pic")); c.Add(Text(r.Name, "h2")); c.Add(Text(r.Description, "body"));
                c.RegisterCallback<ClickEvent>(_ => game.PickRelic(r)); row.Add(c);
            }
        }

        public void ShowEnd(bool victory, int wins, int best)
        {
            var p = Box("panel", "modal"); var s = Open(true); s.Add(p); p.Add(Text(victory ? "You rule the jungle!" : "Run over", "h1"));
            p.Add(Text($"Battles won: {wins}. Best run: {best}.", "soft"));
            var row = Box("row"); row.style.marginTop = row.style.marginBottom = 16; p.Add(row);
            foreach (var a in game.Run.Team) { var c = Box(); c.style.alignItems = Align.Center; c.Add(Pic(a.Def.Model, "end__pic")); c.Add(Stars(a.Star, 22)); c.style.flexShrink = 1; row.Add(c); }
            if (victory) p.Add(Btn("Keep going: endless", game.ContinueEndless, "btn--gold", "btn--big"));
            p.Add(Btn("New run", game.StartRun, "btn--green", "btn--big")); p.Add(Btn("Title screen", game.ToTitle));
        }
    }
}
