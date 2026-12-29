using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Composition root: starts services, builds screens and routes between them and the session.</summary>
    [RequireComponent(typeof(GameSession))]
    public sealed class App : MonoBehaviour
    {
        public GameSession Game { get; private set; } public HomeScreen Home { get; private set; } public MapScreen Map { get; private set; } public FishScreen Fish { get; private set; } public MissionScreen Missions { get; private set; } public ProfileScreen Profile { get; private set; } public SettingsScreen Settings { get; private set; } public Hud Hud { get; private set; } public DraftScreen Draft { get; private set; } public PauseScreen Pause { get; private set; } public BriefScreen Brief { get; private set; } public ReviveScreen Revive { get; private set; } public ResultScreen Result { get; private set; } public Canvas Canvas { get; private set; } public DeepDive Deep { get; private set; } public DeepCatalog DeepCat => Ui.Cat.deep; public DeepGate DeepGate { get; private set; } public DeepHud DeepHud { get; private set; } public DeepPause DeepPause { get; private set; } public DeepEnd DeepEnd { get; private set; } public DeepBook DeepBook { get; private set; } public DeepShop DeepShop { get; private set; } public DeepPage DeepPage { get; private set; } public DeepPhoto DeepPhoto { get; private set; } public ArenaSession Arena { get; private set; } public ArenaGate ArenaGate { get; private set; } public ArenaCode ArenaCode { get; private set; } public ArenaWait ArenaWait { get; private set; } public ArenaTeam ArenaTeam { get; private set; } public ArenaHud ArenaHud { get; private set; } public ArenaLeave ArenaLeave { get; private set; } public ArenaEnd ArenaEnd { get; private set; } public ArenaPodium ArenaPodium { get; private set; } public ArenaPlayers ArenaPlayers { get; private set; } public ArenaLawBook ArenaLawBook { get; private set; } public LicenceScreen Licences { get; private set; }
        Screen_[] all; Screen_ current; RectTransform safe; Rect lastSafe; Image veil; bool finished; LevelDef shownScene; string[] coach; int coachAt; float coachT; int briefed = -2; Focus focus; LevelToast toast;

        void Awake()
        {
            Game = GetComponent<GameSession>(); PlaytestBot.Prepare();
#if UNITY_STANDALONE
            Desk.Prepare();
#endif
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; Loc.Apply(PlaytestBot.Lang ?? SaveService.Data.lang); Performance.Apply(); Screen.sleepTimeout = SleepTimeout.NeverSleep; Ui.Cat = Game.Catalog; Tweens.Create(transform); AudioDirector.Create(Ui.Cat, transform); Game.Boot();
            if (!EventSystem.current) { var e = new GameObject("Events"); e.transform.SetParent(transform); e.AddComponent<EventSystem>().sendNavigationEvents = false; /* Focus moves between buttons */ e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
            Lumivore.Missions.Roll(); Lumivore.Profile.Start(); Build(); Home_(); if (Ui.Cat.splash && (!PlaytestBot.Active || PlaytestBot.ShowsSplash)) { veil.color = Ui.Abyss.A(0); veil.raycastTarget = true; Splash.Play(Ui.Cat.splash, Canvas.transform, () => veil.raycastTarget = false); } else Tweens.Run(veil, .9f, k => veil.color = Ui.Abyss.A(1 - k)); PlaytestBot.Attach(this);
        }
        void Build()
        {
            lastSafe = default; var cg = new GameObject("Canvas"); cg.transform.SetParent(transform); Canvas = cg.AddComponent<Canvas>(); Canvas.renderMode = RenderMode.ScreenSpaceOverlay; Canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; var cs = cg.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; cg.AddComponent<GraphicRaycaster>();
            safe = Ui.Fill(cg.transform, "Safe"); Canvas.ForceUpdateCanvases(); Hud = new Hud(this, safe, (RectTransform)cg.transform); Home = new HomeScreen(this, safe); Map = new MapScreen(this, safe); Fish = new FishScreen(this, safe); Missions = new MissionScreen(this, safe); Profile = new ProfileScreen(this, safe); Draft = new DraftScreen(this, safe); Pause = new PauseScreen(this, safe); Brief = new BriefScreen(this, safe); Revive = new ReviveScreen(this, safe); Result = new ResultScreen(this, safe); DeepHud = new DeepHud(this, safe, (RectTransform)cg.transform); DeepGate = new DeepGate(this, safe); DeepPause = new DeepPause(this, safe); DeepEnd = new DeepEnd(this, safe); DeepBook = new DeepBook(this, safe); DeepShop = new DeepShop(this, safe); DeepPage = new DeepPage(this, safe); DeepPhoto = new DeepPhoto(this, safe); ArenaHud = new ArenaHud(this, safe, (RectTransform)cg.transform); ArenaGate = new ArenaGate(this, safe); ArenaCode = new ArenaCode(this, safe); ArenaWait = new ArenaWait(this, safe); ArenaTeam = new ArenaTeam(this, safe); ArenaLeave = new ArenaLeave(this, safe); ArenaEnd = new ArenaEnd(this, safe); ArenaPodium = new ArenaPodium(this, safe); ArenaPlayers = new ArenaPlayers(this, safe); ArenaLawBook = new ArenaLawBook(this, safe); Settings = new SettingsScreen(this, safe); Licences = new LicenceScreen(this, safe); all = new Screen_[] { ArenaHud, ArenaGate, ArenaCode, ArenaWait, ArenaTeam, ArenaLeave, ArenaEnd, ArenaPodium, ArenaPlayers, ArenaLawBook, DeepHud, DeepGate, DeepPause, DeepEnd, DeepBook, DeepShop, DeepPage, DeepPhoto, Hud, Home, Map, Fish, Missions, Profile, Draft, Pause, Brief, Revive, Result, Settings, Licences };
            toast = new LevelToast(safe); focus = new Focus(this, cg.transform); veil = Ui.Fill(cg.transform, "Veil").Paint(Ui.Abyss); veil.raycastTarget = false;
            Game.DraftReady += h => { Hud.Quiet(); Draft.Show(); Draft.Deal(h); }; Game.Died += () => { Hud.Quiet(); Revive.Show(); }; Game.Ended += Finished;
        }
        /// <summary>Changes the language and rebuilds the interface in place, so it works from a paused dive too.</summary>
        public void Speak(string lang)
        {
            SaveService.Data.lang = lang; SaveService.Write(); Loc.Apply(lang); bool[] open = System.Array.ConvertAll(all, s => s.Open); int at = System.Array.IndexOf(all, current); Tweens.Clear(); Game.ClearListeners(); Canvas.gameObject.SetActive(false); Destroy(Canvas.gameObject);
            Build(); veil.color = Ui.Abyss.A(0); current = at < 0 ? null : all[at]; for (int i = 0; i < all.Length; i++) if (open[i]) all[i].Show();
        }
        void Update()
        {
#if UNITY_STANDALONE
            Desk.Switched(); if (Settings.Open && Settings.Full != Desk.Full) Settings.Refresh();
#endif
            if (Screen.safeArea != lastSafe) { lastSafe = Screen.safeArea; safe.anchorMin = new Vector2(lastSafe.xMin / Screen.width, 0); safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, 1); } foreach (var s in all) if (s.Open) s.Tick(); Coach(); Screen_ front = null; if (!veil.raycastTarget) foreach (var s in all) if (s.Open && s != Hud && s != DeepHud && s != ArenaHud) front = s; focus.Tick(front); toast.Tick(front != null); if (!Splash.Showing && (Controls.Back || Controls.Close && Game.State != SessionState.Playing && !(Deep && Deep.State == DeepState.Diving) && !(ArenaHud.Open && !ArenaLeave.Open))) { Controls.Use(); Back(); }
        }
        void Back() { if (Licences.Open) { Licences.Hide(); return; } if (!Settings.Open && ArenaBack()) return; if (Deep && Deep.gameObject.activeSelf && !Settings.Open) { if (DeepPhoto.Open) DeepPhoto.Close(); else if (DeepPage.Open) DeepPage.Close(); else if (DeepShop.Open) Open(DeepGate); else if (DeepBook.Open && DeepBook.Viewing) DeepBook.Leave(); else if (DeepPause.Open) DeepPause.Resume(); else if (Deep.State == DeepState.Diving) PauseDeep(); else if (DeepBook.Open || DeepEnd.Open) GateDeep(); else if (DeepGate.Open) LeaveDeep(); return; } if (Brief.Open) Brief.Go(); else if (Settings.Open) Settings.Hide(); else if (Game.State == SessionState.Playing) PauseGame(); else if (Pause.Open) { Pause.Hide(); Game.Pause(false); } else if (current is not HomeScreen && Game.State == SessionState.Attract) Home_(); }

        public LevelDef NextLevel { get { var c = Ui.Cat; for (int i = 0; i < c.levels.Length; i++) if (SaveService.Data.StarsAt(i) == 0 && IsOpen(i)) return c.levels[i]; for (int i = 0; i < c.levels.Length; i++) if (SaveService.Data.StarsAt(i) < 3 && IsOpen(i)) return c.levels[i]; return c.levels[^1]; } }
        public bool IsOpen(int i) => i == 0 || SaveService.Data.TotalStars >= Ui.Cat.biomes[i / LevelDef.PerSea].starsToUnlock && (i % LevelDef.PerSea == 0 || SaveService.Data.StarsAt(i - 1) > 0);
        public void Open(Screen_ s) { if (s == Settings) { s.Show(); return; } foreach (var x in all) if (x != s) x.Hide(); current = s; Game.ShowActors(s != Map && s != Missions && s != Profile && s != ArenaTeam && s != ArenaCode); s.Show(); }
        /// <summary>Menus always sit over a living scene; changing biome swaps the sea behind them.</summary>
        public void Backdrop(LevelDef l) { if (Game.State == SessionState.Attract && shownScene && shownScene.biome == l.biome) return; shownScene = l; Game.Attract(l); }
        /// <summary>Nothing else is open over or beside this screen.</summary>
        public bool Alone(Screen_ s) { foreach (var o in all) if (o != s && o.Open) return false; return s.Open; }
        public void Home_() { Backdrop(NextLevel); Game.ShowHero(Ui.Cat.heroes[SaveService.Data.hero], Ui.Cat.skins[SaveService.Data.skin]); AudioDirector.I.Music(Ui.Cat.menuMusic); Open(Home); }
        /// <summary>The dive's own display steps aside for these, so two texts never sit on top of each other.</summary>
        public bool DialogOpen => Draft.Open || Pause.Open || Brief.Open || Revive.Open || Result.Open;
        void Fade(System.Action mid) { veil.raycastTarget = true; Tweens.Run(veil, .28f, k => veil.color = Ui.Abyss.A(k), 0, () => { mid(); Tweens.Run(veil, .45f, k => veil.color = Ui.Abyss.A(1 - k), .05f, () => veil.raycastTarget = false); }); }
        public void Dive(LevelDef l) => Fade(() => { finished = false; shownScene = null; Game.Begin(l); Open(Hud); bool again = briefed == l.index; briefed = l.index; if (PlaytestBot.SkipsCards || again) Go(l); else { Game.Pause(true); Brief.For(l, () => { Game.Pause(false); Go(l); }); } });
        void Go(LevelDef l) { Hud.Banner(l.endless ? "Endless drift" : l.biome.displayName, l.tide == Tide.Calm ? l.Describe() : $"{l.Describe()}. {Loc.T(l.TideName)}.", 1.9f); StartCoach(l); if (l.tide != Tide.Calm) Hud.Hint("tide_" + l.tide, l.TideLine); }
        public void Leave(bool map = false) => Fade(() => { Game.Quit(); SaveService.Write(); Game.Attract(NextLevel); shownScene = NextLevel; if (map) { AudioDirector.I.Music(Ui.Cat.menuMusic); Open(Map); } else Home_(); });
        public void PauseGame() { if (Game.State != SessionState.Playing) return; Game.Pause(true); Pause.Show(); }
        // ---- The Deep: built the first time someone goes there, so nobody else pays for it
        public void GateDeep() => Fade(() => { DeepBook.Drop(); DeepAlbum.Forget(); if (!Deep) Deep = DeepDive.Create(this, DeepCat, Game.Cam, Game.Volume); Deep.Lobby(); Open(DeepGate); });
        public void DiveDeep(bool bell = false) => Fade(() =>
        {
            Deep.Lobby(); Deep.Begin(bell); Open(DeepHud); DeepHud.Banner(bell ? "The captain's bell" : "The Deep", bell ? "Swim out below. It hunts by sound" : "Follow the cliff down"); if (bell) return; var h = Controls.Last;
            DeepHud.Hint("deep_swim", h == Hands.Pad ? "Left stick swims, right stick looks. X sends a pulse of light." : h == Hands.Keys ? "W swims where you look. Right click to dash, left click for a pulse of light." : "Left thumb swims, right thumb looks around.", 7); DeepHud.Hint("deep_log", DeepStory.Lead, 7);
        });
        // ---- The open sea: other people, over the network
        public void GateArena(string note = null) { ArenaGate.Note = note; Open(ArenaGate); }
        public void JoinArena(ArenaMode mode, int code = 0) { if (!Arena) Arena = ArenaSession.Create(this); Arena.Connect(mode, code); Open(ArenaWait); }
        /// <summary>The fish drifts while a dialog is in front; the sea itself goes on.</summary>
        public bool ArenaBusy => ArenaLeave.Open || ArenaPlayers.Open || ArenaLawBook.Open || Settings.Open || !ArenaHud.Open;
        public void ArenaReady(System.Action mid) => Fade(mid);
        public void ArenaSwimming() { if (!ArenaHud.Open || ArenaEnd.Open) Open(ArenaHud); }
        public void ArenaTeamChanged() { if (ArenaLawBook.Open) ArenaLawBook.Refresh(); if (ArenaTeam.Open) ArenaTeam.Refresh(); else if (Arena.State == ArenaState.Waiting) Open(ArenaTeam); }
        public void ArenaLawsChanged() { if (ArenaLawBook.Open) ArenaLawBook.Refresh(); if (ArenaTeam.Open) ArenaTeam.Refresh(); }
        public void ArenaDied() { ArenaLeave.Hide(); Tweens.Run("arena", 1.3f, _ => { }, 0, () => { if (Arena.State == ArenaState.Dead && !ArenaPodium.Open) { ArenaHud.Hide(); ArenaEnd.Show(); } }); }
        public void ArenaBell() => Open(ArenaPodium);
        /// <summary>The next round takes everyone along, also those who had been eaten.</summary>
        public void ArenaRound() { if (!ArenaPodium.Open) return; if (Arena.State == ArenaState.Dead) Arena.Go(); else Open(ArenaHud); }
        /// <summary>Back to the door, with a word about why if it was not the player's choice.</summary>
        public void ArenaFailed(string why) { Arena.Stop(); if (Game.Lent) Fade(() => { Game.Return(); shownScene = null; Home_(); GateArena(why); }); else GateArena(why); }
        public void LeaveArena() => ArenaFailed(null);
        bool ArenaBack() { if (ArenaLawBook.Open) ArenaLawBook.Hide(); else if (ArenaPlayers.Open) ArenaPlayers.Hide(); else if (ArenaLeave.Open) ArenaLeave.Hide(); else if (ArenaCode.Open) GateArena(); else if (ArenaPodium.Open) { } else if (ArenaWait.Open || ArenaTeam.Open || ArenaEnd.Open) LeaveArena(); else if (ArenaHud.Open) { if (Arena.State == ArenaState.Swimming) ArenaLeave.Show(); } else if (ArenaGate.Open) Home_(); else return false; return true; }
        /// <summary>A short black between two places, for The Deep.</summary>
        public void Through(System.Action mid) => Fade(mid);
        public void PhotoDeep() { if (Deep.State != DeepState.Diving) return; Deep.Photo(true); DeepHud.Hide(); DeepPhoto.Show(); }
        public void PauseDeep() { if (Deep.State != DeepState.Diving) return; Deep.Pause(true); DeepPause.Show(); }
        public void DeepOver(bool caught) { DeepHud.Hide(); DeepPhoto.Hide(); DeepPage.Hide(); Open(DeepEnd); DeepEnd.Fill(caught); }
        public void OpenBook(Screen_ from) => Fade(() => { DeepBook.From(from); Open(DeepBook); });
        public void LeaveDeep() => Fade(() => { DeepBook.Drop(); DeepAlbum.Forget(); Deep.Leave(); Home_(); });
        void OnApplicationFocus(bool f) { if (!f && !PlaytestBot.Active && Deep && Deep.State == DeepState.Diving) PauseDeep(); if (!f && !PlaytestBot.Active && Game && Game.State == SessionState.Playing) PauseGame(); }

        void Finished(bool won)
        {
            if (finished) return; finished = true; var g = Game; var s = SaveService.Data; int stars = Rules.Stars(won, g.HeartsLost, g.Level.EarnsThird(g.Elapsed, g.Stage)); int pearls = Rules.Pearls(g.Score, stars, g.Collected, 1 + .06f * s.upgrades[3]); bool best = g.Level.endless && g.Score >= s.bestEndless && g.Score > 0;
            if (won) { s.AddStat("win"); if (g.HeartsLost == 0) s.AddStat("flawless"); s.SetStars(g.Level.index, stars); } s.pearls += pearls; Lumivore.Profile.Gain(Rules.DiveXp(won, stars, g.Level.endless, g.Score)); SaveService.Write(); Hud.Quiet(); Tweens.Run("results", won ? 1.1f : .3f, _ => { }, 0, () => { Hud.Hide(); Result.Show(); Result.Fill(won, stars, pearls, best); });
        }

        // First dives teach by doing: one line at a time, each cleared by the action it asks for.
        void StartCoach(LevelDef l) { coachAt = 0; coachT = 2.6f; var h = Controls.Last; coach = SaveService.Data.seenHints.Contains("coach") || l.index != 0 ? null : new[] { h == Hands.Pad ? "Move the left stick to swim" : h == Hands.Keys ? "Hold the mouse or use the arrow keys to swim" : "Drag your left thumb to swim", "Eat fish edged in teal. They are smaller than you.", "Stay away from anything edged in red. It can eat you.", h == Hands.Pad ? "Press the bottom button to dash. It spends your light." : h == Hands.Keys ? "Right click or Space to dash. It spends your light." : "Tap the right side to dash. It spends your light." }; }
        void Coach() { if (coach == null || Game.State != SessionState.Playing) return; if ((coachT -= Time.unscaledDeltaTime) > 0) return; if (coachAt >= coach.Length) { SaveService.Data.seenHints.Add("coach"); coach = null; return; } Hud.Hint(null, coach[coachAt++], 4.6f); coachT = 6.5f; }
    }

    /// <summary>Picks a render scale and frame rate the device can hold, then keeps adjusting while playing.</summary>
    public sealed class Performance : MonoBehaviour
    {
        static float scale = 1; float slow, fast; float avg = 16;
        public static void Apply()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; if (Application.isMobilePlatform) { bool low = SystemInfo.systemMemorySize < 3500 || SystemInfo.graphicsMemorySize < 900; scale = Mathf.Min(1, (low ? 720f : 1080f) / Mathf.Min(Screen.width, Screen.height)); if (low) Asset.msaaSampleCount = 1; } Set(scale); DontDestroyOnLoad(new GameObject("Performance").AddComponent<Performance>().gameObject);
        }
        static UniversalRenderPipelineAsset Asset => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; static void Set(float s) { scale = Mathf.Clamp(s, .55f, 1); Asset.renderScale = scale; }
        void Update() { if (!Application.isMobilePlatform) return; avg = Mathf.Lerp(avg, Time.unscaledDeltaTime * 1000, .05f); slow = avg > 19.5f ? slow + Time.unscaledDeltaTime : 0; if (slow > 2) { slow = 0; Set(scale * .88f); } }
    }
}
