using UnityEngine;

namespace Lumivore
{
    /// <summary>One swimmer in the open sea, as both ends see it.</summary>
    public sealed class Swimmer { public Vector2 Pos, Vel, Face = Vector2.right, Stick, DashDir; public float Size = .95f, Light = 1, DashT, LeapT, LeapRest; public int Leap; public bool WantDash; }

    /// <summary>Movement and numbers of the open sea. server/src/rules.js holds the same ones and has the last word: change both together and raise Proto.</summary>
    public static class ArenaRules
    {
        public const byte Proto = 2; public const float StartMass = 10, Edible = .9f, DashCost = .34f, DashTime = .26f, DashSpeed = 2.5f, LightRegen = .15f, Roll = 1.15f, Flip = 1.5f, LeapRest = 4;
        public static float SizeOf(float mass) => .95f * Mathf.Pow(mass / StartMass, .36f);
        public static int ScoreOf(float size) => Mathf.RoundToInt(StartMass * Mathf.Pow(size / .95f, 1 / .36f) * 10);
        public static float SpeedOf(float size) => 7.4f / (1 + size * .085f);
        /// <summary>The ordinary little fish, in the order of KINDS in server/src/fry.js.</summary>
        public static readonly (string id, float lo, float hi)[] Fry = { ("sprat", .52f, .68f), ("lumi", .68f, .8f), ("moonfin", .95f, 1.12f), ("mackerel", 1.5f, 1.72f) };
        public static float FrySize(int kind, int id) => Fry[kind].lo + id % 8 / 7f * (Fry[kind].hi - Fry[kind].lo);
        public static bool CanEat(float eater, float prey) => prey < eater * Edible;
        static float X(float x, float s) => Mathf.Clamp(x, -World.HalfWidth + s * .5f, World.HalfWidth - s * .5f);
        static float Y(float y, float s) => Mathf.Clamp(y, World.Bottom + s * .25f, World.Top - s * .25f);

        /// <summary>One step. Returns 1 when a dash starts, 2 when a leap does.</summary>
        public static int Move(Swimmer f, float dt)
        {
            float size = f.Size, speed = SpeedOf(size); int ev = 0; f.Light = Mathf.Min(1, f.Light + LightRegen * dt); f.LeapRest -= dt; var d = Vector2.ClampMagnitude(f.Stick, 1); float l = f.Stick.magnitude;
            if (f.Leap != 0)
            {
                f.Vel.x += d.x * dt * 5; f.Pos.x = X(f.Pos.x + f.Vel.x * dt, size); f.LeapT += dt / (f.Leap == 2 ? Flip : Roll); f.WantDash = false;
                if (f.LeapT >= 1) { f.Leap = 0; f.LeapT = 0; f.LeapRest = LeapRest; f.Vel.y = -speed * .9f; } return 0;
            }
            if (f.WantDash) { f.WantDash = false; if (f.DashT <= 0 && f.Light >= DashCost) { f.Light -= DashCost; f.DashT = DashTime; f.DashDir = (l > .2f ? d : f.Face).normalized; ev = 1; } }
            bool dashing = f.DashT > 0; var push = dashing ? f.DashDir : d;
            if (push.y > .5f && f.LeapRest <= 0 && f.Pos.y > World.Top - size * .25f - .2f)
            {
                f.Leap = dashing ? 2 : 1; f.LeapT = 0; f.DashT = 0; bool right = Mathf.Abs(push.x) > .1f ? push.x > 0 : f.Face.x >= 0; f.Vel = new Vector2(Mathf.Max(Mathf.Abs(push.x) * speed * .8f, 2.2f) * (right ? 1 : -1), 0); return 2;
            }
            if (dashing) { f.DashT -= dt; f.Vel = f.DashDir * speed * DashSpeed; } else f.Vel = Vector2.MoveTowards(f.Vel, d * speed, (l > .1f ? 26 : 11) * Mathf.Max(1, size * .6f) * dt);
            f.Pos = new Vector2(X(f.Pos.x + f.Vel.x * dt, size), Y(f.Pos.y + f.Vel.y * dt, size)); if (f.Vel.sqrMagnitude > .16f) f.Face = f.Vel.normalized; return ev;
        }
    }

    /// <summary>Names are picked from two lists, never typed: nothing rude to filter, and both languages read them.</summary>
    public static class ArenaNames
    {
        static readonly string[] A = { "Swift", "Quiet", "Golden", "Brave", "Lucky", "Silver", "Sleepy", "Clever", "Little", "Wild", "Bright", "Royal", "Happy", "Salty", "Hidden", "Fierce" }, Aa = { "السريع", "الهادئ", "الذهبي", "الشجاع", "المحظوظ", "الفضي", "النعسان", "الذكي", "الصغير", "البري", "المضيء", "الملكي", "السعيد", "المالح", "الخفي", "الشرس" };
        static readonly string[] B = { "Captain", "Pirate", "Diver", "Sailor", "Dolphin", "Comet", "Star", "Moon", "Reef", "Storm", "Current", "Pearl", "Crab", "Shark", "Whale", "Hunter" }, Ba = { "القبطان", "القرصان", "الغواص", "البحار", "الدلفين", "الشهاب", "النجم", "القمر", "المرجان", "الإعصار", "التيار", "اللؤلؤ", "السلطعون", "القرش", "الحوت", "الصياد" };
        public static string Of(int a, int b, int n) => Loc.Arabic ? $"{Ba[b & 15]} {Aa[a & 15]} {n}" : $"{A[a & 15]} {B[b & 15]} {n}";
        public static string Mine { get { var s = SaveService.Data; if (!string.IsNullOrEmpty(s.arenaName)) return s.arenaName; if (s.arenaA < 0) Roll(); return Of(s.arenaA, s.arenaB, s.arenaNum); } }
        public static void Roll() { var s = SaveService.Data; s.arenaA = Random.Range(0, 16); s.arenaB = Random.Range(0, 16); s.arenaNum = Random.Range(1, 100); s.arenaName = ""; SaveService.Write(); }
        public const int Max = 14;
        /// <summary>The letters the game can draw, as clean() on the server keeps them. The server also turns away rude names.</summary>
        public static string Clean(string s, bool typing = false)
        {
            var b = new System.Text.StringBuilder(); int solid = 0; foreach (char raw in s ?? "") { char c = raw; if (c is >= '\u00C0' and <= '\u024F') c = c.ToString().Normalize(System.Text.NormalizationForm.FormD)[0]; if (c is >= '٠' and <= '٩') c = (char)(c - '٠' + '0'); bool letter = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or >= '\u0621' and <= '\u063A' or >= '\u0641' and <= '\u064A'; if (!letter && c is not (' ' or '.' or '_' or '-') || c == ' ' && (b.Length == 0 || b[^1] == ' ') || b.Length == Max) continue; b.Append(c); if (letter) solid++; }
            string r = b.ToString(); return typing ? r : solid < 2 ? "" : r.TrimEnd();
        }
        public static void Type(string s) { s = Clean(s); if (s == "") return; SaveService.Data.arenaName = s; SaveService.Write(); }
    }
}
