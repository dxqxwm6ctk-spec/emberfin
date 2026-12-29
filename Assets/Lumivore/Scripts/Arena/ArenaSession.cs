using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    public enum ArenaState { Off, Connecting, Waiting, Swimming, Dead }
    public enum ArenaMode : byte { Solo, Create, Join, Back }
    /// <summary>What the leader of a team decides. The server holds the real ones and listens to the leader only; the phone just asks and shows.</summary>
    public struct ArenaLaws
    {
        public bool own, friends, calm, hidden, versus; public int round;
        public static ArenaLaws Read(BinaryReader r) { int b = r.ReadByte(); return new ArenaLaws { own = (b & 1) != 0, friends = (b & 2) != 0, calm = (b & 4) != 0, hidden = (b & 8) != 0, versus = (b & 16) != 0, round = r.ReadByte() }; }
        public byte[] Ask => new byte[] { 9, (byte)((own ? 1 : 0) | (friends ? 2 : 0) | (calm ? 4 : 0) | (hidden ? 8 : 0) | (versus ? 16 : 0)), (byte)round };
    }
    public sealed class ArenaMet { public int id, hero; public string name; public bool reported; }
    public struct ArenaWinner { public int id, hero, score; public string name; }
    public struct ArenaMate { public int hero, skin; public int level; public string name; public bool leader, me, swimming, red; }

    /// <summary>The open sea: other people's fish, drawn slightly in the past so they glide, and your own, moved at once here and corrected by the server.</summary>
    public sealed class ArenaSession : MonoBehaviour
    {
        /// <summary>Where the server lives. The phone needs nothing else, so moving it later means changing this line.</summary>
        public const string Home = "wss://emberfin-arena.onrender.com/play"; public static string Address => PlaytestBot.Active ? PlaytestBot.Arg("server", Home) : Home;
        internal struct Sample { public float t, size, leapT; public Vector2 pos; public byte flags; }
        public sealed class Fish { public int id, hero, skin, party; public string name, made; public FishBody body; public TextMeshPro label; public int level; public float half; public Transform badge; public string wrote = ""; public bool shown, typed, wet = true; public int leap; public float light = 1, size = .95f; public Vector2 pos, vel; internal readonly List<Sample> past = new(); }
        /// <summary>One of the little fish everyone feeds on. Ours to eat at once; it comes back if the server disagrees.</summary>
        sealed class Fry { public int id, kind; public float size, sent, heard, gone; public Vector2 last, vel, pos, drift; public FishBody body; }

        public ArenaState State { get; private set; } public bool Lost { get; private set; } /* the line dropped and is being mended */ public bool InSea { get; private set; } public int Code { get; private set; } public bool Leader { get; private set; } public bool TeamStarted { get; private set; } public readonly List<ArenaMate> Mates = new(); public float Since { get; private set; }
        public readonly Dictionary<int, Fish> All = new(); public Fish Me { get; private set; } public readonly Swimmer Self = new(); public readonly List<(int id, int score)> Top = new(); public int Rank { get; private set; } public int Total { get; private set; } public int Humans { get; private set; } public float Rtt { get; private set; } public int Score => Me == null ? 0 : ArenaRules.ScoreOf(Self.Size); public float LastBest { get; private set; }
        public int EndRank, EndBest, EndEaten, EndSeconds, EndPearls; public int EndXp, BellXp; public string EndBy; public bool EndRecord; public int Snaps, Corrections, Eaten, Fed, Reconnects; public float WorstPull; // counted for the playtest
        /// <summary>The round: its clock, who wears the crown and where, and the last prize giving.</summary>
        public bool HasRounds { get; private set; } public bool Bell { get; private set; } public int Round { get; private set; } public int King { get; private set; } public Vector2 KingAt { get; private set; } public float Left => Mathf.Max(0, bellAt - Time.unscaledTime); public readonly List<ArenaWinner> Winners = new(); public int BellPlace, BellTotal, BellScore, BellPearls; float bellAt, crownSaid, lifeAt; int prized; SpriteRenderer crown;
        /// <summary>The team's rules now, and those on their way; an older server sends none, and then they are not offered.</summary>
        public ArenaLaws Laws { get; private set; } public ArenaLaws NextLaws { get; private set; } public bool HasLaws { get; private set; } public bool OwnFull { get; private set; } float lawsAt; public int LawsIn => lawsAt > 0 ? Mathf.Max(1, Mathf.CeilToInt(lawsAt - Time.unscaledTime)) : 0;
        App app; GameSession g; ArenaLink link; ArenaMode mode; uint token; float retryAt, heardAt, pingAt, sendAt, clock, clockSet, alertCool, gulpSound; int seq, killer, chain, sea = -1; byte[] pendingWelcome; readonly Dictionary<int, Fry> fry = new(); readonly Vector2[] was = new Vector2[128]; readonly int[] wasSeq = new int[128]; bool placed, holding; Vector2 ease; float leapOdds, refuseAt; bool told; Transform root; readonly Stack<FishBody> spare = new(); readonly Stack<TextMeshPro> spareText = new(); LeapClip roll, flip; Vector2 look; readonly List<int> gone = new();
        public ArenaBoosts Boosts { get; private set; }
        const float Delay = .13f, Patience = 110;

        public static ArenaSession Create(App a)
        {
            var o = new GameObject("Arena"); o.transform.SetParent(a.transform); var s = o.AddComponent<ArenaSession>(); s.app = a; s.g = a.Game; s.root = new GameObject("ArenaFish").transform; s.root.SetParent(o.transform); s.Boosts = new ArenaBoosts(s.root); var all = LeapClip.Read(Ui.Cat.leap.text); s.roll = LeapClip.Find(all, "leap"); s.flip = LeapClip.Find(all, "flip");
            return s;
        }

        // ---- the line
        public void Connect(ArenaMode m, int code = 0) { Stop(); told = false; prized = 0; mode = m; Code = code; token = 0; State = ArenaState.Connecting; Since = Time.unscaledTime; Dial(); }
        void Dial()
        {
            var s = SaveService.Data; _ = ArenaNames.Mine; var w = new MemoryStream(); var b = new BinaryWriter(w); b.Write((byte)1); b.Write(ArenaRules.Proto); b.Write((byte)s.hero); b.Write((byte)s.skin); b.Write((byte)s.arenaA); b.Write((byte)s.arenaB); b.Write((byte)s.arenaNum); b.Write((byte)mode); b.Write((uint)Code); b.Write(token);
            var typed = System.Text.Encoding.UTF8.GetBytes(s.arenaName ?? ""); var named = new byte[typed.Length + 1]; named[0] = 5; typed.CopyTo(named, 1); /* sent even when empty: it tells the server we can read names */ mateNames.Clear(); sentLevel = Profile.Level; link = new ArenaLink(Address, named, new byte[] { 7, (byte)sentLevel }, w.ToArray()); heardAt = pingAt = Time.unscaledTime; retryAt = 0;
        }
        /// <summary>Leaves for good: the line, the team and every fish.</summary>
        public void Stop() { link?.Leave(); link = null; State = ArenaState.Off; Lost = false; pendingWelcome = null; Code = 0; token = 0; Mates.Clear(); Clear(); InSea = false; lifeAt = 0; sea = -1; HasRounds = Bell = false; King = 0; Met.Clear(); Laws = NextLaws = default; HasLaws = OwnFull = false; lawsAt = 0; }
        int sentLevel; void TellLevel() { int l = Profile.Level; if (l == sentLevel || link == null) return; sentLevel = l; link.Send(new byte[] { 7, (byte)l }); }
        /// <summary>One life or one round, written into the player's numbers. The caller writes the save.</summary>
        int Count(int best, int eaten, int place) { var s = SaveService.Data; s.AddStat("arena"); s.AddStat("arena_eaten", eaten); if (lifeAt > 0) s.AddStat("arena_secs", Mathf.Min(3600, Mathf.RoundToInt(Time.unscaledTime - lifeAt))); lifeAt = 0; if (place is > 0 and < 4) s.AddStat("arena_top3"); int xp = Rules.ArenaXp(best, eaten, place); Profile.Gain(xp); TellLevel(); return xp; }
        void OnDestroy() => link?.Leave();
        public void Go() { link?.Send(new byte[] { 4 }); }
        public void Cut() => link?.Drop();
        void Mend()
        {
            if (link == null) { if (retryAt > 0 && Time.unscaledTime > retryAt) Dial(); return; }
            if (link.Open && Time.unscaledTime - heardAt > 6) link.Drop(); if (!link.Ended) return; int why = link.Code; if (PlaytestBot.Active) Debug.Log($"[Arena] line ended {why} {link.Why}"); link = null;
            if (why is >= 4000 and < 5000) { app.ArenaFailed(why switch { 4001 => "This version is too old for the open sea. Update the game.", 4002 or 4008 => "The open sea is full. Try again in a moment.", 4003 => "No team has that code.", 4004 => "That team is full.", _ => "The line to the sea broke. Try again." }); return; }
            if (State != ArenaState.Connecting && !Lost) { Lost = true; Since = Time.unscaledTime; Reconnects++; mode = ArenaMode.Back; } if (Time.unscaledTime - Since > Patience) { app.ArenaFailed("The sea did not answer. Check your connection and try again."); return; } retryAt = Time.unscaledTime + 1.2f;
        }
        void Update()
        {
            if (State == ArenaState.Off) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); while (link != null && link.Inbox.TryDequeue(out var m)) { heardAt = Time.unscaledTime; try { Read(m); } catch (EndOfStreamException) { Debug.LogWarning("[Arena] short message " + m[0]); } }
            Mend(); if (State == ArenaState.Off) return; if (link != null && link.Open && Time.unscaledTime > pingAt) { pingAt = Time.unscaledTime + 2; var p = new byte[5]; p[0] = 3; System.BitConverter.GetBytes((uint)(Time.unscaledTime * 1000)).CopyTo(p, 1); link.Send(p); }
            if (Lost && State == ArenaState.Dead && link != null && link.Open) Lost = false; if (InSea) Swim(dt); if (refuseAt > 0 && Time.unscaledTime > refuseAt && InSea) { refuseAt = 0; if (NameRefused && !told) { told = true; app.ArenaHud.Say(Loc.T("That name is not allowed here. Pick another.")); } }
        }

        // ---- what the server says
        static float P(BinaryReader r) => r.ReadInt16() * .01f; static Vector2 V(BinaryReader r) { float x = P(r); return new Vector2(x, P(r)); }
        void Read(byte[] m)
        {
            if (pendingWelcome != null && m[0] is not (10 or 18 or 21 or 23 or 28 or 29)) { early.Add(m); return; } using var r = new BinaryReader(new MemoryStream(m)); switch (r.ReadByte())
            {
                case 10: Welcome(m); break;
                case 11: if (InSea) Snapshot(r); break;
                case 12: Who(r); break;
                case 13: { int id = r.ReadUInt16(); if (All.TryGetValue(id, out var f) && f != Me) { if (f.shown) g.Fx.Bubbles(f.pos, 14); Remove(f); } break; }
                case 14: if (InSea) Shoals(r); break;
                case 15: for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadUInt16(), by = r.ReadUInt16(); if (!fry.TryGetValue(id, out var f)) continue; bool mine = Me != null && by == Me.id; if (mine) Fed++; if (f.gone == 0) { if (mine) Gulp(f); else if (f.body && Loud(f.pos) > .4f) { g.Fx.Bubbles(f.pos, 4); if (All.TryGetValue(by, out var o)) o.body?.SnapJaw(); } } Drop(f); } break;
                case 16: Killed(r.ReadUInt16(), r.ReadUInt16(), V(r)); break;
                case 17: Dead(r); break;
                case 18: { float ms = (uint)(Time.unscaledTime * 1000) - r.ReadUInt32(); if (ms is >= 0 and < 60000) Rtt = Rtt == 0 ? ms : Mathf.Lerp(Rtt, ms, .3f); break; }
                case 19: Humans = r.ReadByte(); Total = r.ReadByte(); Rank = r.ReadByte(); Top.Clear(); for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadUInt16(); Top.Add((id, (int)r.ReadUInt32())); } break;
                case 25: if (InSea) Clock(r); break;
                case 26: if (InSea) Prizes(r); break;
                case 20: Bitten(r.ReadUInt16(), r.ReadUInt16(), V(r)); break;
                case 21: Lobby(r); break;
                case 22: for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadUInt16(); string s = Typed(r); if (!All.TryGetValue(id, out var f)) continue; if (s == "") Met.RemoveAll(x => x.id == id && !x.reported); else if (f != Me) { Met.RemoveAll(x => x.id == id || x.name == s); Met.Insert(0, new ArenaMet { id = id, hero = f.hero, name = s }); if (Met.Count > 30) Met.RemoveAt(30); } f.typed = s != ""; f.wrote = s; Call(f); } break;
                case 27: for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadUInt16(), l = r.ReadByte(); if (All.TryGetValue(id, out var f)) { f.level = l; ShowLevel(f); } } break;
                case 28: mateLevels.Clear(); for (int n = r.ReadByte(); n > 0; n--) mateLevels.Add(r.ReadByte()); break;
                case 29: Rules_(r); break;
                case 31: if (InSea) Boosts.Read(r); break;
                case 32: if (InSea) Boost(r); break;
                case 30: Blue = (int)r.ReadUInt32(); Red = (int)r.ReadUInt32(); break;
                case 23: mateNames.Clear(); for (int n = r.ReadByte(); n > 0; n--) { string s = Typed(r); mateNames.Add(Hidden(s) ? "" : s); } break;
            }
        }
        readonly List<int> mateLevels = new(); readonly List<string> mateNames = new(); static string Typed(BinaryReader r) => ArenaNames.Clean(System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())));
        // ---- typed names somebody would rather not see
        /// <summary>People with a typed name met in this sea, the latest first; also those who have left.</summary>
        public readonly List<ArenaMet> Met = new();
        public static bool Hidden(string s) => s != "" && SaveService.Data.hiddenNames.Contains(s);
        void Call(Fish f) { f.name = f.wrote == "" || f != Me && Hidden(f.wrote) ? f.made : f.wrote; if (f.label) { f.label.Say(f.name, true); ShowLevel(f); } }
        public void Hide(string s, bool on) { var l = SaveService.Data.hiddenNames; l.Remove(s); if (on) l.Add(s); if (l.Count > 300) l.RemoveAt(0); SaveService.Write(); foreach (var f in All.Values) if (f.wrote == s) Call(f); }
        public void Ask(ArenaLaws l) { if (Leader && HasLaws) link?.Send(l.Ask); }
        void Rules_(BinaryReader r)
        {
            var was = Laws; bool first = !HasLaws, waiting = lawsAt > 0; Laws = ArenaLaws.Read(r); NextLaws = ArenaLaws.Read(r); int left = r.ReadByte(); OwnFull = r.ReadByte() == 1; lawsAt = left > 0 ? Time.unscaledTime + left : 0; HasLaws = true; app.ArenaLawsChanged(); if (first || !InSea) return;
            if (left > 0) { app.ArenaHud.Say(Loc.F("The rules change in {0} seconds", left)); return; } if (was.friends != Laws.friends) { app.ArenaHud.Say(Loc.T(Laws.friends ? "Friends can eat each other now" : "Friends are safe from each other now")); AudioDirector.Play(Laws.friends ? "alert" : "bloom", .5f); }
            if (was.hidden != Laws.hidden) app.ArenaHud.Say(Loc.T(Laws.hidden ? "Your friends are hidden now" : "You can see your friends now"));
            if (was.calm != Laws.calm) app.ArenaHud.Say(Loc.T(Laws.calm ? "Computer fish leave you alone now" : "Computer fish are hunting again")); if (waiting && was.round != Laws.round) app.ArenaHud.Say(Loc.T("The next round has a new length"));
        }
        /// <summary>Tells the server, which takes the name away for everyone once enough people have said so. It is hidden here at once.</summary>
        public void Report(ArenaMet m) { m.reported = true; link?.Send(new byte[] { 8, (byte)m.id, (byte)(m.id >> 8) }); Hide(m.name, true); }
        /// <summary>The server kept its own name for us, because it does not allow the typed one.</summary>
        public bool NameRefused => Me != null && !Me.typed && !string.IsNullOrEmpty(SaveService.Data.arenaName);
        void Lobby(BinaryReader r)
        {
            Code = (int)r.ReadUInt32(); TeamStarted = r.ReadByte() == 1; Mates.Clear(); Leader = false; for (int n = r.ReadByte(); n > 0; n--) { int h = r.ReadByte(), k = r.ReadByte(), a = r.ReadByte(), b = r.ReadByte(), num = r.ReadByte(), f = r.ReadByte(); Mates.Add(new ArenaMate { level = Mates.Count < mateLevels.Count ? mateLevels[Mates.Count] : 0, hero = h % Ui.Cat.heroes.Length, skin = k % Ui.Cat.skins.Length, name = Mates.Count < mateNames.Count && mateNames[Mates.Count] != "" ? mateNames[Mates.Count] : ArenaNames.Of(a, b, num), leader = (f & 1) != 0, me = (f & 2) != 0, swimming = (f & 4) != 0, red = (f & 8) != 0 }); if ((f & 3) == 3) Leader = true; }
            if (State == ArenaState.Connecting) State = ArenaState.Waiting; if (Lost && State == ArenaState.Waiting) Lost = false; if (Lost && State == ArenaState.Dead) Lost = false; app.ArenaTeamChanged();
        }
        Fish Who(BinaryReader r)
        {
            int id = r.ReadUInt16(), h = r.ReadByte(), k = r.ReadByte(), a = r.ReadByte(), b = r.ReadByte(), n = r.ReadByte(), party = r.ReadUInt16(); if (All.TryGetValue(id, out var old)) Remove(old);
            var f = new Fish { id = id, hero = h % Ui.Cat.heroes.Length, skin = k % Ui.Cat.skins.Length, name = ArenaNames.Of(a, b, n), made = ArenaNames.Of(a, b, n), party = party }; All[id] = f; return f;
        }
        void Shoals(BinaryReader r)
        {
            float t = r.ReadUInt32() * .001f, now = Time.unscaledTime; for (int n = r.ReadByte(); n > 0; n--)
            {
                int id = r.ReadUInt16(), kind = r.ReadByte() % ArenaRules.Fry.Length; var p = V(r); if (!fry.TryGetValue(id, out var f) || f.kind != kind) { if (f != null) Drop(f); f = fry[id] = new Fry { id = id, kind = kind, size = ArenaRules.FrySize(kind, id), last = p, pos = p, sent = t }; }
                float gap = t - f.sent; if (gap > .02f) { f.vel = gap < .8f ? Vector2.ClampMagnitude((p - f.last) / gap, 8) : Vector2.zero; f.last = p; f.sent = t; } f.heard = now;
            }
        }
        void Drop(Fry f) { if (f.body) { f.body.gameObject.SetActive(false); spare.Push(f.body); f.body = null; } fry.Remove(f.id); }
        /// <summary>The first welcome waits for the screen to go dark, then the sea is built behind it.</summary>
        void Welcome(byte[] m) { bool fresh = !InSea; Lost = false; if (!fresh) { Enter(m); return; } if (pendingWelcome != null) { pendingWelcome = m; return; } pendingWelcome = m; State = ArenaState.Swimming; early.Clear(); app.ArenaReady(() => { if (pendingWelcome == null) return; var w = pendingWelcome; pendingWelcome = null; InSea = true; Enter(w); foreach (var e in early) Read(e); early.Clear(); }); }
        readonly List<byte[]> early = new();
        void Enter(byte[] m)
        {
            using var r = new BinaryReader(new MemoryStream(m)); r.ReadByte(); r.ReadByte(); token = r.ReadUInt32(); int me = r.ReadUInt16(), biome = r.ReadByte(), seed = r.ReadUInt16(); float half = r.ReadUInt16() * .1f; Clear(); if (sea != seed * 256 + biome) { sea = seed * 256 + biome; Met.Clear(); g.Lend(Ui.Cat.biomes[biome % Mathf.Min(6, Ui.Cat.biomes.Length)], seed, half); }
            for (int n = r.ReadByte(); n > 0; n--) Who(r); Me = All.TryGetValue(me, out var f) ? f : null; if (Me != null) OnRed = (Me.party & 1) != 0; Blue = Red = 0; Met.RemoveAll(x => x.id == me); placed = false; State = ArenaState.Swimming; if (lifeAt == 0) lifeAt = Time.unscaledTime; g.Input.Clear(); chain = 0; Self.Leap = 0; Self.DashT = 0; Self.LeapRest = 0; Self.Light = 1; Self.Vel = Vector2.zero; clockSet = 0; refuseAt = Time.unscaledTime + 1.5f; app.ArenaSwimming();
        }
        void Clear() { foreach (var f in All.Values) Park(f); All.Clear(); foreach (var f in new List<Fry>(fry.Values)) Drop(f); Me = null; Top.Clear(); Boosts.Clear(); }
        void Remove(Fish f) { Park(f); All.Remove(f.id); }
        void Park(Fish f) { if (f.body) { f.body.gameObject.SetActive(false); spare.Push(f.body); f.body = null; } if (f.label) { f.label.gameObject.SetActive(false); spareText.Push(f.label); f.label = null; } f.shown = false; }

        void Snapshot(BinaryReader r)
        {
            float t = r.ReadUInt32() * .001f, now = Time.unscaledTime, off = t - now; int ack = r.ReadUInt16(); if (clockSet == 0 || Mathf.Abs(off - clock) > 1) clock = off; else clock = Mathf.Lerp(clock, off, off > clock ? .2f : .02f); clockSet = now; // the quickest messages tell the time best
            for (int n = r.ReadByte(); n > 0; n--)
            {
                int id = r.ReadUInt16(); var p = V(r); float size = r.ReadUInt16() * .001f, light = r.ReadByte() / 255f; byte fl = r.ReadByte(); float lt = r.ReadByte() / 255f; if (!All.TryGetValue(id, out var f)) continue; f.light = light; if (f.past.Count > 0 && f.past[^1].t >= t) continue;
                f.past.Add(new Sample { t = t, pos = p, size = size, flags = fl, leapT = lt }); if (f.past.Count > 24) f.past.RemoveAt(0); if (f == Me) Reconcile(ack, p, size, light, fl, lt);
            }
        }
        /// <summary>Compares where the server has us with where we were when it heard that input, and leans toward it. Small differences are only the time between two ticks.</summary>
        void Reconcile(int ack, Vector2 p, float size, float light, byte fl, float lt)
        {
            Self.Size = size; int leap = (fl & 4) != 0 ? 2 : (fl & 2) != 0 ? 1 : 0; if (!placed) { placed = true; ease = Vector2.zero; Self.Pos = p; Self.Light = light; Self.Leap = leap; Self.LeapT = lt; Self.Face = p.x > 0 ? Vector2.left : Vector2.right; for (int i = 0; i < wasSeq.Length; i++) wasSeq[i] = -1; look = p; g.Rig.Snap(p, size); return; }
            Self.Light = Mathf.Lerp(Self.Light, light, .15f); leapOdds = (Self.Leap != 0) != (leap != 0) ? leapOdds + 1 : 0; if (leapOdds > 5 + Rtt / 50) { leapOdds = 0; Self.Leap = leap; Self.LeapT = lt; Self.Pos = p; if (leap == 0) Self.LeapRest = ArenaRules.LeapRest; return; }
            int k = ack & 127; if (wasSeq[k] != ack) return; var err = p - was[k]; if (Self.Leap != 0 || leap != 0) err.y = 0; float e = err.magnitude; WorstPull = Mathf.Max(WorstPull, e); if (e < .25f + Self.Vel.magnitude * .06f) return; Corrections++; if (e > 6) { Snaps++; Self.Pos = p; for (int i = 0; i < wasSeq.Length; i++) wasSeq[i] = -1; return; }
            err *= .18f; Self.Pos += err; ease -= err; /* the eye never sees the correction as a jump */ for (int i = 0; i < was.Length; i++) was[i] += err;
        }

        void Clock(BinaryReader r)
        {
            bool first = !HasRounds, was = Bell; HasRounds = true; Bell = r.ReadByte() == 1; bellAt = Time.unscaledTime + r.ReadUInt16() * .1f; Round = r.ReadUInt16(); int king = r.ReadUInt16(); KingAt = V(r); if (was && !Bell) { King = 0; lifeAt = Me != null ? Time.unscaledTime : 0; app.ArenaRound(); app.ArenaHud.Say(Loc.T("A new round. Everyone starts small")); AudioDirector.Play("bloom", .6f); }
            if (king == King) return; int old = King; King = king; if (first || Bell || Me == null) return; float now = Time.unscaledTime;
            if (king == Me.id) { app.ArenaHud.Say(Loc.T("The crown is yours. Keep it")); AudioDirector.Play("evolve", .7f); Haptics.Tap(40); if (Me.shown) g.Fx.Motes(Me.pos, 26, new Color(1, .74f, .24f), 5, .28f); crownSaid = now; }
            else if (king != 0 && (old == Me.id || now > crownSaid + 12) && All.TryGetValue(king, out var f)) { app.ArenaHud.Say(Loc.F(old == Me.id ? "{0} took your crown" : "{0} wears the crown", f.name)); crownSaid = now; }
        }
        /// <summary>The bell. What this life earned is paid out here, once, because the next round starts from nothing.</summary>
        void Prizes(BinaryReader r)
        {
            int number = r.ReadUInt16(); BellTotal = r.ReadByte(); BellPlace = r.ReadByte(); BellScore = (int)r.ReadUInt32(); int best = (int)r.ReadUInt32(), eaten = r.ReadUInt16(); Winners.Clear();
            for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadUInt16(), h = r.ReadByte(); r.ReadByte(); int a = r.ReadByte(), b = r.ReadByte(), num = r.ReadByte(); r.ReadUInt16(); int score = (int)r.ReadUInt32(); string typed = Typed(r); Winners.Add(new ArenaWinner { id = id, hero = h % Ui.Cat.heroes.Length, score = score, name = typed != "" && (id == Me?.id || !Hidden(typed)) ? typed : ArenaNames.Of(a, b, num) }); }
            if (Winners.Count > 0) King = Winners[0].id; if (prized != number) { prized = number; BellPearls = BellXp = 0; if (BellPlace > 0) { BellPearls = Mathf.Min(80, best / 150 + eaten * 4) + (Laws.own ? 0 : BellPlace switch { 1 => 60, 2 => 40, 3 => 25, _ => 0 }); /* a sea with rules of its own gives no prizes, crowns or records */ var s = SaveService.Data; s.pearls += BellPearls; if (!Laws.own) { s.arenaBest = Mathf.Max(s.arenaBest, best); if (BellPlace == 1) s.arenaCrowns++; } BellXp = Count(best, eaten, Laws.own ? 0 : BellPlace); SaveService.Write(); } AudioDirector.Play(BellPlace is > 0 and < 4 ? "win" : "evolve", .8f); }
            app.ArenaBell();
        }
        /// <summary>How high a crown sits, as a share of the body: the point on the head above the eyes.</summary>
        static Vector3 Brow(string species) => species switch { "ember" => new(.26f, .205f, 0), "lumi" => new(.26f, .25f, 0), "puffer" => new(.26f, .215f, 0), "barracuda" => new(.24f, .062f, 0), "angler" => new(.18f, .215f, 0), _ => new(.24f, .20f, 0) };
        /// <summary>The crown rides on the head of the biggest fish and turns with it, somersaults included.</summary>
        void Crown()
        {
            var f = King != 0 && All.TryGetValue(King, out var k) && k.shown && k.body ? k : null; if (!crown) { if (f == null) return; crown = new GameObject("Crown").AddComponent<SpriteRenderer>(); crown.transform.SetParent(root); crown.sprite = Ui.Cat.crown; crown.sortingOrder = 17; } if (crown.enabled != (f != null)) crown.enabled = f != null; if (f == null) return;
            var t = f.body.transform; float w = Mathf.Max(f.size * .29f, .5f); var at = t.TransformPoint(Brow(f.body.Def.id)); Vector2 up = t.up, fwd = f.body.Forward; crown.transform.SetPositionAndRotation(new Vector3(at.x, at.y, -.3f) + (Vector3)(up * w * .20f), Quaternion.LookRotation(Vector3.forward, (up + fwd * .18f).normalized)); crown.transform.localScale = Vector3.one * (w / 4.64f);
        }

        // ---- what happens in the water
        float Loud(Vector2 at) => Mathf.Clamp01(1.15f - (at - look).magnitude / 26);
        void Gulp(Fry f) { Me.body?.Pulse(.10f); Me.body?.SnapJaw(); g.Fx.Bubbles(f.pos, 5); Self.Light = Mathf.Min(1, Self.Light + .05f); if (Time.unscaledTime < gulpSound) return; chain = Time.unscaledTime - gulpSound < 1.4f ? Mathf.Min(chain + 1, 7) : 0; gulpSound = Time.unscaledTime + .07f; AudioDirector.Play("eat_" + Random.Range(0, 3), .65f, Random.Range(.95f, 1.05f) + chain * .02f); Haptics.Tap(8); }
        void Killed(int v, int k, Vector2 at)
        {
            if (!InSea) return; All.TryGetValue(v, out var f); All.TryGetValue(k, out var by); var c = f?.body ? f.body.GlowColor : Color.white; float s = f?.size ?? 1; if (f != null && f.shown) { g.Fx.Ring(at, s * 1.6f, c, .5f); g.Fx.Bubbles(at, 18); } by?.body?.SnapJaw(); by?.body?.Pulse(.2f);
            if (Me != null && k == Me.id) { Eaten++; g.Fx.Motes(at, 22, Color.Lerp(c, new Color(1, .74f, .34f), .5f), 5, .26f); g.Rig.Shake(.34f); g.Rig.Punch(.3f); AudioDirector.Play("eat_big", .8f); Haptics.Tap(30); if (f != null) app.ArenaHud.Say(Loc.F("You ate {0}", f.name)); Self.Light = 1; }
            else { if (Loud(at) > 0) AudioDirector.Play("eat_big", .4f * Loud(at)); if (Mate(by) && f != null && f != Me) app.ArenaHud.Say(Loc.F("{0} ate {1}", by.name, f.name)); }
            if (f == null) return; if (f == Me) { killer = k; EndBy = by?.name; g.Fx.Motes(at, 40, c, 5, .3f); g.Rig.Shake(.85f); g.Rig.Aberrate(1); AudioDirector.Duck(.3f); AudioDirector.Play("hurt"); Haptics.Tap(60); Me = null; } Remove(f);
        }
        void Boost(BinaryReader r)
        {
            int was = Boosts.Times; if (Boosts.Hold(r)) { int n = Boosts.Times; app.ArenaHud.Say(Loc.F("x{0}. You grow {0} times faster", n)); AudioDirector.Play(n > 4 ? "evolve" : "bloom", .7f); Haptics.Tap(n > 4 ? 40 : 20); if (Me != null && Me.shown) { g.Fx.Motes(Me.pos, 12 + n * 3, ArenaBoosts.Tint(n), 5, .28f); g.Fx.Ring(Me.pos, Self.Size * 1.5f, ArenaBoosts.Tint(n), .5f); } }
            else if (was > 1 && Boosts.Times == 1) AudioDirector.Play("tap", .5f, .7f);
        }
        void Bitten(int v, int k, Vector2 at)
        {
            if (!InSea) return; g.Fx.Ring(at, 1.4f, new Color(1, .7f, .3f), .35f); g.Fx.Bubbles(at, 8); if (All.TryGetValue(v, out var f) && f.body) f.body.Hit = 1; if (Me == null) return; if (k == Me.id) { Self.DashT = 0; Self.Vel = -Self.Face * 7; Self.Light = Mathf.Min(1, Self.Light + ArenaRules.DashCost); AudioDirector.Play("eat_big", .55f, 1.2f); Haptics.Tap(20); g.Rig.Punch(.15f); app.ArenaHud.Say(Loc.T("You took a bite")); }
            else if (v == Me.id) { AudioDirector.Play("hurt", .6f, 1.25f); Haptics.Tap(40); g.Rig.Shake(.5f); app.ArenaHud.Flash(); app.ArenaHud.Say(Loc.T("Something bit your tail")); }
        }
        void Dead(BinaryReader r)
        {
            r.ReadUInt16(); EndRank = r.ReadByte(); EndBest = (int)r.ReadUInt32(); EndEaten = r.ReadUInt16(); EndSeconds = r.ReadUInt16(); State = ArenaState.Dead; token = 0; Boosts.Lost(); Self.Leap = 0; var s = SaveService.Data; EndRecord = !Laws.own && EndBest > s.arenaBest; if (!Laws.own) s.arenaBest = Mathf.Max(s.arenaBest, EndBest); EndPearls = Mathf.Min(80, EndBest / 150 + EndEaten * 4); s.pearls += EndPearls; EndXp = Count(EndBest, EndEaten, 0); SaveService.Write(); app.ArenaDied();
        }
        /// <summary>A match splits the team in two: the first side carries an even number, the second the odd one after it.</summary>
        public int Blue { get; private set; } public int Red { get; private set; } public bool OnRed { get; private set; } public int Ours => OnRed ? Red : Blue; public int Theirs => OnRed ? Blue : Red;
        public void Cross() => link?.Send(new byte[] { 10 });
        public bool Foe(Fish f) => Laws.versus && f != null && f.party != 0 && f != Me && (f.party & 1) != (OnRed ? 1 : 0);
        /// <summary>A team mate the leader lets you pick out. A hidden one looks like anybody else.</summary>
        public bool Seen(Fish f) => Mate(f) && !Laws.hidden;
        public bool Mate(Fish f) => f != null && Me != null && f != Me && f.party != 0 && f.party == Me.party;

        /// <summary>Whether one fish may ever eat the other: friends only if their leader allows it, and computer fish in a calm sea leave people alone.</summary>
        bool Fair(Fish eater, Fish prey) => eater.party != 0 && eater.party == prey.party ? Laws.friends : !(Laws.own && Laws.calm && eater.party == 0 && prey.party != 0);
        public bool Fair(Fish other, bool eats) => Me != null && other != null && (eats ? Fair(other, Me) : Fair(Me, other));

        void Swim(float dt)
        {
            float now = Time.unscaledTime; if (Me != null && placed) Steer(dt, now); float at = now + clock - Delay;
            foreach (var f in All.Values) if (f != Me) Ghost(f, at, dt);
            if (Me != null && placed) { ease *= Mathf.Exp(-dt * 7); Me.pos = Self.Pos + ease; Me.vel = Self.Vel; Me.size = Self.Size; Me.light = Self.Light; Show(Me, true, Self.Leap, Self.LeapT, dt); } School(dt); Jaws(); Labels(); Crown(); Boosts.Tick(-g.Cam.transform.position.z);
            if (Me != null) look = Self.Leap != 0 && Me.body ? Me.body.Pos : Self.Pos + ease; else if (All.TryGetValue(killer, out var k) && k.shown) look = Vector2.Lerp(look, k.pos, 1 - Mathf.Exp(-dt * 2)); var rig = g.Rig; float size = Me != null ? Self.Size : 1.6f; rig.Air = Me != null && Self.Leap != 0; rig.Danger = danger; rig.Tick(look, Me != null ? Self.Vel : Vector2.zero, size, 0, false, dt, dt);
            g.Drift(dt, look); var body = Me?.body; g.Sea.Commit(new Vector3(look.x, look.y, 0), Me != null ? Mathf.Lerp(3.4f, 8.2f, Self.Light) * (.75f + Self.Size * .42f) : .1f, body ? Color.Lerp(body.GlowColor, new Color(1, .80f, .52f), .35f) : Color.white, Me != null ? Mathf.Lerp(.35f, .85f, Self.Light) + g.LentBiome.darkness * .7f : 0);
        }
        float danger;
        void Steer(float dt, float now)
        {
            bool free = !app.ArenaBusy; if (free) g.Input.Tick(g.Cam, Self.Pos); else g.Input.Clear(); var stick = free ? g.Input.Stick : Vector2.zero; Self.Stick = stick; bool dash = free && g.Input.Dash; if (dash) { Self.WantDash = true; holding = true; }
            int ev = ArenaRules.Move(Self, dt); if (ev == 1 && Me.body) { Me.body.Lunge = 1; g.Fx.Bubbles(Self.Pos, 14); AudioDirector.Play("dash", .7f, Random.Range(.94f, 1.08f)); Haptics.Tap(); }
            if (now < sendAt && !dash) return; sendAt = now + .05f; seq = seq + 1 & 65535; was[seq & 127] = Self.Pos; wasSeq[seq & 127] = seq; link?.Send(new[] { (byte)2, (byte)seq, (byte)(seq >> 8), (byte)(sbyte)Mathf.RoundToInt(stick.x * 127), (byte)(sbyte)Mathf.RoundToInt(stick.y * 127), (byte)(holding ? 1 : 0) }); holding = false;
        }
        /// <summary>Someone else's fish, between the two snapshots around the moment being drawn; carried on a little when the next one is late.</summary>
        void Ghost(Fish f, float at, float dt)
        {
            var p = f.past; if (p.Count == 0 || at - p[^1].t > .8f) { if (f.shown) { f.shown = false; if (f.body) f.body.gameObject.SetActive(false); } if (p.Count > 0 && at - p[^1].t > 3) p.Clear(); return; }
            while (p.Count > 2 && p[1].t < at) p.RemoveAt(0); var a = p[0]; var b = p.Count > 1 ? p[1] : a; float span = b.t - a.t, k = span > 0 ? Mathf.Clamp((at - a.t) / span, 0, 1 + Mathf.Min(.2f / span, 3)) : 0; if (span > .6f) k = 1; var pos = Vector2.LerpUnclamped(a.pos, b.pos, k); var vel = span > 0 && span <= .6f ? (b.pos - a.pos) / span : Vector2.zero; bool far = (pos - f.pos).sqrMagnitude > 36;
            f.pos = !f.shown || far ? pos : Vector2.Lerp(f.pos, pos, 1 - Mathf.Exp(-dt * 30)); f.vel = Vector2.Lerp(f.vel, vel, 1 - Mathf.Exp(-dt * 14)); f.size = Mathf.Lerp(a.size, b.size, Mathf.Clamp01(k)); var s = k < .5f ? a : b; int leap = (s.flags & 4) != 0 ? 2 : (s.flags & 2) != 0 ? 1 : 0; float lt = leap == 0 ? 0 : (a.flags & 6) == (b.flags & 6) ? Mathf.LerpUnclamped(a.leapT, b.leapT, k) : s.leapT; bool dashed = (b.flags & 1) != 0 && (a.flags & 1) == 0;
            Show(f, false, leap, Mathf.Clamp01(lt), dt); if (dashed && f.body && f.body.Lunge < .2f) { f.body.Lunge = 1; g.Fx.Bubbles(f.pos, 6); }
        }
        void Show(Fish f, bool me, int leap, float leapT, float dt)
        {
            var hero = Ui.Cat.heroes[f.hero]; if (!f.body)
            {
                var b = f.body = spare.Count > 0 ? spare.Pop() : FishBody.Create(root); b.gameObject.SetActive(true); b.Free = true; b.Z = me ? 0 : (f.id % 7 - 3) * .03f; b.Setup(hero.species, f.size, f.pos, f.vel.x >= 0); var k = Ui.Cat.skins[f.skin]; b.HueSV = new Vector4(k.hue < 0 ? 0 : Mathf.DeltaAngle(hero.species.baseHue, k.hue) * Mathf.Deg2Rad, k.saturation, k.value, 0); b.Spin = k.spin; b.GlowColor = PlayerFish.GlowOf(hero.species, k); if (me) b.Fade = 1;
                if (!me) { var l = f.label = spareText.Count > 0 ? spareText.Pop() : new GameObject("Name").AddComponent<TextMeshPro>(); l.gameObject.SetActive(true); l.transform.SetParent(root); l.font = Ui.Cat.text; l.fontSharedMaterial = Ui.Cat.textShade; l.alignment = TextAlignmentOptions.Center; l.rectTransform.sizeDelta = new Vector2(12, 1); l.textWrappingMode = TextWrappingModes.NoWrap; l.Say(f.name, true); l.GetComponent<MeshRenderer>().sortingOrder = 18; ShowLevel(f); }
            }
            var body = f.body; if (!f.shown) { f.shown = true; body.gameObject.SetActive(true); body.Pos = f.pos; if (f.label) f.label.gameObject.SetActive(true); } body.Size = f.size / Mathf.Lerp(1, hero.species.bulk, .8f); body.GlowScale = Mathf.Lerp(.35f, 1.35f, f.light);
            if (leap != 0)
            {
                bool big = leap == 2; var c = big ? flip : roll; var fr = c.Sample(leapT); float y = Mathf.Lerp(f.pos.y, World.Line + Leap.Air(f.size, big), fr.height); var at = new Vector2(f.pos.x, y); body.Pose(at, dt > 0 ? (at - body.Pos) / dt : f.vel, f.vel.x >= 0, fr, dt); bool wet = y < World.Line; if (wet != f.wet) { f.wet = wet; Surface(at.x, f.size, wet, big, me); } f.leap = leap; return;
            }
            if (f.leap != 0) { f.leap = 0; body.Unwind(); body.Pos = f.pos; if (!f.wet) { f.wet = true; Surface(f.pos.x, f.size, true, false, me); } } body.Vel = f.vel; body.Pos = f.pos - f.vel * dt; body.Tick(dt); g.Fx.Trail(f.pos - body.Forward * f.size * .46f, f.vel.magnitude, f.size, Profile.TrailOf(me ? sentLevel : f.level), body.GlowColor, dt);
        }
        void Surface(float x, float size, bool landing, bool big, bool me)
        {
            if (me) { g.OnSurface(x, size, landing, big); return; } float k = (landing ? 1 : .7f) * (big ? 1.3f : 1) * Mathf.Lerp(.8f, 1.5f, size / 4), loud = Loud(new Vector2(x, World.Line)); if (loud <= 0) return; g.Fx.Splash(x, size, k * .8f); g.Sea.Ripple(x, k); AudioDirector.Play(landing ? "leap_in" : "leap_out", .5f * loud, Mathf.Lerp(1.12f, .85f, size / 5));
        }
        /// <summary>Red and teal edges as everywhere else in the game, and mouths that open for what fits in them.</summary>
        void Jaws()
        {
            float worst = 0; foreach (var f in All.Values)
            {
                if (!f.shown || !f.body) continue; float jaw = 0; if (f.leap == 0) foreach (var o in All.Values) { if (o == f || !o.shown || o.leap != 0 || !ArenaRules.CanEat(f.size, o.size) || !Fair(f, o)) continue; float r = f.size * 1.15f + o.size * .4f; var d = o.pos - f.body.Mouth; if (d.sqrMagnitude < r * r && Vector2.Dot(d, f.body.Forward) > -.1f) jaw = Mathf.Max(jaw, 1.15f - d.magnitude / r); } if (f == Me) jaw = Mathf.Max(jaw, bite); f.body.JawTarget = Mathf.Clamp01(jaw * 1.7f);
                bool safe = f.past.Count > 0 && (f.past[^1].flags & 8) != 0; float want = 0; if (f == Me) want = safe && Mathf.Sin(Time.time * 26) > 0 ? -.8f : 0; else if (Me != null) { if (ArenaRules.CanEat(Self.Size, f.size) && Fair(Me, f)) want = -.55f; else if (ArenaRules.CanEat(f.size, Self.Size) && Fair(f, Me)) { float near = Mathf.Clamp01(1.6f - (f.pos - Self.Pos).magnitude / (f.size * 2 + 5)); want = Mathf.Lerp(.34f, 1, near); worst = Mathf.Max(worst, near); } }
                f.body.Threat = f == Me ? want : Mathf.MoveTowards(f.body.Threat, want, Time.unscaledDeltaTime * 3);
            }
            danger = worst > .5f ? .55f : 0; if (worst > .6f && Time.unscaledTime > alertCool) { alertCool = Time.unscaledTime + 5; AudioDirector.Play("alert", .4f); }
        }
        /// <summary>The level of a real player beside their name; computer fish have none.</summary>
        void ShowLevel(Fish f)
        {
            if (!f.label) return; var t = f.label.transform; var b = f.badge = t.Find("Level"); /* by name: a label with two fonts has children of its own */ if (f.level == 0) { if (b) b.gameObject.SetActive(false); return; }
            if (!b)
            {
                b = f.badge = new GameObject("Level").transform; b.SetParent(t, false); void Disc(float size, Color c, int order) { var d = new GameObject("Disc").AddComponent<SpriteRenderer>(); d.sprite = Ui.Cat.disc; d.color = c; d.sortingOrder = order; d.transform.SetParent(b, false); d.transform.localScale = Vector3.one * (size / d.sprite.bounds.size.x); }
                Disc(1, Ui.Ember, 18); Disc(.84f, Ui.Abyss, 19); var n = new GameObject("Number").AddComponent<TextMeshPro>(); n.transform.SetParent(b, false); n.font = Ui.Cat.display; n.fontSize = 5; n.color = Ui.Glow; n.alignment = TextAlignmentOptions.Center; n.rectTransform.sizeDelta = new Vector2(2, 1); n.textWrappingMode = TextWrappingModes.NoWrap; n.GetComponent<MeshRenderer>().sortingOrder = 20;
            }
            b.gameObject.SetActive(true); b.GetComponentInChildren<TextMeshPro>(true).text = f.level.ToString(); f.half = f.label.GetPreferredValues().x / f.label.fontSize * .5f;
        }
        void Labels() { float d = -g.Cam.transform.position.z; foreach (var f in All.Values) if (f.label) { if (f.label.gameObject.activeSelf != f.shown) f.label.gameObject.SetActive(f.shown); if (!f.shown) continue; bool mate = Seen(f); f.label.transform.position = new Vector3(f.body.Pos.x, f.body.Pos.y + f.size * (f.id == King ? .56f : .42f) + d * .022f, -.6f); f.label.fontSize = d * (mate ? .30f : .25f); f.label.color = mate ? Ui.Lume : Foe(f) ? Ui.Threat : Ui.Foam.A(.92f); if (f.level > 0 && f.badge) { var b = f.badge; float h = f.label.fontSize * .125f; b.localScale = Vector3.one * h; b.localPosition = new Vector3(-f.half * f.label.fontSize - h * .72f, 0, 0); } } }

        float bite;
        /// <summary>The little fish: carried along between messages, drawn only near the camera, and eaten the moment our own mouth reaches them.</summary>
        void School(float dt)
        {
            float now = Time.unscaledTime, half = -g.Cam.transform.position.z * .384f * g.Cam.aspect + 2, cx = g.Cam.transform.position.x; bite = 0; gone.Clear(); Vector2 mouth = Self.Pos + Self.Face * Self.Size * .4f; bool can = Me != null && placed && Self.Leap == 0;
            foreach (var f in fry.Values)
            {
                float age = now - f.heard; if (age > 1) { gone.Add(f.id); continue; } if (f.gone > 0) { if (now < f.gone) continue; f.gone = 0; }
                var goal = f.last + f.vel * Mathf.Min(age, .35f); bool far = !f.body || (goal - f.pos).sqrMagnitude > 16; f.pos = far ? goal : Vector2.Lerp(f.pos, goal, 1 - Mathf.Exp(-dt * 12)); f.drift = far ? f.vel : Vector2.Lerp(f.drift, f.vel, 1 - Mathf.Exp(-dt * 8));
                if (Mathf.Abs(f.pos.x - cx) > half) { if (f.body) { f.body.gameObject.SetActive(false); spare.Push(f.body); f.body = null; } continue; }
                var kind = Ui.Cat.Species(ArenaRules.Fry[f.kind].id); if (!f.body) { f.body = spare.Count > 0 ? spare.Pop() : FishBody.Create(root); f.body.gameObject.SetActive(true); f.body.Free = true; f.body.Z = .08f + f.id % 5 * .03f; f.body.Setup(kind, f.size, f.pos, f.vel.x >= 0); f.body.Size = f.size / Mathf.Lerp(1, kind.bulk, .8f); }
                bool food = Me != null && ArenaRules.CanEat(Self.Size, f.size); f.body.Threat = Mathf.MoveTowards(f.body.Threat, food ? -.4f : 0, dt * 3); f.body.Vel = f.drift; f.body.Pos = f.pos - f.drift * dt; f.body.Tick(dt);
                if (!can || !food) continue; float d = (f.pos - mouth).magnitude, reach = Self.Size * .36f + f.size * .3f + .12f; if (d < reach + Self.Size * .7f) bite = Mathf.Max(bite, 1.1f - (d - reach) / Self.Size); if (d > reach) continue;
                f.gone = now + 1.2f; f.body.gameObject.SetActive(false); spare.Push(f.body); f.body = null; Gulp(f);
            }
            foreach (int id in gone) if (fry.TryGetValue(id, out var f)) Drop(f);
        }
        /// <summary>For the bot: where the nearest fish is that fits in our mouth.</summary>
        public Vector2 Nearest(Vector2 from) { float best = 1e9f; var at = from + new Vector2(from.x > 0 ? -5 : 5, 0); foreach (var f in fry.Values) { if (f.gone > 0 || !ArenaRules.CanEat(Self.Size, f.size)) continue; float d = (f.pos - from).sqrMagnitude; if (d < best) { best = d; at = f.pos; } } return at; }
        public int FryCount => fry.Count; public int FryDrawn { get { int n = 0; foreach (var f in fry.Values) if (f.body) n++; return n; } }
    }
}
