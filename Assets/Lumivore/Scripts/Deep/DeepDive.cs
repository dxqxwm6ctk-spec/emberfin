using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumivore
{
    public enum DeepState { Off, Lobby, Diving, Crossing, Reading, Photo, Paused, Caught, Over }

    /// <summary>The Deep: swim down in third person, stay near strange things long enough to know them, and carry what you learned back to safe water before something finds you. Two places: the sea, where a squid hunts light, and the trench, where a shark hunts sound.</summary>
    public sealed class DeepDive : MonoBehaviour
    {
        public DeepState State { get; private set; } public int Zone { get; private set; } readonly DeepWorld[] worlds = new DeepWorld[2]; readonly List<DeepCreature>[] lives = { new(), new() }; public DeepWorld World => worlds[Zone]; public List<DeepCreature> Life => lives[Zone]; public List<DeepCreature> All(int zone) => lives[zone]; public DeepWorld Place(int zone) => worlds[zone];
        public DeepLight Light { get; private set; } public DeepBody Hero { get; private set; } public DeepSquid Squid { get; private set; } public DeepShark Shark { get; private set; } public DeepHunter Hunter => Zone == 0 ? Squid : Shark; public DeepInput Input { get; private set; } public DeepCatalog Cat { get; private set; } public DeepLens Lens { get; private set; } public DeepMoments Moments { get; private set; } public DeepLog Log { get; private set; }
        public int Hearts { get; private set; } public int MaxHearts { get; private set; } = 3; public float HeroLight { get; private set; } = 1; public float Noise { get; private set; } /* how far the hero can be heard, 0 to 1 */ public float Deepest { get; private set; } public readonly List<string> Carried = new(), Kept = new(); /* growth eaten on this dive, not yet safe */ public float Meal { get; private set; } public float Grown => SaveService.Data.deepGrown + Meal; public int Size => DeepMeals.Level(Grown); public bool MayDescend => SaveService.Data.deepBell || Size >= DeepMeals.Descend; public DeepSpecies WatchDef { get; private set; } public Vector3 WatchAt { get; private set; } public float WatchProgress { get; private set; }
        public Vector3 CamFwd => cam.transform.forward; public Vector3 CamPos => cam.transform.position; public Vector3 LookFwd => Quaternion.Euler(pitch, yaw, 0) * Vector3.forward; public bool Alive => Hearts > 0; public bool Swimming => State == DeepState.Diving && Alive; public Vector3 Mouth => Hero.Pos + Hero.Fwd * .48f * Hero.Size; public bool Knows(string id) => SaveService.Data.deepFound.Contains(id) || Carried.Contains(id); public bool Edible(DeepSpecies d) => Size >= DeepMeals.Need(d) && Knows(d.id); public bool HeroSafe => safe > 0 || Sheltered; public bool InGarden => World.InGarden(Hero.Pos); public bool Sheltered => Zone == 1 ? World.InBell(Hero.Pos) : InGarden; /* animals known, banked or not */ public int Known { get { int n = SaveService.Data.deepFound.Count; foreach (var x in Carried) if (!SaveService.Data.deepFound.Contains(x)) n++; return n; } } public const int Guest = 8; public int Metres => DeepWorld.Metres(Hero.Pos.y); public bool InSafeWater => Sheltered || Zone == 0 && Hero.Pos.y > DeepWorld.Safe; string Haven => Zone == 1 ? "The captain's bell" : InGarden ? "The Ember Garden" : "Safe water";
        App app; Camera cam; Volume volume; Transform actors; readonly Transform[] crowds = new Transform[2]; float yaw, pitch, dist, fov, camExtra, lookIdle, shake, safe, dashT, dashCool, pulseR = 99, pulsePrev, pulseCool, pulseFar = 48, stateT, whaleT, hurt, warn, seaVoice = 8, calm = 9, basket; bool wentDeep, whaleCame, chased, bitten, bittenInChase, ending; Vector3 camPos, pulseAt; float oldFov, oldFar, oldContrast; Material heroMat; HeroDef heroDef; readonly Dictionary<string, AudioClip> clips = new(); AudioSource[] voices; int voice; readonly Dictionary<string, float> watched = new(); ColorAdjustments grade; Vignette vig; Bloom bloom; ChromaticAberration chroma; string place = "";

        public static DeepDive Create(App a, DeepCatalog c, Camera cam, Volume v) { var g = new GameObject("Deep"); g.transform.SetParent(a.transform); var d = g.AddComponent<DeepDive>(); d.app = a; d.Cat = c; d.cam = cam; d.volume = v; d.Boot(); return d; }
        void Boot()
        {
            for (int z = 0; z < 2; z++) { worlds[z] = new DeepWorld(Cat, transform, z); crowds[z] = new GameObject(z == 0 ? "DeepLife" : "TrenchLife").transform; crowds[z].SetParent(transform); } Light = new DeepLight(); Input = new DeepInput(); actors = new GameObject("DeepActors").transform; actors.SetParent(transform); foreach (var c in Cat.sfx) if (c) clips[c.name] = c; voices = new AudioSource[10]; for (int i = 0; i < voices.Length; i++) { var s = new GameObject("Voice").AddComponent<AudioSource>(); s.transform.SetParent(transform); s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 10; s.maxDistance = 130; s.dopplerLevel = 0; s.playOnAwake = false; voices[i] = s; }
            heroMat = new Material(Cat.atlasFish); Hero = new DeepBody(actors, Ui.Cat.heroes[0].species.mesh, heroMat, 1); Squid = new DeepSquid(Cat.Get("squid"), crowds[0]); Shark = new DeepShark(Cat.Get("sleeper_shark"), crowds[1]); Lens = new DeepLens(this); Moments = new DeepMoments(this, crowds[0]); Log = new DeepLog(Cat, actors); var p = volume.profile; p.TryGet(out grade); p.TryGet(out vig); p.TryGet(out bloom); p.TryGet(out chroma); Populate(); Zone = 0; gameObject.SetActive(false);
        }
        void Populate()
        {
            Random.InitState(20); int z = 0; DeepCreature Add(string id, Vector3 at, float s = 1, DeepCreature lead = null) { var c = new DeepCreature(Cat.Get(id), crowds[z], at, s, lead); lives[z].Add(c); return c; }
            void Shoal(string id, Vector3 at, int n, float wide = 3) { var l = Add(id, at); for (int i = 1; i < n; i++) Add(id, at + Random.insideUnitSphere * wide, Random.Range(.8f, 1.15f), l); }
            Shoal("lanternfish", new(-18, -26, 14), 16); Shoal("lanternfish", new(22, -44, 4), 14); Shoal("lanternfish", new(-30, -84, 8), 12); Shoal("hatchetfish", new(-6, -52, 16), 9); Shoal("hatchetfish", new(38, -76, 6), 8);
            Add("atolla", new(-12, -66, -14)); Add("atolla", new(26, -92, -22), .8f); Add("atolla", new(-48, -100, -28), 1.2f); Add("atolla", new(4, -74, 66), .7f); Add("atolla", new(10, -116, 2)); Add("siphonophore", new(12, -72, -30)); Add("vampire_squid", new(-20, -108, 0)); Add("vampire_squid", new(48, -122, -14), .85f); Add("dumbo_octopus", new(-20, -143, -30)); Add("dumbo_octopus", new(18, -141, 2), .8f);
            Add("viperfish", new(-40, -96, 6)); Add("viperfish", new(14, -104, -36)); Add("viperfish", new(62, -112, 2)); Add("anglerfish", new(8, -78, 66)); Add("anglerfish", new(26, -148, -46)); Add("anglerfish", new(-58, -140, -14)); Add("gulper", new(-4, -136, -52)); Add("gulper", new(58, -140, -8), .9f); foreach (var o in new[] { new Vector3(-44, -154, -37), new Vector3(-50, -154, -44), new Vector3(28, -153, -24) }) Add("isopod", o);
            Add("loggerhead", new(-14, -9, -10)); Add("loggerhead", new(22, -13, 4), .82f); Add("leatherback", new(0, -58, -22)); Add("manta", new(-26, -46, -30)); Add("manta", new(28, -50, -34), .8f); Add("sunfish", new(30, -32, -10)); Shoal("hatchetfish", new(-50, -104, 56), 7, 2); Add("dumbo_octopus", new(-54, -110, 52), .8f); Add("atolla", new(-46, -99, 60), .7f); Add("blue_whale", new(0, -24, -36)).Ring(62, 38, 1.05f); Add("humpback", new(6, -10, -6)).Ring(46, 27, 2.3f);
            // the trench: clear things near the top, fangs in the middle, patient things on the mud
            z = 1; Add("glass_squid", new(-9, -430, 12)); Add("glass_squid", new(20, -449, -22), .8f); Add("glass_squid", new(6, -468, 30), 1.15f); Add("atolla", new(14, -438, -8), 1.1f); Add("atolla", new(-22, -462, 24), .9f); Add("phantom_jelly", new(12, -482, 24)); Add("phantom_jelly", new(-30, -512, -34), .8f); Add("fangtooth", new(-26, -458, -18)); Add("fangtooth", new(36, -500, 8), 1.1f); Add("fangtooth", new(-50, -524, -26)); Add("fangtooth", new(22, -530, -44), .9f); Add("gulper", new(-42, -486, 12)); Add("anglerfish", new(30, -520, 40)); Add("anglerfish", new(-60, -538, 18), .9f);
            Shoal("grenadier", new(18, -554, -8), 5, 7); Shoal("grenadier", new(-24, -552, -48), 4, 6); Add("sea_cucumber", new(14, -545, -34)); Add("sea_cucumber", new(-6, -536, 20), .85f); Add("sea_cucumber", new(50, -544, 30), 1.1f); Add("bigfin_squid", new(40, -553, 50)); Add("bigfin_squid", new(-14, -536, -62), .85f); Add("dumbo_octopus", new(2, -557, -20), 1.1f); Add("dumbo_octopus", new(-10, -555, 58), .9f); foreach (var o in new[] { new Vector3(10, -550, 6), new Vector3(-24, -550, -20), new Vector3(46, -550, -18), new Vector3(20, -550, 34), new Vector3(-2, -550, -48) }) Add("tripod_fish", o); foreach (var o in new[] { new Vector3(-30, -556, 29), new Vector3(-40, -556, 30), new Vector3(-8, -563, 36), new Vector3(-20, -556, 42), new Vector3(-57, -560, 24) }) Add("yeti_crab", o);
            for (z = 0; z < 2; z++) foreach (var c in lives[z])
            {
                var f = worlds[z].Field; if (c.Def.way == DeepWay.Orbit) continue; if (c.Def.way is DeepWay.Stand or DeepWay.Crawl && z == 1) { var p = worlds[z].Clear(c.Home, 2); float down = f.March(p, Vector3.down, 60, .1f); c.Home = c.B.Pos = p + Vector3.down * (down - (c.Def.way == DeepWay.Stand ? c.B.Size : .3f)); continue; }
                if (c.Def.way == DeepWay.Crawl) continue; for (int i = 0; i < 80 && f.At(c.Home) < Mathf.Max(1.6f, Mathf.Min(c.Radius, 4)); i++) c.Home += f.Out(c.Home); c.B.Pos = c.Home;
            }
        }
        /// <summary>Everything alive here that a picture or a watcher could be about.</summary>
        public readonly List<(DeepBody b, DeepSpecies d, float len)> Animals = new();
        void Gather() { Animals.Clear(); foreach (var c in Life) if (!c.Eaten) Animals.Add((c.B, c.Def, c.Def.length * c.B.Size)); if (Hunter.Here) Animals.Add((Hunter.B, Hunter.Def, Hunter.Def.length * Hunter.B.Size)); Moments.Join(Animals); }

        // ---------------------------------------------------------------- routing
        void Take() { if (gameObject.activeSelf) return; app.Game.Sleep(true); gameObject.SetActive(true); oldFov = cam.fieldOfView; oldFar = cam.farClipPlane; oldContrast = grade ? grade.contrast.value : 0; cam.farClipPlane = 170; cam.nearClipPlane = .12f; if (grade) { grade.contrast.value = 8; grade.saturation.value = 14; grade.postExposure.value = 0; } if (chroma) chroma.intensity.value = 0; }
        public void Leave() { Cursor.lockState = CursorLockMode.None; Time.timeScale = 1; State = DeepState.Off; if (!gameObject.activeSelf) return; cam.fieldOfView = oldFov; cam.farClipPlane = oldFar; cam.nearClipPlane = .3f; if (grade) grade.contrast.value = oldContrast; gameObject.SetActive(false); app.Game.Sleep(false); }
        void Enter(int zone) { Zone = Light.Zone = zone; for (int z = 0; z < 2; z++) { worlds[z].Root.SetActive(z == zone); crowds[z].gameObject.SetActive(z == zone); } actors.gameObject.SetActive(true); Log.Hide(); Squid.Reset(); Shark.Reset(); WatchDef = null; place = ""; chased = false; Noise = 0; }
        void PlaceMusic() => Music(Cat.places[Zone].music);
        public void Lobby() { Take(); State = DeepState.Lobby; stateT = 0; Time.timeScale = 1; Enter(0); Moments.Clear(); Hero.Go.SetActive(false); PlaceMusic(); }
        /// <summary>Starts at the surface, or in the bell once the hero has been there.</summary>
        public void Begin(bool fromBell = false)
        {
            Take(); var s = SaveService.Data; heroDef = Ui.Cat.heroes[s.hero]; var skin = Ui.Cat.skins[s.skin]; var sp = heroDef.species; Hero.Set(sp.mesh, heroMat); heroMat.SetTexture("_MainTex", sp.material.GetTexture("_MainTex")); heroMat.SetTexture("_NormTex", sp.material.GetTexture("_NormTex")); heroMat.SetVector("_Hinge", sp.material.GetVector("_Hinge")); heroMat.SetVector("_Body", new Vector4(.5f, 1, sp.waveFrequency, .55f)); Hero.HueSV = skin.hue < 0 ? new Vector4(0, skin.saturation, skin.value, 0) : new Vector4((skin.hue - sp.baseHue) * Mathf.Deg2Rad, skin.saturation, skin.value, 0); Hero.Spin = skin.spin; Hero.GlowColor = skin.hue < 0 ? sp.glow : skin.glow;
            Enter(fromBell ? 1 : 0); State = DeepState.Diving; stateT = 0; Hearts = MaxHearts = DeepGrowth.Hearts; HeroLight = 1; Deepest = 0; Carried.Clear(); Kept.Clear(); watched.Clear(); Meal = 0; Hero.Size = DeepMeals.Scale(Size); wentDeep = fromBell; whaleCame = bitten = ending = false; whaleT = basket = 0; safe = 3; hurt = 0; pulseR = 99; for (int z = 0; z < 2; z++) lives[z].RemoveAll(c => { if (c.Def.way != DeepWay.Pass) return false; Destroy(c.B.Go); return true; }); Moments.Begin(); DeepDaily.Roll(Cat);
            Hero.Go.SetActive(true); if (fromBell) Put(DeepWorld.Bell + Vector3.down * .3f, new Vector3(.25f, -.75f, 1)); else { Put(DeepWorld.Start, Vector3.back); Hero.Vel = Vector3.back * 3; pitch = 6; } fov = 56; Input.Clear(); PlaceMusic(); Grab(true);
        }
        void Put(Vector3 at, Vector3 look) { Hero.Pos = at; Hero.Vel = Vector3.zero; Hero.Face(look); var e = Quaternion.LookRotation(look).eulerAngles; yaw = e.y; pitch = Mathf.DeltaAngle(0, e.x); dist = 3.6f; camPos = at; }
        /// <summary>Through the crack in the sea floor, either way, behind a moment of black.</summary>
        void Cross(int to)
        {
            State = DeepState.Crossing; stateT = 0; app.Through(() =>
            {
                Enter(to); if (to == 1) { Put(DeepWorld.Mouth, new Vector3(.1f, -.8f, .55f)); Hero.Vel = Vector3.down * 5; } else { Put(new Vector3(-8, -155, -4), new Vector3(.2f, .75f, -.6f)); Hero.Vel = Vector3.up * 5; } safe = 3; pulseR = 99; State = DeepState.Diving; stateT = 0; Input.Clear(); PlaceMusic(); if (to == 1) { app.DeepHud.Banner("The Trench", "No sunlight has ever reached this place"); Hint("deep_sound", Controls.Last == Hands.Keys ? "It hunts by sound here, not by light. Hold X to swim without noise." : "It hunts by sound here, not by light. Push the stick halfway to swim without noise.", 7); } else app.DeepHud.Banner("The sea floor", "The way down is behind you");
            });
        }
        void Grab(bool on) => Cursor.lockState = on && !Application.isMobilePlatform && Controls.Last == Hands.Keys && !PlaytestBot.Active ? CursorLockMode.Locked : CursorLockMode.None;
        void Hold(DeepState s) { State = s; Time.timeScale = 0; Grab(false); }
        void Free() { State = DeepState.Diving; Time.timeScale = 1; Input.Clear(); Grab(true); }
        public void Pause(bool on) { if (on && State == DeepState.Diving) Hold(DeepState.Paused); else if (!on && State == DeepState.Paused) Free(); }
        void Music(AudioClip c) => AudioDirector.I?.Music(c);
        public void Say(string n, float v = 1, float pitch_ = 1) => Voice(n, cam.transform.position + cam.transform.forward, v, pitch_);
        public void Voice(string n, Vector3 at, float v = 1, float p = 1) { if (!clips.TryGetValue(n, out var c)) return; var s = voices[voice = (voice + 1) % voices.Length]; s.transform.position = at; s.clip = c; s.volume = v * SaveService.Data.sfx; s.pitch = p; s.Play(); }
        public AudioClip Clip(string n) => clips.TryGetValue(n, out var c) ? c : null;
        /// <summary>Beside a turtle the water does half the work, and the ember has time to come back.</summary>
        public void Wake(float dt) { if (!Swimming || dashT > 0) return; HeroLight = Mathf.Min(1, HeroLight + dt * .05f); Hint("deep_wake", "Swim beside a turtle and your light comes back."); }
        public void Hint(string key, string text, float hold = 5) => app.DeepHud.Hint(key, text, hold);
        void Task(bool done) { if (!done) return; AudioDirector.Play("evolve", .7f); if (State == DeepState.Photo) news = Loc.T("Today's task is done") + ". " + Loc.F("{0} pearls", DeepDaily.Reward); else app.DeepHud.Banner("Today's task is done", Loc.F("{0} pearls", DeepDaily.Reward)); }
        string news;
        /// <summary>What the photo screen should say once, if anything.</summary>
        public string News() { var n = news; news = null; return n; }

        // ---------------------------------------------------------------- the log and the lens
        public void Read(DeepStory.Page p) { var s = SaveService.Data; s.deepPages = DeepStory.Found + 1; s.pearls += 60; SaveService.Write(); Log.Hide(); Say("deep_page", 1); Haptics.Tap(30); ending = s.deepPages == DeepStory.Pages.Length; Hold(DeepState.Reading); app.DeepPage.For(p); }
        public void Done() { if (State != DeepState.Reading) return; Free(); if (!ending) return; ending = false; basket = 30; app.DeepHud.Banner("The lantern is lit", "Every ember that comes this far leaves it brighter"); Say("deep_rise", 1); Moments.Now("answer"); }
        public void Photo(bool on) { if (on && State == DeepState.Diving) { Lens.Begin(cam.transform.rotation, dist); Hold(DeepState.Photo); } else if (!on && State == DeepState.Photo) { camPos = Hero.Pos; Free(); } }
        /// <summary>Puts a picture in the album. It counts for the day even when the album has no room left.</summary>
        public bool Develop(Texture2D shot) { var ids = Lens.Framed(cam); bool kept = DeepAlbum.Keep(shot, ids.Count > 0 ? ids[0] : null, Metres) != null; Task(DeepDaily.Shot(ids)); return kept; }

        // ---------------------------------------------------------------- what the animals ask about the hero
        public bool PulseHits(Vector3 p) { if (pulseR > pulseFar || State != DeepState.Diving) return false; float d = (p - pulseAt).magnitude; return d >= pulsePrev && d < pulseR; }
        public bool Bite(DeepCreature by, Vector3 push, int n, string hintKey = null, string hint = null)
        {
            if (!Swimming || safe > 0) return false; Hearts -= n; bitten = bittenInChase = true; safe = 2.4f; hurt = 1; Hero.Hit = 1; Hero.Vel = push * 16; Shake(by == null ? 1.2f : .7f); Say("deep_hit", 1); Haptics.Tap(60); AudioDirector.Duck(.3f); if (Hearts > 0) { if (hintKey != null) Hint(hintKey, hint); return true; }
            State = DeepState.Caught; stateT = 0; Say("deep_lost", 1); Carried.RemoveAll(x => Kept.Contains(x)); return true;
        }
        public void OnStalked() => app.DeepHud.Warn("Something is watching your light"); public void OnDazzled() { Say("deep_found", .5f, .8f); Shake(.4f); }
        public void OnHeard() => app.DeepHud.Warn("Something heard you"); public void OnLost() => Hint("deep_lostyou", "It has lost you. Silence works better than speed down here."); public void OnMoment(string name, bool first) { Say("deep_found", .8f, .85f); Haptics.Tap(40); app.DeepHud.Banner(name, first ? "A rare moment, written in your book" : "A rare moment"); }
        public void Shake(float a) { if (!SaveService.Data.reducedMotion) shake = Mathf.Max(shake, a); }

        // ---------------------------------------------------------------- the frame
        void Update()
        {
            if (State is DeepState.Off or DeepState.Paused or DeepState.Reading) return; float dt = Mathf.Min(Time.deltaTime, .05f); stateT += dt; Light.Begin(cam.transform.position);
            if (State == DeepState.Diving) Swim(dt);
            else if (State == DeepState.Crossing) { safe = 1; Hero.Vel = Vector3.MoveTowards(Hero.Vel, (Zone == 0 ? Vector3.down : Vector3.up) * 8, dt * 20); Hero.Pos += Hero.Vel * dt; Hero.Turn(Hero.Vel, 260, dt); Hero.Tick(dt, 12); }
            else if (State == DeepState.Caught) { Hero.Vel = Vector3.Lerp(Hero.Vel, Vector3.down * 1.5f, dt * 1.5f); Hero.Pos += Hero.Vel * dt; World.Field.Slide(ref Hero.Pos, ref Hero.Vel, .4f); Hero.Amp = .02f; Hero.Tick(dt, 1); HeroLight = Mathf.MoveTowards(HeroLight, 0, dt * .6f); if (stateT > 2.6f) { Finish(); return; } }
            var life = Life; foreach (var c in life) c.Tick(this, dt); if (State != DeepState.Lobby) { Hunter.Tick(this, dt); Hunted(dt); } for (int i = life.Count - 1; i >= 0; i--) if (life[i].Gone) { Destroy(life[i].B.Go); life.RemoveAt(i); }
            Gather(); if (State == DeepState.Diving) { Watch(dt); Passing(dt); Moments.Tick(dt); Places(); Log.Tick(this, dt); if (State == DeepState.Diving && (Zone == 0 ? Hero.Pos.y < DeepWorld.Door : Hero.Pos.y > DeepWorld.Top)) Cross(1 - Zone); } else Moments.Shine(); if (dt > 0) { pulsePrev = pulseR; if (pulseR < 80) pulseR += dt * 40; }
            if (State == DeepState.Photo) Lens.Place(cam.transform, Time.unscaledDeltaTime); else Look(dt); World.Tick(cam.transform.position, Light); if (basket > 0) { basket -= dt; Light.Lamp(World.Basket + Vector3.up * 5, 46, new Color(2.6f, 1.5f, .62f) * Mathf.Clamp01(basket * .2f) * Mathf.Clamp01((30 - basket) * .5f)); }
            float r = Mathf.Lerp(7, 27, Mathf.Sqrt(HeroLight)) * (heroDef ? Mathf.Lerp(1, heroDef.lightRadius, .6f) : 1) * DeepGrowth.Light; var lc = Color.Lerp(Hero.GlowColor, new Color(1, .80f, .55f), .55f) * Mathf.Lerp(.9f, 3.1f, HeroLight) * (State == DeepState.Lobby ? 0 : Sheltered && Zone == 1 ? .42f : 1); Light.Commit(Hero.Pos + Hero.Fwd * 1.5f + Vector3.up * 1.1f, r, lc, pulseAt, pulseR, pulseR < pulseFar + 2 ? Mathf.Clamp01(1 - pulseR / (pulseFar + 2)) * 1.1f : 0); Glass(dt);
        }
        /// <summary>Chase music while something is after you, and a while longer.</summary>
        void Hunted(float dt) { bool now = Hunter.Hunting && Swimming; calm = now ? 0 : calm + dt; if (now && !chased) { chased = true; bittenInChase = false; Music(Cat.chase); } else if (chased && calm > 3) { chased = false; PlaceMusic(); if (Swimming && !bittenInChase) Task(DeepDaily.Lost()); } }
        void Swim(float dt)
        {
            Input.Tick(dt); safe -= dt; dashT -= dt; dashCool -= dt; pulseCool -= dt; if (Input.AutoDir.sqrMagnitude > .01f) { var q = Quaternion.LookRotation(Input.AutoDir); yaw = Mathf.MoveTowardsAngle(yaw, q.eulerAngles.y, dt * 85); pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(Mathf.DeltaAngle(0, q.eulerAngles.x), -65, 65), dt * 60); }
            if (Input.Look.sqrMagnitude > .0001f) { yaw += Input.Look.x; pitch = Mathf.Clamp(pitch - Input.Look.y * .8f, -72, 76); lookIdle = 0; } else lookIdle += dt;
            var rot = Quaternion.Euler(pitch, yaw, 0); var want = rot * new Vector3(Input.Stick.x, 0, Input.Stick.y) + Vector3.up * Input.Rise; want = Vector3.ClampMagnitude(want, 1); if (lookIdle > .9f && Input.Stick.y > -.2f && Input.AutoDir == Vector3.zero) yaw += Input.Stick.x * 62 * dt;
            float speed = 6.6f * heroDef.speed, depth01 = Zone == 1 ? 1 : Mathf.Clamp01(-Hero.Pos.y / 155); if (Input.Dash && dashCool <= 0 && HeroLight > .06f) { dashT = .34f; dashCool = .55f; HeroLight -= .055f * heroDef.dashCost * DeepGrowth.DashCost; Hero.Vel = (want.sqrMagnitude > .04f ? want.normalized : Hero.Fwd) * 19 * heroDef.dashPower; safe = Mathf.Max(safe, .34f); AudioDirector.Play("dash", .55f, .8f); Haptics.Tap(18); }
            if (Input.Pulse && pulseCool <= 0) { if (HeroLight > .12f) { pulseCool = DeepGrowth.PulseWait; pulseFar = 48 * DeepGrowth.PulseReach; HeroLight -= .11f; pulseAt = Hero.Pos; pulseR = pulsePrev = .1f; Say("deep_pulse", .9f); Haptics.Tap(30); if (Zone == 0 && Hero.Pos.y < -56) Squid.Provoke(.14f); Hunter.Hear(pulseAt, 1.02f); Moments.Pulsed(); Hero.Reveal = 1; } else { pulseCool = .5f; Hint(null, "Too dim. Eat the green sparks to brighten."); } }
            float accel = dashT > 0 ? 6 : want.sqrMagnitude > .01f ? 17 : 9; Hero.Vel = Vector3.MoveTowards(Hero.Vel, want * speed, accel * dt + Mathf.Max(0, Hero.Vel.magnitude - speed) * 2.4f * dt); var p = Hero.Pos + Hero.Vel * dt; World.Field.Slide(ref p, ref Hero.Vel, .52f * Mathf.Lerp(1, Hero.Size, .6f)); Hero.Size = Mathf.Lerp(Hero.Size, DeepMeals.Scale(Size), 1 - Mathf.Exp(-dt * 2.5f)); Feast(); if (World.Gatekeep(ref p, Known >= Guest, dt)) app.DeepHud.Warn(Loc.F("It opens for those who know {0} animals. You know {1}.", Guest, Known));
            // the crack breathes out: a small fish cannot swim down against it
            if (Zone == 0 && !MayDescend && p.y < DeepWorld.Door + 9 && (p - DeepWorld.Crack).magnitude < 16) { p.y += dt * 13 * Mathf.InverseLerp(DeepWorld.Door + 9, DeepWorld.Door + 5, p.y); app.DeepHud.Warn(Loc.F("The current here is too strong for a small fish. Come back at size {0}", DeepMeals.Descend + 1)); }
            foreach (var c in Life) if (c.Def.way is DeepWay.Orbit or DeepWay.Pass) p += c.Push(p, .7f); p += Moments.Push(p, .6f);
            // the edges of the map are a current, not a wall
            float e = World.Edge; var edge = new Vector3(Mathf.Max(0, Mathf.Abs(p.x) - e) * -Mathf.Sign(p.x), Zone == 0 && p.y > -1.5f ? -1.5f - p.y : 0, Mathf.Max(0, Mathf.Abs(p.z) - e) * -Mathf.Sign(p.z)); p += edge * Mathf.Min(1, dt * 3.2f); if (edge.sqrMagnitude > 9) Hint("deep_edge", "The current turns you back."); Hero.Pos = p;
            float sp = Hero.Vel.magnitude; if (sp > .5f) Hero.Turn(Hero.Vel, dashT > 0 ? 900 : 300, dt); else Hero.Turn(new Vector3(Hero.Fwd.x, Hero.Fwd.y * .3f, Hero.Fwd.z), 60, dt); Hero.Amp = Mathf.Lerp(.06f, .17f, sp / 14); Hero.Fade = 1; Hero.GlowScale = .45f + HeroLight * .55f; Hero.Tick(dt, 4 + sp * 1.9f);
            float made = Mathf.Max(Mathf.InverseLerp(3.6f, 8, sp) * .72f, dashT > 0 ? .95f : 0) * DeepGrowth.Noise; Noise = Mathf.MoveTowards(Noise, pulseCool > DeepGrowth.PulseWait - .25f ? 1 : made, dt * (made > Noise ? 5 : .9f)); if (Zone == 1 && !Sheltered) Hunter.Hear(Hero.Pos, made * (1 + .05f * Size));
            HeroLight -= dt * (InSafeWater ? -.08f : Mathf.Lerp(.0035f, .0085f, depth01)); int ate = World.Eat(Hero.Pos + Hero.Fwd * .4f, dt, out var at); if (ate > 0) { HeroLight += .26f * ate; Hero.Jaw = 1; AudioDirector.Play("eat_" + Random.Range(0, 3), .6f, 1.2f); AudioDirector.Play("chain_" + Random.Range(1, 4), .22f); Hero.Reveal = .8f; SaveService.Data.pearls += ate; Task(DeepDaily.Ate(ate)); } HeroLight = Mathf.Clamp01(HeroLight); if (HeroLight < .2f) Hint("deep_dim", "Your light is fading. Eat the green sparks."); Deepest = Mathf.Max(Deepest, Metres); Task(DeepDaily.Deep(Metres, bitten));
            if (Zone == 0 ? Hero.Pos.y < DeepWorld.Safe - 9 && !InGarden : !Sheltered) wentDeep = true; if (InSafeWater && wentDeep) Bank();
        }
        /// <summary>Whatever the mouth reaches, if it is known and small enough, is a meal.</summary>
        void Feast()
        {
            int size = Size; Hero.JawTarget = 0; foreach (var c in Life)
            {
                if (c.Eaten || !DeepMeals.Food(c.Def)) continue; float d = (c.B.Pos - Mouth).magnitude; if (d > 11 || !Knows(c.Def.id)) continue; if (!Edible(c.Def)) { if (d < 3.6f) Hint("deep_small", "Too big for you, for now. Eat smaller things and grow."); continue; }
                c.B.Reveal = Mathf.Max(c.B.Reveal, .22f); if (d < 5) Hero.JawTarget = Mathf.InverseLerp(5, 1.5f, d) * .8f; if (d > (dashT > 0 ? .95f : .55f) * Hero.Size + Mathf.Min(c.Radius, 1.6f) * .55f) continue;
                c.Swallow(); int worth = DeepMeals.Worth(c.Def); Meal += worth; SaveService.Data.pearls += worth; HeroLight = Mathf.Min(1, HeroLight + .05f + .02f * worth); Hero.Jaw = 1; Hero.Reveal = .7f; AudioDirector.Play("eat_" + Random.Range(0, 3), .8f, Mathf.Lerp(1.15f, .75f, worth / 11f)); Haptics.Tap(22 + worth * 3); Shake(.12f + worth * .025f); wentDeep = true;
                if (Size > size) { size = Size; Say("deep_found", 1, .7f); AudioDirector.Play("evolve", .8f); Haptics.Tap(60); app.DeepHud.Banner(Loc.F("You have grown to size {0}", size + 1), size == DeepMeals.Descend && !SaveService.Data.deepBell ? "The current in the crack cannot hold you back any more" : "What used to scare you is food now"); }
            }
        }
        /// <summary>Safe water, or the air of the bell: everything carried goes into the book for good.</summary>
        void Bank()
        {
            var s = SaveService.Data; int n = Carried.Count; bool bell = Zone == 1 && !s.deepBell; wentDeep = false; if (Zone == 1) s.deepBell = true; Hearts = MaxHearts; bool fed = Meal > 0; s.deepGrown += Meal; Meal = 0; if (n == 0) { if (fed && !bell) { SaveService.Write(); app.DeepHud.Banner(Haven, "How much you have grown is yours to keep"); AudioDirector.Play("pearl", .5f, .7f); return; } if (Zone == 1) { SaveService.Write(); app.DeepHud.Banner("The captain's bell", bell ? "Air, light and rest. You can start your next dive here" : "Air, light and rest"); AudioDirector.Play("pearl", .5f, .7f); } return; }
            foreach (var id in Carried) { if (!s.deepFound.Contains(id)) { s.deepFound.Add(id); s.pearls += 40; } Kept.Add(id); } Carried.Clear(); s.deepBest = Mathf.Max(s.deepBest, (int)Deepest); SaveService.Write(); AudioDirector.Play("win", .7f); app.DeepHud.Banner(Haven, Loc.F("Kept in your book: {0}", n)); Task(DeepDaily.Kept(Kept.Count));
        }
        public void Finish() { if (State == DeepState.Over) return; bool caught = !Alive; if (!caught && InSafeWater && (Carried.Count > 0 || Meal > 0)) Bank(); Meal = 0; SaveService.Data.deepBest = Mathf.Max(SaveService.Data.deepBest, (int)Deepest); Profile.Gain(Rules.DeepXp(Kept.Count, Deepest)); SaveService.Write(); State = DeepState.Over; Time.timeScale = 1; Grab(false); app.DeepOver(caught); }

        void Watch(float dt)
        {
            DeepSpecies best = null; Vector3 at = default; float bd = 1e9f; DeepBody who = null; bool giant = false; var s = SaveService.Data;
            foreach (var (b, d, len) in Animals) { if (d.id == "visitors" || s.deepFound.Contains(d.id) || Carried.Contains(d.id) || !b.Go.activeSelf) continue; float half = len * .42f; var ax = b.Fwd * Mathf.Clamp(Vector3.Dot(Hero.Pos - b.Pos, b.Fwd), -half, half); var near = b.Pos + ax; float dd = (near - Hero.Pos).magnitude; float reach = 6.5f + len * .32f; if (dd > reach || dd > bd) continue; var focus = Vector3.Lerp(near, b.Pos, .5f); var v = focus - cam.transform.position; if (Vector3.Dot(v.normalized, cam.transform.forward) < .55f) continue; best = d; bd = dd; at = focus; who = b; giant = len > 12; }
            if (best != null && !giant && !World.Field.Sees(Hero.Pos, at)) best = null;
            if (best == null) { if (WatchDef != null) { WatchProgress = Mathf.MoveTowards(WatchProgress, 0, dt * .5f); watched[WatchDef.id] = WatchProgress; if (WatchProgress <= 0) WatchDef = null; } return; }
            if (WatchDef != best) { WatchDef = best; WatchProgress = watched.TryGetValue(best.id, out var w) ? w : 0; } WatchAt = at; WatchProgress += dt / 2.7f * Mathf.Lerp(.65f, 1.1f, HeroLight); watched[best.id] = WatchProgress; who.Reveal = Mathf.Max(who.Reveal, WatchProgress * .5f);
            if (WatchProgress < 1) return; Carried.Add(best.id); if (Known == Guest) app.DeepHud.Banner("Something has opened", "Look for a rose light in the cliff, at 770 metres", 6); if (DeepMeals.Food(best)) Hint("deep_eat", Size >= DeepMeals.Need(best) ? "You know this one now. Dash into it to eat it and grow." : "You know this one now. Grow bigger and you can eat it.", 7); who.Reveal = 1.4f; WatchDef = null; Say("deep_found", .9f); Haptics.Tap(35); app.DeepHud.Found(best); if (Carried.Count == 1 && s.deepFound.Count == 0) Hint("deep_bank", "Swim back up above 260 metres to keep what you find.");
        }
        /// <summary>A sperm whale crosses once a dive, when there is room to look up; and the sea is never quite silent.</summary>
        void Passing(float dt)
        {
            if (Zone == 0 && !whaleCame && Moments.Plan != "battle" && !Moments.Live && Hero.Pos.y < -40 && Hero.Pos.y > -128 && World.Field.At(Hero.Pos) > 6) { if ((whaleT += dt) > 5) { whaleCame = true; var f = LookFwd; f.y = 0; f.Normalize(); var side = Vector3.Cross(Vector3.up, f); var mid = Hero.Pos + f * 24 + Vector3.up * 8.5f; mid.x = Mathf.Clamp(mid.x, -58, 58); mid.z = Mathf.Clamp(mid.z, -58, 6); var w = new DeepCreature(Cat.Get("whale"), crowds[0], mid, 1).Path(mid - side * 46 - f * 10, mid + side * 95 + f * 26); w.B.Vel = side * 5; Life.Add(w); Voice("deep_whale", mid, 1); Haptics.Tap(40); } }
            if (DeepDaily.Is == DeepDaily.Kind.Whale && !DeepDaily.Done) foreach (var c in Life) if (c.Giant && c.Def.way is DeepWay.Orbit or DeepWay.Pass && (c.B.Pos - Hero.Pos).magnitude < c.Radius + 13) { Task(DeepDaily.Beside(dt)); break; }
            if ((seaVoice -= dt) < 0) { seaVoice = Random.Range(9f, 19f); var at = Hero.Pos + Random.onUnitSphere * 28; if (Zone == 0 && (Hero.Pos - DeepWorld.Wreck).magnitude < 42) Voice("deep_creak", DeepWorld.Wreck, .9f, Random.Range(.8f, 1.1f)); else if (Zone == 0 && (Hero.Pos - DeepWorld.Iron).magnitude < 50) Voice(Random.value < .6f ? "deep_iron" : "deep_chain", DeepWorld.Iron + Random.insideUnitSphere * 14, 1, Random.Range(.75f, 1.05f)); else if (Zone == 1 && (Hero.Pos - DeepWorld.Bell).magnitude < 34) Voice("deep_creak", DeepWorld.Bell, .7f, Random.Range(1.2f, 1.5f)); else Voice(Random.value < (Zone == 0 ? .5f : .8f) ? "deep_far" : "deep_creak", at, .5f, Random.Range(.6f, .9f) * (Zone == 0 ? 1 : .8f)); }
        }
        void Places()
        {
            var p = Hero.Pos; bool Near(Vector3 q, float r) => (p - q).sqrMagnitude < r * r; string now = Zone == 0 ? InGarden ? "garden" : Near(DeepWorld.Wreck, 27) ? "wreck" : Near(DeepWorld.Iron, 30) ? "iron" : Near(DeepWorld.Fall, 20) ? "fall" : Near(DeepWorld.Vents, 19) ? "vents" : Near(DeepWorld.Crack, 13) ? "crack" : Near(DeepWorld.Cave, 24) && World.Field.At(p) < 17 && p.z > 44 ? "cave" : place : Near(DeepWorld.City, 27) ? "city" : Near(DeepWorld.Throat, 15) && World.Field.At(p) < 7 ? "throat" : Near(DeepWorld.Pit, 19) && p.y < -562 ? "pit" : place; if (Zone == 1 && Sheltered) Task(DeepDaily.Came("bell")); if (now == place) return; place = now; Task(DeepDaily.Came(now)); if (now == "garden" && !SaveService.Data.deepGarden) { SaveService.Data.deepGarden = true; SaveService.Data.pearls += 300; SaveService.Write(); Say("deep_rise", 1); app.DeepHud.Banner("The Ember Garden", Loc.F("Nothing can hunt you here. {0} pearls", 300), 6); return; }
            (string a, string b) = now switch { "garden" => ("The Ember Garden", "Nothing can hunt you here"), "wreck" => ("The Lantern Rose", "She sank with one lamp burning"), "iron" => ("The iron ship", "She stopped halfway down, and her chains never did"), "fall" => ("Whale fall", "One death feeds this floor for fifty years"), "vents" => ("Black smokers", "Water hot enough to melt lead"), "crack" => ("The crack", "Cold water falls through it, into the dark"), "city" => ("The White City", "Towers of stone grown by warm springs"), "throat" => ("The Throat", "Too narrow for anything large"), "pit" => ("The pit", "Four thousand metres, and a light"), _ => ("The Hollow", "Nothing large can follow you here") }; app.DeepHud.Banner(a, b);
        }

        // ---------------------------------------------------------------- camera and lens
        void Look(float dt)
        {
            if (State == DeepState.Lobby) { var w = Life.Find(c => c.Def.id == "blue_whale"); var at = new Vector3(-30 + Mathf.Sin(stateT * .05f) * 5, -13, 22); var to = Vector3.Lerp(w.B.Pos, new Vector3(0, -34, -34), .35f) + (Loc.Arabic ? 1 : -1) * 13 * Vector3.right - at; cam.transform.SetPositionAndRotation(at, stateT < .1f ? Quaternion.LookRotation(to) : Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(to), dt * .7f)); cam.fieldOfView = 52; return; }
            bool still = SaveService.Data.reducedMotion; float extra = 0; foreach (var (b, _, len) in Animals) if (len > 9 && b.Go.activeSelf) extra = Mathf.Max(extra, Mathf.Clamp01(1.5f - (b.Pos - Hero.Pos).magnitude / (len * .675f + 8)) * Mathf.Min(3.4f, len * .28f)); if (Hunter.Striking) extra = Mathf.Max(extra, 2.4f); camExtra = Mathf.Lerp(camExtra, extra, 1 - Mathf.Exp(-dt * 1.2f));
            float open = Mathf.Clamp01(World.Field.At(Hero.Pos) / 5), wantD = Mathf.Lerp(2.3f, 3.3f, open) * Mathf.Lerp(1, Hero.Size, .85f) + camExtra + (dashT > 0 && !still ? 1.1f : 0); var rot = Quaternion.Euler(pitch, yaw, 0); var pivot = Hero.Pos + rot * new Vector3(0, .62f * Hero.Size, 0); float free = World.Field.March(pivot, rot * Vector3.back, wantD + .4f, .38f); dist = free < dist ? Mathf.Lerp(dist, Mathf.Max(.9f, free), 1 - Mathf.Exp(-dt * 16)) : Mathf.Lerp(dist, Mathf.Min(wantD, free), 1 - Mathf.Exp(-dt * 2.6f));
            camPos = Vector3.Lerp(camPos, pivot, 1 - Mathf.Exp(-dt * 13)); if ((camPos - pivot).magnitude > 2.2f) camPos = pivot + (camPos - pivot).normalized * 2.2f; if (stateT < .05f) camPos = pivot; shake = Mathf.MoveTowards(shake, 0, dt * 1.7f); float t = Time.time; var sh = new Vector3(Mathf.PerlinNoise(t * 21, 0) - .5f, Mathf.PerlinNoise(0, t * 21) - .5f, 0) * shake * shake * .9f; var sway = still ? Vector3.zero : new Vector3(Mathf.Sin(t * .41f), Mathf.Sin(t * .57f), 0) * .05f;
            var eye = camPos + rot * (Vector3.back * dist + sh + sway); foreach (var c in Life) if (c.Def.way is DeepWay.Orbit or DeepWay.Pass) eye += c.Push(eye, .5f); eye += Moments.Push(eye, .35f); cam.transform.SetPositionAndRotation(eye, rot * Quaternion.Euler(1.5f, 0, still ? 0 : Hero.Bank * .06f + sh.x * 5)); fov = Mathf.Lerp(fov, 57 + (still ? 0 : Mathf.Clamp(Hero.Vel.magnitude - 6.6f, 0, 10) * .9f + camExtra * 1.4f), 1 - Mathf.Exp(-dt * 4)); cam.fieldOfView = fov;
        }
        void Glass(float dt)
        {
            hurt = Mathf.MoveTowards(hurt, 0, dt * .8f); float near = Hunter.Hunting && State == DeepState.Diving ? Mathf.Clamp01(1.3f - Hunter.Near(Hero.Pos) / 36) : 0; warn = Mathf.MoveTowards(warn, near, dt * .9f); float red = Mathf.Max(hurt, warn * (.45f + .2f * Mathf.Sin(Time.time * 5.2f))); if (State == DeepState.Photo) red = 0;
            if (vig) { vig.intensity.value = (State == DeepState.Photo ? .20f : .26f) + red * .20f + (State == DeepState.Caught ? Mathf.Clamp01(stateT / 2.4f) * .5f : 0); vig.color.value = Color.Lerp(new Color(0, .008f, .02f), new Color(.30f, .012f, .02f), red); } if (bloom) bloom.intensity.value = .42f; if (chroma) chroma.intensity.value = SaveService.Data.reducedMotion || State == DeepState.Photo ? 0 : hurt * .55f; if (grade) grade.saturation.value = Mathf.Lerp(14, -10, hurt * .5f + (HeroLight < .15f ? .3f : 0));
        }
        void OnApplicationPause(bool p) { if (p && State == DeepState.Diving) app.PauseDeep(); }

        // ---------------------------------------------------------------- playtests, films and the book
        /// <summary>Straight to a place, in whichever of the two it lies.</summary>
        public void Jump(Vector3 at, Vector3 look) { int z = at.y < -300 ? 1 : 0; if (z != Zone) { Enter(z); PlaceMusic(); } Put(at, look); HeroLight = 1; whaleCame = true; }
        /// <summary>The book clears the water and lights one animal.</summary>
        public void Shelf(bool on) { Take(); if (on) { State = DeepState.Off; Hero.Go.SetActive(false); Squid.Reset(); Shark.Reset(); Log.Hide(); Moments.Clear(); Light.Zone = 0; foreach (var w in worlds) w.Root.SetActive(false); foreach (var c in crowds) c.gameObject.SetActive(false); } if (vig) vig.intensity.value = .3f; if (bloom) bloom.intensity.value = .42f; }
        public void Stage(Vector3 at, int side) { cam.fieldOfView = 34; var from = at + new Vector3(0, .9f, -13.5f); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at + new Vector3(side * 2.9f, -.75f, 0) - from)); cam.backgroundColor = new Color(.004f, .022f, .045f); Light.Begin(from); Light.Lamp(at + new Vector3(-6, 6, -7), 40, new Color(1.5f, 1.32f, 1.12f) * 5.2f); Light.Lamp(at + new Vector3(7, 3, 6), 26, new Color(.25f, .9f, 1.3f) * 1.5f); Light.Commit(at + Vector3.up * 900, 1, Color.black, Vector3.zero, 999, 0); }
        public void Heal() { Hearts = MaxHearts; hurt = 0; State = DeepState.Diving; }
        public void Whale() { whaleCame = false; whaleT = 99; }
    }
}
