using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Lumivore
{
    public enum SessionState { Attract, Playing, Drafting, Paused, Dying, Over }

    /// <summary>Runs one dive. Holds the world and rules; knows nothing about screens and only raises events.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] GameCatalog catalog; [SerializeField] Camera cam; [SerializeField] Volume volume;
        public GameCatalog Catalog => catalog; public CameraRig Rig { get; private set; } public SeaLighting Sea { get; private set; } public Fx Fx { get; private set; } public SwimInput Input { get; private set; } public PlayerFish Player { get; private set; } public LevelDef Level { get; private set; } public SessionState State { get; private set; }
        public readonly List<FishAgent> Agents = new(); readonly Stack<FishAgent> pool = new(); SeaBuilder sea; BackgroundLife life; SpawnDirector director;
        public int Score, Chain, BestChain, Eaten, Blooms, HeartsLost, Collected; public float ChainLeft, BloomMeter, BloomLeft, Elapsed, StageTime, GoalIdle; public int TargetEaten; int goalSeen; bool revived, apexEaten, pendingWin; float hitStop, slow, alertCool, stateT, attractSwim; System.Random draftRng = new(); GameObject actors;
        public bool Blooming => BloomLeft > 0; public int Stage => Player.Stage; public float StageProgress => Stage >= Rules.Stages - 1 ? Mathf.Clamp01(Player.Growth / 500f) : Mathf.Clamp01(Player.Growth / Level.growth[Stage]);
        public int Objective => Level.objective switch { ObjectiveKind.ReachStage => Stage, ObjectiveKind.EatSpecies => TargetEaten, ObjectiveKind.BloomCount => Blooms, ObjectiveKind.Score => Score, ObjectiveKind.Chain => BestChain, ObjectiveKind.Survive => (int)Elapsed, _ => apexEaten ? 1 : 0 };
        public int ObjectiveTarget => Level.endless ? int.MaxValue : Level.objective == ObjectiveKind.DevourApex ? 1 : Level.target;
        public FishAgent Threat { get; private set; } public SpeciesDef LastBiter { get; private set; }

        public event Action<List<MutationDef>> DraftReady; public event Action<bool> Ended; public event Action Died, BloomStarted, Hurt, Evolved, StateChanged; public event Action<int> Ate;

        public void Boot() { Rig = new CameraRig(cam, volume); Sea = new SeaLighting(catalog); sea = new SeaBuilder(catalog, transform); Fx = new Fx(catalog, transform); Input = new SwimInput(); life = new BackgroundLife(catalog, transform); actors = new GameObject("Actors"); actors.transform.SetParent(transform); Player = new PlayerFish(actors.transform, catalog.leap); director = new SpawnDirector(this); }
        /// <summary>The Deep borrows the camera; the side-view sea waits, switched off.</summary>
        public void Sleep(bool on) { enabled = !on; if (on) { asleep.Clear(); foreach (Transform t in transform) if (t.gameObject.activeSelf && t.name is not ("Canvas" or "Audio" or "Events" or "Deep")) { asleep.Add(t.gameObject); t.gameObject.SetActive(false); } } else { foreach (var g in asleep) if (g) g.SetActive(true); asleep.Clear(); } }
        /// <summary>The open sea uses the same water, light and camera, with its own fish; dives wait until it gives them back.</summary>
        public BiomeDef LentBiome { get; private set; } public bool Lent => LentBiome;
        public void Lend(BiomeDef b, int seed, float halfWidth) { foreach (var a in Agents) { a.Despawn(); pool.Push(a); } Agents.Clear(); Threat = null; enabled = false; actors.SetActive(false); Time.timeScale = 1; World.HalfWidth = halfWidth; LentBiome = b; Sea.Apply(b); Sea.Bloom01 = 0; Fx.Flow(0); sea.Build(b, seed); Fx.Biome(b); Input.Clear(); life.Reset(cam.transform.position); AudioDirector.I?.Music(b.music); }
        public void Return() { if (!Lent) return; LentBiome = null; World.HalfWidth = World.Reef; Input.Clear(); enabled = true; actors.SetActive(true); }
        /// <summary>Keeps the borrowed water moving.</summary>
        public void Drift(float dt, Vector2 focus) { var c = cam.transform.position; sea.Follow(c); Fx.Follow(c); if (dt > 0) { Fx.Tick(dt, focus); life.Tick(c, dt); } }
        readonly List<GameObject> asleep = new(); public Camera Cam => cam; public Volume Volume => volume;
        /// <summary>The interface is rebuilt when the language changes; the old one must stop listening.</summary>
        public void ClearListeners() { DraftReady = null; Ended = null; Died = BloomStarted = Hurt = Evolved = StateChanged = null; Ate = null; }
        void Set(SessionState s) { State = s; stateT = 0; Time.timeScale = s is SessionState.Drafting or SessionState.Paused ? 0 : 1; StateChanged?.Invoke(); }

        void Prepare(LevelDef lv)
        {
            foreach (var a in Agents) { a.Despawn(); pool.Push(a); } Agents.Clear(); Level = lv; Sea.Apply(lv.biome, lv.tide == Tide.Murk); Fx.Flow(0); sea.Build(lv.biome, lv.seed); Fx.Biome(lv.biome);
            Score = Chain = BestChain = Eaten = Blooms = HeartsLost = Collected = TargetEaten = goalSeen = 0; ChainLeft = BloomMeter = BloomLeft = Elapsed = StageTime = GoalIdle = hitStop = slow = 0; revived = apexEaten = pendingWin = false; Threat = null; Sea.Bloom01 = 0; Input.Clear(); life.Reset(cam.transform.position);
        }
        public void Attract(LevelDef lv) { Prepare(lv); State = SessionState.Attract; var d = SaveService.Data; Player.Begin(catalog.heroes[d.hero], catalog.skins[d.skin], new Vector2(4, 1)); Rig.Snap(new Vector2(4, 1), 1); director.Fill(); Set(SessionState.Attract); }
        /// <summary>Menus that need the space ask for an empty sea.</summary>
        /// <summary>Opening a screen shows the reef again, but never while it sleeps under The Deep: its fish would hang there, frozen.</summary>
        public void ShowActors(bool on) { if (enabled) actors.SetActive(on); }
        public void ShowHero(HeroDef h, SkinDef s) { var p = Player.Body.Pos; Player.Begin(h, s, p); Fx.Motes(p, 14, s.glow, 3); }
        public void Begin(LevelDef lv) { Prepare(lv); actors.SetActive(true); var d = SaveService.Data; Player.Begin(catalog.heroes[d.hero], catalog.skins[d.skin], new Vector2(0, 2), lv.tide); Rig.Snap(Player.Body.Pos, Player.Body.Size * .4f); director.Fill(); Set(SessionState.Playing); foreach (var a in Agents) a.Body.Fade = 1; Simulate(1 / 60f); /* the first picture is complete even if the goal card pauses it */ AudioDirector.I?.Music(lv.biome.music); }
        public void Pause(bool on) { if (on && State == SessionState.Playing) Set(SessionState.Paused); else if (!on && State == SessionState.Paused) Set(SessionState.Playing); }
        public void Quit() { Time.timeScale = 1; }

        public FishAgent Rent() { var a = pool.Count > 0 ? pool.Pop() : new FishAgent(actors.transform); Agents.Add(a); return a; }
        public void Release(FishAgent a) { a.Despawn(); Agents.Remove(a); pool.Push(a); if (Threat == a) Threat = null; }
        public bool PlayerCanEat(FishAgent a) => !a.Body.IsJelly && Rules.CanEat(Player.Body.Bulk, a.Body.Bulk, Player.EatRatio * (Blooming ? 1.38f : 1));
        public bool CanEatPlayer(FishAgent a) => a.Body.Def.IsPredator && Rules.CanEat(a.Body.Bulk, Player.Body.Bulk);
        public void OnHunted(FishAgent a) { Threat = a; if (alertCool > 0) return; alertCool = 4; AudioDirector.Play("alert", .5f); }
        public void StunAround(Vector2 at, float r, float sec) { Fx.Ring(at, r, new Color(1, .95f, .75f)); foreach (var a in Agents) if ((a.Body.Pos - at).sqrMagnitude < r * r) { a.Stun = sec; a.Body.Hit = .8f; a.Body.Vel = (a.Body.Pos - at).normalized * 8; } }

        /// <summary>The player broke the surface, going out or coming back in.</summary>
        public void OnSurface(float x, float size, bool landing, bool big)
        {
            float k = (landing ? 1 : .7f) * (big ? 1.3f : 1) * Mathf.Lerp(.8f, 1.5f, size / 4); Fx.Splash(x, size, k); Sea.Ripple(x, k); if (landing) Fx.Bubbles(new Vector2(x, World.Line - .8f), 14); Rig.Shake(landing ? .3f * k : .15f);
            AudioDirector.Play(landing ? "leap_in" : "leap_out", landing ? .8f : .6f, Random.Range(.95f, 1.06f) * Mathf.Lerp(1.12f, .85f, Player.Stage / 4f)); Haptics.Tap(landing ? 26 : 14);
        }

        void Update()
        {
            if (Level == null) return; float udt = Mathf.Min(Time.unscaledDeltaTime, .05f); stateT += udt; hitStop -= udt; slow = Mathf.MoveTowards(slow, 0, udt); bool live = State is SessionState.Playing or SessionState.Dying or SessionState.Attract or SessionState.Over;
            if (live) Time.timeScale = hitStop > 0 ? .06f : slow > 0 ? .3f : 1; float dt = live ? Mathf.Min(Time.deltaTime, .05f) : 0; if (live) Simulate(dt);
            float b = Blooming ? 1 : 0; Sea.Bloom01 = Mathf.MoveTowards(Sea.Bloom01, b, udt * (b > 0 ? 3 : 1.2f)); var pb = Player.Body; Rig.Air = Player.Leap.Active; Rig.Danger = State == SessionState.Playing ? Player.Hearts <= 1 ? .75f : Threat != null && Threat.Hunting ? .55f : 0 : 0;
            Rig.Tick(State == SessionState.Attract ? pb.Pos + Rig.MenuOffset : pb.Pos, pb.Vel, pb.Size, Sea.Bloom01, State == SessionState.Attract, dt, udt); sea.Follow(cam.transform.position); Fx.Follow(cam.transform.position); if (dt > 0) { Fx.Tick(dt, pb.Pos); life.Tick(cam.transform.position, dt); }
            Sea.Commit(pb.transform.position, Player.Alive ? Player.LightRadius : .1f, Color.Lerp(pb.GlowColor, new Color(1, .80f, .52f), .35f), Player.Alive ? Mathf.Lerp(.35f, .85f, Player.Light01) + Level.biome.darkness * .7f + (Level.tide == Tide.Murk ? .4f : 0) : 0);
        }

        void Simulate(float dt)
        {
            alertCool -= dt; if (State == SessionState.Playing) { Elapsed += dt; StageTime += dt; GoalIdle = Objective > goalSeen ? 0 : GoalIdle + dt; goalSeen = Mathf.Max(goalSeen, Objective); Input.Tick(cam, Player.Body.Pos); if (Input.Dash) Player.TryDash(Input.Stick, this); director.Tick(dt); }
            Vector2 stick = State == SessionState.Playing ? Input.Stick : Vector2.zero; if (State == SessionState.Attract) { attractSwim += dt; Player.Light01 = 1; Player.Invulnerable = 0; }
            if (State == SessionState.Playing && Level.tide == Tide.Current) { float flow = Mathf.Sin(Elapsed * .42f) * 2.6f; Fx.Flow(flow * 1.5f); Player.Body.Pos += new Vector2(flow * dt, 0); foreach (var a in Agents) if (!a.Body.Def.IsPredator) a.Body.Pos += new Vector2(flow * .6f * dt, 0); }
            Player.Tick(stick, this, dt); if (State == SessionState.Attract) { var p = new Vector2(4 + Mathf.Sin(attractSwim * .5f) * .08f, 1 + Mathf.Sin(attractSwim * .9f) * .06f); Player.Body.Vel = Vector2.zero; Player.Body.Pos = p; }
            for (int i = Agents.Count - 1; i >= 0; i--) { var a = Agents[i]; a.Tick(this, dt); if (State == SessionState.Playing || State == SessionState.Dying) Contact(a); }
            if (State != SessionState.Playing) { if (State == SessionState.Dying && stateT > 1.5f) { Set(SessionState.Over); if (!revived && (Ads.Offered || SaveService.Data.pearls >= ReviveCost)) Died?.Invoke(); else Finish(false); } return; }
            if (ChainLeft > 0 && (ChainLeft -= dt) <= 0) Chain = 0; if (Blooming) { BloomLeft -= dt; Magnet(dt); if (Random.value < dt * 26) Fx.Motes(Player.Body.Pos + Random.insideUnitCircle * Player.Body.Size, 1, new Color(1, .72f, .3f), 1.5f, .28f); if (!Blooming) BloomMeter = 0; }
            if (Threat != null && !Threat.Hunting) Threat = null; if (pendingWin || Objective >= ObjectiveTarget) { pendingWin = true; Player.Invulnerable = Mathf.Max(Player.Invulnerable, 1); if ((stateT > .4f) && hitStop <= 0) { slow = 1.2f; Finish(true); } }
        }
        public const int ReviveCost = 80;
        void Magnet(float dt) { foreach (var a in Agents) { if (a.Spiky && a.Body.IsJelly || !PlayerCanEat(a)) continue; Vector2 d = Player.Body.Pos - a.Body.Pos; float r = 4 + Player.Body.Size * 1.6f; if (d.sqrMagnitude < r * r) a.Body.Pos += d.normalized * dt * 5.5f; } }

        void Contact(FishAgent a)
        {
            var p = Player.Body; var b = a.Body;
            if (Player.Alive && State == SessionState.Playing)
            {
                float reach = Player.Reach + b.Size * (b.Def.bulk > .9f ? .30f : .26f); Vector2 d = b.Pos - p.Mouth; bool touch = d.sqrMagnitude < reach * reach; bool edible = PlayerCanEat(a);
                if (touch && edible && (!a.Spiky || Blooming)) { Eat(a); return; }
                if (a.Spiky && (b.Pos - p.Pos).sqrMagnitude < Sq(p.Size * .27f + b.Size * (b.IsJelly ? .34f : .33f))) { if (Player.Bite(this, b.Pos)) { LastBiter = b.Def; OnHurt(); } return; }
                if (touch && Player.Dashing && !edible && !Player.Safe && a.Stun <= 0 && Player.Has(MutationId.Stagger) > 0) { a.Stun = 2.5f; b.Hit = 1; p.Vel = -p.Forward * 8; Fx.Ring(b.Pos, b.Size, Color.white); AudioDirector.Play("hurt", .5f, 1.6f); return; }
            }
            if (!b.Def.IsPredator || a.Stun > 0) return; bool chasing = a.Hunting;
            if (Player.Alive && CanEatPlayer(a) && !Blooming) { float r = b.Size * .20f + p.Size * .28f, dd = (p.Pos - b.Mouth).magnitude; if (b.Def.brain == BrainKind.Hunter) b.JawTarget = chasing ? Mathf.Clamp01(1.5f - dd / (b.Size * 1.3f)) : 0; if (dd < r && a.BiteCool <= 0 && !Player.Safe) { a.BiteCool = 1.1f; b.SnapJaw(); if (Player.Bite(this, b.Pos)) { LastBiter = b.Def; a.BiteCool = 5; OnHurt(); } return; } }
            if (a.Fed <= 0 && !chasing) foreach (var o in Agents) { if (o == a || o.Body.IsJelly || o.Body.Bulk > b.Bulk * .5f) continue; if ((o.Body.Pos - b.Mouth).sqrMagnitude < Sq(b.Size * .22f + o.Body.Size * .2f)) { a.Fed = Random.Range(3f, 7f); b.SnapJaw(); Fx.Motes(o.Body.Pos, 4, o.Body.GlowColor, 2); o.Body.Pos = new Vector2(o.Body.Pos.x > 0 ? -World.HalfWidth : World.HalfWidth, o.Body.Pos.y); o.Leader = null; o.Body.Fade = 0; break; } }
        }
        static float Sq(float x) => x * x;

        void Eat(FishAgent a)
        {
            var b = a.Body; var d = b.Def; Chain++; BestChain = Mathf.Max(BestChain, Chain); ChainLeft = Rules.ChainWindow + .9f * Player.Has(MutationId.Echo); int mult = Rules.ChainMultiplier(Chain); int pts = d.points * mult * (Blooming ? 2 : 1); Score += pts; Eaten++; Player.Growth += d.points * (Blooming ? 1.5f : 1) * Rules.GrowthHelp(StageTime); Player.Light01 = Mathf.Min(1, Player.Light01 + .14f);
            if (Level.targetSpecies == d) TargetEaten++; if (Level.objective == ObjectiveKind.DevourApex && d == Level.targetSpecies) apexEaten = true; var s = SaveService.Data; s.AddStat("eat"); s.AddStat("eat_" + d.id); s.MaxStat("chain", Chain); if (d.IsPredator) s.AddStat("predators");
            float rel = b.Bulk / Player.Body.Bulk; Player.Body.SnapJaw(); Player.Body.Pulse(.10f + rel * .12f); Vector2 at = b.Pos; Color c = Color.Lerp(b.GlowColor, new Color(1, .74f, .34f), .5f); Fx.Motes(at, 6 + (int)(rel * 12), c, 2.5f + rel * 3, .16f + rel * .16f); Fx.Bubbles(at, 4); if (rel > .55f) Fx.Ring(at, b.Size * 1.1f, c, .4f);
            Fx.Text(at + Vector2.up * .5f, mult > 1 ? $"{pts}  x{mult}" : pts.ToString(), Blooming || mult > 2 ? new Color(1, .70f, .25f) : new Color(1, .95f, .78f), 3.2f + Mathf.Min(mult, 5) * .5f + Player.Body.Size * .5f);
            AudioDirector.Play(rel > .7f ? "eat_big" : "eat_" + Random.Range(0, 3), .75f, Random.Range(.94f, 1.08f) * Mathf.Lerp(1.12f, .85f, Player.Stage / 4f)); if (Chain > 1) AudioDirector.Play("chain_" + Mathf.Min(7, (Chain - 2) % 8), .32f); Haptics.Tap(rel > .7f ? 28 : 12);
            if (rel > .7f) { hitStop = .055f; Rig.Shake(.34f); Rig.Punch(.28f); } else Rig.Punch(.06f);
            if (Random.value < (.10f + rel * .08f) * (1 + .6f * Player.Has(MutationId.PearlSense))) { Collected++; AudioDirector.Play("pearl", .5f); Fx.Text(at + new Vector2(.6f, 1.1f), "+1 pearl", new Color(.8f, .95f, 1), 2.6f + Player.Body.Size * .4f); }
            Release(a); Ate?.Invoke(pts); if (!Blooming) { BloomMeter += Rules.BloomGain(d.points, Chain, 1 + .3f * Player.Has(MutationId.Hunger)); if (BloomMeter >= 1) StartBloom(); }
            if (Stage < Rules.Stages - 1 && Player.Growth >= Level.growth[Stage]) Evolve();
        }
        void StartBloom() { BloomMeter = 1; BloomLeft = Rules.BloomSeconds * Player.Hero.bloomTime + 2.5f * Player.Has(MutationId.LongBloom); Blooms++; SaveService.Data.AddStat("bloom"); Player.Hearts = Mathf.Min(Player.MaxHearts, Player.Hearts + 1); Fx.Ring(Player.Body.Pos, 7, new Color(1, .62f, .22f), .8f); Fx.Motes(Player.Body.Pos, 46, new Color(1, .62f, .22f), 9, .2f); Rig.Shake(.5f); Rig.Punch(.6f); Rig.Aberrate(.8f); slow = .35f; AudioDirector.Duck(.45f); AudioDirector.Play("bloom", 1); Haptics.Tap(45); BloomStarted?.Invoke(); }
        void Evolve()
        {
            Player.Growth -= Level.growth[Stage]; Player.Stage++; StageTime = 0; Player.Light01 = 1; Player.Invulnerable = 1.6f; SaveService.Data.AddStat("evolve"); if (Player.Has(MutationId.Renewal) > 0) Player.Hearts = Mathf.Min(Player.MaxHearts, Player.Hearts + 1);
            Fx.Ring(Player.Body.Pos, 7, Player.Body.GlowColor, .8f); Fx.Motes(Player.Body.Pos, 34, Player.Body.GlowColor, 6, .26f); Player.Body.Pulse(.34f); Rig.Punch(.5f); Rig.Shake(.25f); AudioDirector.Duck(.4f); AudioDirector.Play("evolve", .95f); Haptics.Tap(40); Evolved?.Invoke();
            if (!Level.endless && Objective >= ObjectiveTarget) return; var hand = Rules.Draft(catalog.mutations, Player.Mutations, draftRng); if (hand.Count > 0) { slow = .55f; StartCoroutine(OpenDraft(hand)); }
        }
        System.Collections.IEnumerator OpenDraft(List<MutationDef> hand) { for (float t = 0; t < .75f; t += Time.unscaledDeltaTime) yield return null; if (State != SessionState.Playing) yield break; Set(SessionState.Drafting); DraftReady?.Invoke(hand); }
        public void Take(MutationDef m)
        {
            Player.Mutations[m.id] = Player.Has(m.id) + 1; if (m.id == MutationId.ThickScales) { Player.MaxHearts++; Player.Hearts++; } if (m.id == MutationId.Lantern) Player.Attract = Mathf.Max(Player.Attract, 3) + 1.4f; Player.Invulnerable = 1.2f; Input.Clear(); Set(SessionState.Playing); Fx.Motes(Player.Body.Pos, 24, m.epic ? new Color(.7f, .5f, 1) : Player.Body.GlowColor, 5);
        }
        /// <summary>Playtests: one bite from nowhere.</summary>
        public void Wound() { if (Player.Bite(this, Player.Body.Pos + Vector2.up)) OnHurt(); }
        void OnHurt()
        {
            HeartsLost++; Chain = 0; Rig.Shake(.85f); Rig.Aberrate(1); hitStop = .09f; AudioDirector.Duck(.3f); AudioDirector.Play("hurt"); Haptics.Tap(60); Fx.Bubbles(Player.Body.Pos, 16); Hurt?.Invoke(); if (Player.Alive) return;
            if (Player.Has(MutationId.SecondLight) > 0) { Player.Mutations[MutationId.SecondLight]--; Revive(1); return; } slow = 1.4f; Fx.Motes(Player.Body.Pos, 40, Player.Body.GlowColor, 5, .3f); Player.Body.gameObject.SetActive(false); AudioDirector.Play("lose", .8f); Set(SessionState.Dying);
        }
        void Revive(int hearts) { Player.Alive = true; Player.Hearts = hearts; Player.Light01 = 1; Player.Invulnerable = 3; Player.Body.gameObject.SetActive(true); StunAround(Player.Body.Pos, 9, 3.5f); AudioDirector.Play("evolve", .8f, 1.1f); }
        public void AcceptRevive() { revived = true; Revive(2); Set(SessionState.Playing); }
        public void DeclineRevive() => Finish(false);
        void Finish(bool won) { if (won) AudioDirector.Play("win", .9f); Set(SessionState.Over); if (Level.endless) SaveService.Data.bestEndless = Mathf.Max(SaveService.Data.bestEndless, Score); Ended?.Invoke(won); }
        void OnApplicationPause(bool p) { if (p) { Pause(true); SaveService.Write(); } }
    }
}
