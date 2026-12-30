using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AutoJungle
{
    public enum Phase { Title, Shop, Battle, Result, Draft, Ended }

    /// <summary>Owns the game's phase, connects the rules (RunState, BattleSim) to the scene and UI.</summary>
    public class GameController : MonoBehaviour
    {
        [SerializeField] AssetCatalog catalog;
        [SerializeField] Camera cam;
        [SerializeField] CameraRig rig;
        [SerializeField] Light sun;
        [SerializeField] GameUI ui;
        [SerializeField] Sfx sfx;
        [SerializeField] Effects effects;
        [SerializeField] Arena arena;
        [Tooltip("Animals are placed under this")] [SerializeField] Transform animals;
        [Tooltip("The dancers on the title screen")] [SerializeField] GameObject titleCast;

        public RunState Run { get; private set; }
        public Phase Phase { get; private set; }
        public bool Paused { get; private set; }
        public int Speed { get; private set; } = 1;
        public AnimalView Selected { get; private set; }
        /// <summary>The shop animal shown in the inspector, or null.</summary>
        public AnimalDef InspectedOffer => Phase == Phase.Shop && inspected >= 0 ? Run.Offers[inspected] : null;
        public int InspectedIndex => InspectedOffer != null ? inspected : -1;
        public BattleSim Sim { get; private set; }
        public GameUI UI => ui;
        public Sfx Sfx => sfx;
        public AssetCatalog Catalog => catalog;
        public Camera Cam => cam;
        /// <summary>Win or loss of each battle fought, oldest first.</summary>
        public readonly List<bool> History = new List<bool>();

        Material sky;
        readonly Dictionary<OwnedAnimal, AnimalView> mine = new Dictionary<OwnedAnimal, AnimalView>();
        readonly List<AnimalView> enemies = new List<AnimalView>();
        /// <summary>Helpers made during the battle under way.</summary>
        readonly List<AnimalView> summoned = new List<AnimalView>();
        readonly Dictionary<Unit, AnimalView> fighters = new Dictionary<Unit, AnimalView>();
        float tickDebt, endDelay; bool lastWon; AnimalView dragged; bool moved; Vector2 downAt;
        int inspected = -1, draggedOffer = -1, draggedItem = -1;

        /// <summary>Player setting: a click on a shop animal buys it. Otherwise a click shows its details and dragging it out buys it.</summary>
        public bool ClickToBuy
        {
            get => PlayerPrefs.GetInt("aj.clickToBuy", 0) == 1;
            set { PlayerPrefs.SetInt("aj.clickToBuy", value ? 1 : 0); inspected = -1; UI.Refresh(); }
        }

        void Start()
        {
            // A copy, so that changing the sky leaves the material asset alone.
            sky = new Material(RenderSettings.skybox); RenderSettings.skybox = sky;
            ui.Init(); ToTitle(); rig.Snap();
        }

        void OnDestroy() => Time.timeScale = 1;

        // ---- phases ----
        void SetPhase(Phase p)
        {
            Phase = p; ApplyTime();
            rig.Set(p == Phase.Title ? CameraRig.Pose.Title : p == Phase.Shop ? CameraRig.Pose.Shop : CameraRig.Pose.Battle);
            arena.ShowMarkers(false, -1);
            ApplyMood(Run == null || p == Phase.Title ? 0 : Palette.SkyFor(Run.Battle));
        }

        void ApplyTime() => Time.timeScale = Paused ? 0 : Phase == Phase.Battle ? Speed : 1;

        void ApplyMood(int i)
        {
            sky.mainTexture = catalog.Skies[i]; sun.color = Palette.Hex(Palette.Skies[i].Sun); var ambient = Palette.Hex(Palette.Skies[i].Ambient);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(ambient, Color.white, .25f) * .95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(ambient, Palette.Cream, .5f) * .75f;
            RenderSettings.ambientGroundColor = Palette.Clay * .5f;
        }

        public void ToTitle()
        {
            // Leaving mid-run suspends it. Battles and results saved themselves when they happened.
            bool suspended = Run != null && Phase != Phase.Ended;
            if (suspended && Phase == Phase.Shop) SaveRun(RunSave.Stage.Shop);
            ClearAll(); Run = null; Paused = false; Sfx.Ducked = false; SetPhase(Phase.Title); ShowBonds();
            titleCast.SetActive(true);
            UI.Refresh(); UI.ShowTitle(PlayerPrefs.GetInt("aj.best", 0));
            if (suspended) UI.Toast("Run saved. Continue it from here whenever you like");
        }

        /// <summary>The two collections chosen last, remembered between sessions.</summary>
        public Tribe[] SavedCollections
        {
            get
            {
                var saved = PlayerPrefs.GetString("aj.collections", "0,1").Split(',').Select(x => int.TryParse(x, out int i) ? i : -1)
                    .Where(i => i >= 0 && i < GameData.CollectionCount).Distinct().Select(i => (Tribe)i).ToArray();
                return saved.Length == GameData.CollectionsPerRun ? saved : new[] { Tribe.Homestead, Tribe.Woodland };
            }
            set => PlayerPrefs.SetString("aj.collections", string.Join(",", value.Select(t => (int)t)));
        }

        /// <summary>From the title: pick the collections, then start.</summary>
        public void ChooseCollections() => UI.ShowCollections(SavedCollections);
        public void StartRun(Tribe[] collections) { SavedCollections = collections; StartRun(); }
        /// <summary>Restart and New Run reuse the last collections.</summary>
        public void StartRun() => StartRun(System.Environment.TickCount);
        public void StartRun(int seed)
        {
            RunSave.Delete();
            ClearAll(); Paused = false; Sfx.Ducked = false; History.Clear(); Speed = 1;
            Run = new RunState(seed, SavedCollections); Run.Merged += OnMerged; logId = null;
            UI.CloseScreen(); EnterShop(); Sfx.Play("start");
            UI.Banner("Battle 1", ClickToBuy ? "Buy a few animals, then fight" : "Drag a few animals onto the green, then fight");
        }

        /// <summary>Picks up the suspended run where it was left: in the shop, replaying the battle that was under way, or right after a battle.</summary>
        public void ContinueRun()
        {
            var save = RunSave.Load(); RunState run = null;
            try { run = save?.Restore(); }
            catch (System.Exception e) { Debug.LogWarning($"AutoJungle: the suspended run no longer fits the game ({e.Message})."); }
            if (run == null) { RunSave.Delete(); ToTitle(); Deny("The saved run could not be loaded"); return; }

            ClearAll(); Paused = false; Sfx.Ducked = false; History.Clear(); History.AddRange(save.History); Speed = Mathf.Max(1, save.Speed);
            Run = run; Run.Merged += OnMerged; logId = string.IsNullOrEmpty(save.LogId) ? null : save.LogId;
            UI.CloseScreen(); Sfx.Play("start");
            switch (save.At)
            {
                case RunSave.Stage.Battle: EnterShop(); BeginBattle(save.BattleSeed); break;
                case RunSave.Stage.Result: lastWon = save.LastWon; Sync(); SetPhase(Phase.Result); UI.Refresh(); AfterResult(); break;
                default: EnterShop(); UI.Banner("Welcome back", $"Battle {Run.Battle}", 1.2f); break;
            }
        }

        /// <summary>This run's entry in the run history, once it has one. An endless run updates it when it finally ends.</summary>
        string logId;
        /// <summary>The seed of the battle under way, kept so a suspended battle replays the same way.</summary>
        int battleSeed;
        bool saveDue;

        void SaveRun(RunSave.Stage stage)
        {
            if (Run == null) return;
            var save = RunSave.From(Run); save.At = stage; save.BattleSeed = battleSeed; save.LastWon = lastWon; save.Speed = Speed; save.LogId = logId; save.History = History.ToList();
            save.Write(); saveDue = false;
        }

        // Closing the game while shopping keeps the latest purchases.
        void OnApplicationQuit() { if (Run != null && Phase == Phase.Shop) SaveRun(RunSave.Stage.Shop); }
        void OnApplicationPause(bool paused) { if (paused) OnApplicationQuit(); }

        void EnterShop()
        {
            inspected = -1; SetPhase(Phase.Shop); ClearBattle(); Sync(); SpawnEnemies(); ShowBonds(); UI.Refresh();
        }

        AnimalView Spawn(AnimalDef d) => Instantiate(catalog.Animal(d.Model), animals);

        void SpawnEnemies()
        {
            foreach (var e in Run.Enemies)
            {
                var v = Spawn(e.Def); v.Spec = e; v.SetSize(e.Star, e.Boss);
                var p = BattleSim.CellPos(e.Cell, 1); v.Target = new Vector3(p.x, Arena.Floor, p.y); v.Facing = Vector3.back; v.Snap(); v.Pop(-.6f);
                enemies.Add(v); UI.AddBar(v, true);
            }
        }

        void Remove(AnimalView v) { if (Selected == v) Selected = null; UI.RemoveBar(v); Destroy(v.gameObject); }
        void ClearBattle()
        {
            foreach (var v in enemies.Concat(summoned)) Remove(v);
            enemies.Clear(); summoned.Clear(); fighters.Clear(); Sim = null; effects.Clear(); effects.ShowZones(null);
        }
        void ClearAll()
        {
            ClearBattle(); foreach (var v in mine.Values) Remove(v); mine.Clear(); titleCast.SetActive(false); dragged = null; Selected = null; inspected = -1; CancelOffer(); CancelItemOffer();
        }

        /// <summary>Makes the scene match the owned animals.</summary>
        void Sync()
        {
            foreach (var gone in mine.Keys.Where(a => !Run.Animals.Contains(a)).ToList()) { Remove(mine[gone]); mine.Remove(gone); }
            foreach (var a in Run.Animals)
            {
                if (!mine.TryGetValue(a, out var v) || v.Gone)
                {
                    if (v) Remove(v);
                    v = Spawn(a.Def); v.Owned = a;
                    v.Target = Arena.SlotPos(a.Slot); v.Snap(); v.Pop(-.5f); mine[a] = v; UI.AddBar(v, false);
                }
                v.Spec = a.ToSpec(); v.Unit = null; v.SetSize(a.Star, false); v.Facing = Vector3.forward; v.Play("idle");
                if (v != dragged) v.Target = Arena.SlotPos(a.Slot);
            }
            ShowBonds(); saveDue = true;
        }

        /// <summary>Draws the bonds of both teams while shopping, where they help with placing animals.</summary>
        void ShowBonds()
        {
            if (Run == null || Phase != Phase.Shop) { UI.ShowBonds(null); return; }
            var links = new List<(AnimalView, AnimalView, BondDef, bool)>();
            var mineAt = mine.Where(m => m.Key.OnBoard && Run.Animals.Contains(m.Key)).ToDictionary(m => m.Key.Slot, m => m.Value);
            foreach (var b in Run.TeamBonds) links.Add((mineAt[b.CellA], mineAt[b.CellB], b.Def, false));
            var foeAt = enemies.ToDictionary(v => v.Spec.Cell);
            foreach (var b in BattleSim.BondsOf(Run.Enemies)) if (foeAt.ContainsKey(b.CellA) && foeAt.ContainsKey(b.CellB)) links.Add((foeAt[b.CellA], foeAt[b.CellB], b.Def, true));
            UI.ShowBonds(links);
        }

        // ---- shop actions ----
        bool Shopping => Phase == Phase.Shop && !Paused;
        void Deny(string why) { Sfx.Play("deny"); UI.Toast(why); }
        void Changed() { Sync(); UI.Refresh(); }

        public void BuyAnimal(int i)
        {
            if (!Shopping) return;
            var why = Run.WhyNotBuy(i); if (why != null) { Deny(why); return; }
            Bought(Run.Buy(i));
        }

        void Bought(OwnedAnimal a)
        {
            Sfx.Play("buy"); Changed(); UI.PopGold();
            var v = mine[a]; v.Hop(); v.Play("positive"); effects.Burst(v.Centre, Palette.Tier(a.Def.Tier)); Select(v);
        }

        /// <summary>A shop animal was clicked.</summary>
        public void ClickOffer(int i)
        {
            if (ClickToBuy) { BuyAnimal(i); return; }
            if (!Shopping || Run.Offers[i] == null) return;
            Sfx.Play("click"); Selected = null; inspected = inspected == i ? -1 : i; UI.Refresh();
        }

        // ---- dragging an animal out of the shop ----
        public void DragOffer(int i)
        {
            if (!Shopping || ClickToBuy || Run.Offers[i] == null) return;
            var why = Run.WhyNotBuy(i); if (why != null) { Deny(why); return; }
            draggedOffer = i; Selected = null; inspected = i; Sfx.Play("pick"); UI.Refresh(); UI.Carry(Run.Offers[i]);
        }

        public void MoveOffer(Vector2 vp, bool overShop)
        {
            if (draggedOffer >= 0) arena.ShowMarkers(true, overShop ? -1 : Arena.SlotAt(GroundAt(vp)));
        }

        public void DropOffer(Vector2 vp, bool overShop)
        {
            int i = draggedOffer; if (i < 0) return;
            CancelOffer(); if (!Shopping || overShop) return;
            int slot = Arena.SlotAt(GroundAt(vp)); if (slot < 0) { Deny("Drop it on one of the circles to buy it"); return; }
            var why = Run.WhyNotBuyInto(i, slot); if (why != null) { Deny(why); return; }
            Bought(Run.BuyInto(i, slot));
        }

        void CancelOffer() { if (draggedOffer < 0) return; draggedOffer = -1; arena.ShowMarkers(false, -1); UI.Carry((AnimalDef)null); }

        void OnMerged(OwnedAnimal a)
        {
            Sync(); var v = mine[a]; Sfx.Play("merge"); v.Pop(.6f); effects.Confetti(v.Centre); effects.Shockwave(v.transform.position, 2.4f, Palette.Gold, .6f);
            UI.Banner(a.Def.Name, a.Star == 3 ? "Reached three stars!" : "Reached two stars!", 1.2f);
        }

        // ---- dragging an item out of the shop ----
        /// <summary>A shop item was clicked: items are bought only by dragging, so say how.</summary>
        public void ClickItemOffer(int i) { if (Shopping && Run.ItemOffers[i] != null) UI.Toast("Drag the item onto one of your animals to buy it"); }

        public void DragItemOffer(int i)
        {
            if (!Shopping || Run.ItemOffers[i] == null) return;
            var why = Run.WhyNotBuyItem(i); if (why != null) { Deny(why); return; }
            CancelOffer(); UI.ClearHeld(); draggedItem = i; Sfx.Play("pick"); UI.Carry(Run.ItemOffers[i]);
        }

        /// <summary>A dragged shop item was let go, over an empty item slot of <paramref name="slotOwner"/> or else wherever the pointer is.</summary>
        public void DropItemOffer(Vector2 vp, bool overShop, OwnedAnimal slotOwner)
        {
            int i = draggedItem; if (i < 0) return;
            CancelItemOffer(); if (!Shopping) return;
            AnimalView target = null; if (slotOwner != null) mine.TryGetValue(slotOwner, out target); else if (!overShop) target = PickAt(vp);
            if (!target || target.Owned == null) { if (!overShop) Deny("Drop it on one of your animals to buy it"); return; }
            var why = Run.WhyNotBuyItem(i, target.Owned); if (why != null) { Deny(why); return; }
            Run.BuyItem(i, target.Owned); UI.PopGold(); Equipped(target);
        }

        void CancelItemOffer() { if (draggedItem < 0) return; draggedItem = -1; UI.Carry((ItemDef)null); }

        public void Reroll() { if (!Shopping) return; CancelOffer(); CancelItemOffer(); if (Run.Reroll()) { inspected = -1; Sfx.Play("reroll"); UI.Refresh(); UI.PopGold(); } else Deny(Run.Blocked ?? "Not enough gold"); }
        public void ToggleFreeze() { if (!Shopping) return; Run.Frozen = !Run.Frozen; Sfx.Play("freeze"); UI.Refresh(); }
        public void Expand()
        {
            if (!Shopping) return;
            if (Run.ExpandCap()) { Sfx.Play("train"); UI.Refresh(); UI.PopGold(); UI.Toast($"Your team can now hold {Run.Cap} animals"); }
            else Deny(Run.Blocked ?? (Run.CapCost < 0 ? "Your team is at its largest" : "Not enough gold"));
        }

        public void TrainSelected()
        {
            if (!Shopping || !Selected || Selected.Owned == null) return;
            if (!Run.Train(Selected.Owned)) { Deny(Run.Blocked ?? (Run.TrainCost(Selected.Owned) < 0 ? "Already fully trained" : "Not enough gold")); return; }
            var v = Selected; Sfx.Play("train"); Changed(); UI.PopGold(); v.Pop(.35f); v.Play("eat"); v.Hop(.6f); effects.Burst(v.Centre, Palette.Grass, 14);
        }

        public void SellSelected() { if (Shopping && Selected && Selected.Owned != null) Sell(Selected); }
        void Sell(AnimalView v) { effects.Burst(v.Centre, Palette.Gold, 14); Run.Sell(v.Owned); Sfx.Play("sell"); Changed(); UI.PopGold(); }

        void Select(AnimalView v) { Selected = v; inspected = -1; UI.RefreshSelection(); }

        // ---- pointer on the scene ----
        AnimalView PickAt(Vector2 vp)
        {
            var ray = cam.ViewportPointToRay(vp); AnimalView best = null; float bd = float.MaxValue;
            foreach (var v in mine.Values.Concat(enemies))
            {
                if (!v.gameObject.activeSelf) continue;
                float along = Vector3.Dot(v.Centre - ray.origin, ray.direction), off = Vector3.Distance(ray.GetPoint(along), v.Centre);
                if (off < v.Height * .55f && along < bd) { bd = along; best = v; }
            }
            return best;
        }
        Vector3 GroundAt(Vector2 vp) { var ray = cam.ViewportPointToRay(vp); return ray.GetPoint((Arena.Floor - ray.origin.y) / ray.direction.y); }

        public void WorldDown(Vector2 vp)
        {
            if (Paused || Phase != Phase.Shop && Phase != Phase.Battle) return;
            var v = PickAt(vp);
            if (UI.HeldItem != null && Phase == Phase.Shop) { GiveHeld(v); return; }
            Select(v); downAt = vp; moved = false;
            if (v && v.Owned != null && Phase == Phase.Shop) dragged = v;
        }

        public void WorldMove(Vector2 vp, bool overShop)
        {
            if (!dragged) return;
            if (!moved && (vp - downAt).magnitude < .008f) return;
            if (!moved) Sfx.Play("pick");
            moved = true; dragged.Dragging = true;
            var p = GroundAt(vp); dragged.Target = new Vector3(p.x, Arena.Floor, p.z);
            arena.ShowMarkers(true, overShop ? -1 : Arena.SlotAt(p)); UI.ShowSell(dragged.Owned, overShop);
        }

        public void WorldUp(Vector2 vp, bool overShop)
        {
            if (!dragged) return;
            var v = dragged; dragged = null; v.Dragging = false; arena.ShowMarkers(false, -1); UI.ShowSell(null, false);
            if (!moved || Phase != Phase.Shop) return;
            if (overShop) { Sell(v); return; }
            int slot = Arena.SlotAt(v.Target);
            if (slot >= 0 && !Run.Move(v.Owned, slot)) Deny($"Your team is full ({Run.Cap}). Buy a team slot or swap");
            else if (slot >= 0) { Sfx.Play("place"); v.Pop(-.25f); }
            Changed();
        }

        /// <summary>A dragged item was let go. Over nothing, it stays in hand so the next click can place it.</summary>
        public void DropItem(Vector2 vp, bool overShop, OwnedAnimal slotOwner)
        {
            if (slotOwner != null && mine.TryGetValue(slotOwner, out var v)) { GiveHeld(v); return; }
            var over = PickAt(vp); if (over && over.Owned != null && !overShop) GiveHeld(over);
        }

        void GiveHeld(AnimalView v)
        {
            var item = UI.HeldItem; UI.ClearHeld();
            if (!v || v.Owned == null) return;
            if (!Run.Equip(item, v.Owned)) { Deny("That animal has no free item slot"); return; }
            Equipped(v);
        }

        void Equipped(AnimalView v) { Sfx.Play("equip"); Selected = v; inspected = -1; Changed(); v.Pop(.35f); effects.Burst(v.Centre, Palette.Blue, 14); }

        // ---- battle ----
        public void StartBattle()
        {
            if (!Shopping) return;
            if (Run.TeamCount == 0) { Deny("Put at least one animal on the green"); return; }
            if (Run.MustSell) { Deny(Run.Blocked); return; }
            CancelOffer(); CancelItemOffer(); UI.ClearHeld(); if (dragged) { dragged.Dragging = false; dragged = null; } Sync();
            BeginBattle(Run.Rng.Next());
        }

        void BeginBattle(int seed)
        {
            battleSeed = seed; SaveRun(RunSave.Stage.Battle);
            Sim = Run.StartBattle(seed); tickDebt = 0; endDelay = 0; fighters.Clear();
            foreach (var u in Sim.Units)
            {
                var v = u.Side == 0 ? mine[u.Spec.Owner] : enemies.Find(e => e.Spec == u.Spec);
                v.Unit = u; fighters[u] = v;
            }
            Selected = null; SetPhase(Phase.Battle); ShowBonds(); Sfx.Play(Run.IsBoss ? "boss" : "fight"); UI.Refresh();
            UI.Banner(Run.IsBoss ? EnemyGen.BossName(Run.Battle) : $"Battle {Run.Battle}", "Fight!", .9f);
        }

        public void SetSpeed(int s) { Speed = s; ApplyTime(); UI.Refresh(); }

        void Update()
        {
            if (saveDue && Run != null && Phase == Phase.Shop) SaveRun(RunSave.Stage.Shop);
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) TogglePause();
                if (k.rKey.wasPressedThisFrame) Reroll();
            }
            if (Phase != Phase.Battle || Paused) return;
            if (Sim.Winner < 0)
            {
                tickDebt += Mathf.Min(Time.deltaTime, .25f);
                while (tickDebt >= BattleSim.Dt && Sim.Winner < 0) { tickDebt -= BattleSim.Dt; Sim.Tick(); }
                foreach (var e in Sim.Events) Draw(e);
                Sim.Events.Clear();
                foreach (var (u, v) in fighters)
                {
                    if (!u.Alive) continue;
                    if (u.Moving) Sfx.Play("step", .22f);
                    v.Target = new Vector3(u.Pos.x, Arena.Floor, u.Pos.y);
                    if (u.Target != null && !u.Def.Fixed) { var d = u.Target.Pos - u.Pos; v.Facing = new Vector3(d.x, 0, d.y); }
                    v.Play(u.Disabled ? "static" : u.Moving ? (u.Def.Speed > 3 ? "run" : "walk") : "idle");
                    v.Ghost = u.Has(St.Hidden);
                    if (u.Has(St.Frozen)) v.Flash(Palette.Hex(0x9ADCF5), .55f);
                }
                effects.ShowZones(Sim.Zones);
                if (Sim.Winner >= 0) BattleOver();
            }
            else if ((endDelay -= Time.unscaledDeltaTime) <= 0) FinishBattle();
        }

        void LateUpdate()
        {
            if (UI == null) return;
            arena.MarkSelected(Selected && Phase == Phase.Shop ? Selected.transform : null);
            UI.TickOverlay(Time.unscaledDeltaTime * (Paused ? 0 : 1));
        }

        /// <summary>Gives a helper made during the battle its own view.</summary>
        void ShowSummon(Unit u)
        {
            var v = Spawn(u.Def); v.Spec = u.Spec; v.Unit = u; v.SetSize(1, false, u.Def.Id == "chickling" ? .6f : 1);
            v.Target = new Vector3(u.Pos.x, Arena.Floor, u.Pos.y); v.Facing = u.Side == 0 ? Vector3.forward : Vector3.back; v.Snap(); v.Pop(.5f);
            summoned.Add(v); fighters[u] = v; UI.AddBar(v, u.Side == 1);
            effects.Burst(v.Centre, Palette.Gold, 8); Sfx.Play("buy", .1f);
        }

        void Draw(BattleEvent e)
        {
            if (e.Type == Ev.Summon) { ShowSummon(e.Dst); return; }
            AnimalView src = null, dst = null;
            if (e.Src != null) fighters.TryGetValue(e.Src, out src);
            if (e.Dst != null) fighters.TryGetValue(e.Dst, out dst);
            src ??= dst;
            if (!dst && e.Dst != null || !src && e.Type != Ev.Area) return;
            switch (e.Type)
            {
                case Ev.Attack:
                    var dir = dst.transform.position - src.transform.position; dir.y = 0;
                    src.Lunge(e.Src.Def.Melee ? dir : dir * .3f);
                    if (!e.Src.Def.Melee) { effects.Shoot(src.Centre, dst, e.Value, e.Src.Side == 1, e.Src.Def.Role == Role.Mystic); Sfx.Play("shoot"); }
                    break;
                case Ev.Damage:
                    dst.Flash(Color.white, e.Crit || e.Ability ? 1 : .6f); dst.Pop(e.Crit || e.Ability ? -.3f : -.14f);
                    if (e.Value >= 1) UI.Number(dst.Centre, $"{e.Value:0}" + (e.Crit ? "!" : ""), e.Crit ? Palette.Gold : e.Ability ? Palette.Hex(0xFF9D5C) : Palette.Cream, e.Crit || e.Ability ? 36 : 24);
                    if (e.Crit || e.Ability) effects.Burst(dst.Centre, e.Crit ? Palette.Gold : Palette.Clay, 6);
                    if (e.Crit) rig.Shake(.22f);
                    Sfx.Play(e.Crit ? "crit" : "hit"); break;
                case Ev.Heal: if (e.Value >= 1) UI.Number(dst.Centre, $"+{e.Value:0}", Palette.Heal, 28); effects.Burst(dst.Centre, Palette.Heal, 6, 2); Sfx.Play("heal", .12f); break;
                case Ev.Shield: dst.Pop(.2f); effects.Burst(dst.Centre, Palette.Shield, 5, 2); Sfx.Play("shield", .12f); break;
                case Ev.Dodge: UI.Number(dst.Centre, "Dodge", Palette.Shield, 22); dst.Hop(.5f); Sfx.Play("dodge"); break;
                case Ev.Stun: UI.Number(dst.Centre, "Stunned", Palette.Gold, 22); Sfx.Play("stun", .2f); break;
                case Ev.Buff: effects.Burst(dst.Centre, Palette.Gold, 5, 2); dst.Pop(.15f); Sfx.Play("buff", .2f); break;
                case Ev.Cast:
                    src.Pop(.45f); src.Hop(.8f); src.Play("positive"); UI.Number(src.Centre + Vector3.up * .5f, e.Src.Def.AbilityName, Palette.Gold, 25);
                    effects.Shockwave(src.transform.position, 1.1f, Palette.Trait(GameData.TraitIndex(e.Src.Def.Role))); Sfx.Play("cast"); break;
                case Ev.Area: effects.Shockwave(new Vector3(e.Pos.x, 0, e.Pos.y), e.Value + .4f, Palette.Trait(GameData.TraitIndex(e.Src.Def.Tribe)), .5f); rig.Shake(.3f); Sfx.Play("area"); break;
                case Ev.Leap: src.Hop(e.Src == e.Dst ? .5f : 1); effects.Burst(src.Centre, Palette.Cream, 8); Sfx.Play("leap"); break;
                case Ev.Status:
                    var (label, hex) = Statuses.Look(e.Status);
                    if (label != null) UI.Number(dst.Centre, label, Palette.Hex(System.Convert.ToUInt32(hex, 16)), 22);
                    if (e.Status == St.Stun || e.Status == St.Frozen || e.Status == St.Sleep) Sfx.Play("stun", .2f);
                    break;
                case Ev.Text: UI.Number(dst.Centre + Vector3.up * .3f, e.Text, Palette.Hex(System.Convert.ToUInt32(e.Hex, 16)), 24); break;
                case Ev.Vanish: dst.Die(); effects.Burst(dst.Centre, Palette.Cream, 6, 2); break;
                case Ev.Revive: if (dst.Gone || !dst.gameObject.activeSelf) dst.Revive(); UI.Number(dst.Centre, "Back up!", Palette.Heal, 30); effects.Shockwave(dst.transform.position, 1.6f, Palette.Heal); dst.Pop(.6f); Sfx.Play("revive"); break;
                case Ev.Death: dst.Die(); effects.Burst(dst.Centre, Palette.Cream, 14, 3.5f, .34f); rig.Shake(e.Dst.Spec.Boss ? 1 : .35f); Sfx.Play("death"); break;
            }
        }

        void BattleOver()
        {
            lastWon = Sim.Winner == 0; endDelay = 1.9f; Speed = Mathf.Min(Speed, 4); Time.timeScale = 1;
            foreach (var (u, v) in fighters) if (u.Alive) v.Play("dance");
            Sfx.Play(lastWon ? "win" : "lose"); UI.Banner(lastWon ? "Victory!" : "Defeat", "", 1.5f);
            if (lastWon) { effects.Confetti(new Vector3(-2, 1, 0)); effects.Confetti(new Vector3(2, 1, 0)); }
        }

        void FinishBattle()
        {
            var pay = Run.PayoutFor(lastWon); var report = BattleReport.From(Sim, Run.Battle, lastWon);
            Run.FinishBattle(lastWon); Run.Reports.Add(report); SetPhase(Phase.Result);
            // A lost final boss is fought again, so its pip stays open.
            if (lastWon || Run.Battle != GameData.FinalBattle) History.Add(lastWon);
            if (Run.Wins > PlayerPrefs.GetInt("aj.best", 0)) PlayerPrefs.SetInt("aj.best", Run.Wins);
            SaveRun(RunSave.Stage.Result);
            UI.Refresh();
            if (Run.Hearts <= 0) End(false);
            else if (lastWon && Run.Battle == GameData.FinalBattle) End(true);
            else UI.ShowResult(pay, report);
        }

        void End(bool victory)
        {
            logId = RunLog.Save(Run, logId).Id; RunSave.Delete();
            SetPhase(Phase.Ended); UI.Refresh(); UI.ShowEnd(victory, Run.Wins, PlayerPrefs.GetInt("aj.best", 0));
            Sfx.Play(victory ? "champion" : "gameover");
            if (victory) { for (int x = -4; x <= 4; x += 4) effects.Confetti(new Vector3(x, 1, 0)); }
        }

        public void ContinueEndless() => AfterResult();

        public void AfterResult()
        {
            if (Phase != Phase.Result && Phase != Phase.Ended) return;
            var choices = Run.DraftDue(lastWon) ? Run.DraftChoices() : new List<RelicDef>(); bool egg = Run.EggDue(lastWon);
            if (choices.Count > 0 || egg) { SetPhase(Phase.Draft); UI.ShowDraft(choices, egg); }
            else NextShop();
        }

        public void PickRelic(RelicDef r) { if (Phase != Phase.Draft) return; Run.TakeRelic(r); Sfx.Play("relic"); NextShop(); }
        public void PickEgg() { if (Phase != Phase.Draft) return; Run.TakeEgg(); Sfx.Play("relic"); NextShop(); }

        void HatchEgg()
        {
            var a = Run.Hatch(); if (a == null) return;
            Sync(); UI.Refresh(); var v = mine[a]; Select(v);
            Sfx.Play("merge"); v.Pop(.8f); v.Play("positive"); effects.Confetti(v.Centre); effects.Shockwave(v.transform.position, 2.8f, Palette.Mythic, .7f);
            UI.Banner($"{a.Def.Name} hatched!", "A Mythic animal joins your team", 1.8f);
            if (Run.MustSell) UI.Toast("Your team and bench are full: sell one animal before you buy or fight");
        }

        void NextShop()
        {
            Run.NextShop(lastWon); UI.CloseScreen(); EnterShop();
            UI.Banner(Run.IsBoss ? "Boss ahead" : $"Battle {Run.Battle}", Run.IsBoss ? EnemyGen.BossName(Run.Battle) : "Shop time", 1);
            HatchEgg();
        }

        public void TogglePause()
        {
            if (Phase != Phase.Shop && Phase != Phase.Battle) return;
            CancelOffer(); CancelItemOffer(); Paused = !Paused; Sfx.Ducked = Paused; Sfx.Play(Paused ? "pause" : "resume"); ApplyTime();
            if (Paused) UI.ShowPause(); else UI.CloseScreen();
        }
    }
}
