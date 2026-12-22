using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    /// <summary>English is the source text; Arabic is looked up from it. Widgets call Say, so a plain label needs nothing more than a line in the table.</summary>
    public static partial class Loc
    {
        public static bool Arabic { get; private set; }
        public static readonly HashSet<string> Missing = new();
        /// <summary>The saved choice, or the phone's own language on first run.</summary>
        public static void Apply(string saved) => Arabic = string.IsNullOrEmpty(saved) ? Application.systemLanguage == SystemLanguage.Arabic : saved == "ar";
        public static string T(string en) { if (!Arabic || string.IsNullOrEmpty(en)) return en; if (Table.TryGetValue(en, out var ar)) return ar; if (HasLatinWord(en)) Missing.Add(en); return en; }
        public static string F(string en, params object[] a) => string.Format(System.Globalization.CultureInfo.InvariantCulture, T(en), a);
        /// <summary>Arabic counts change the noun: one, two, a few (3-10), many.</summary>
        public static string Count(int n, string one, string two, string few, string many) => n == 1 ? one : n == 2 ? two : n % 100 is >= 3 and <= 10 ? $"{n:N0} {few}" : $"{n:N0} {many}";
        public static string Fish(int n) => Arabic ? Count(n, "سمكة", "سمكتين", "أسماك", "سمكة") : $"{n} fish";
        public static string Fish(int n, SpeciesDef s) => Arabic ? Count(n, "سمكة", "سمكتي", "أسماك", "سمكة") + " " + T(s.displayName) : n == 1 ? "1 " + s.displayName.ToLowerInvariant() : $"{n} {Many(s)}";
        /// <summary>All fish of one kind: "moonfins".</summary>
        public static string Many(SpeciesDef s) { if (Arabic) return "أسماك " + The(s); string n = s.displayName.ToLowerInvariant(); return n.EndsWith("fish") || n == "mackerel" ? n : n.EndsWith("y") ? n[..^1] + "ies" : n + "s"; }
        /// <summary>One known fish: "the grouper". A name that starts with "father of" takes no article.</summary>
        public static string The(SpeciesDef s) { if (!Arabic) return s.displayName.ToLowerInvariant().Replace("great ", ""); string n = T(s.displayName); return n.StartsWith("أبو") ? n : "ال" + n; }
        public static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
        public static string Seconds(int n) => Arabic ? Count(n, "ثانية واحدة", "ثانيتين", "ثوانٍ", "ثانية") : n == 1 ? "1 second" : $"{n} seconds";
        public static string Times(int n) => Arabic ? Count(n, "مرة واحدة", "مرتين", "مرات", "مرة") : n == 1 ? "once" : n == 2 ? "twice" : $"{n} times";
        public static string Points(int n) => Arabic ? Count(n, "نقطة", "نقطتين", "نقاط", "نقطة") : $"{n:N0} points";

        static bool HasLatinWord(string s) { int run = 0; foreach (char c in s) { run = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' ? run + 1 : 0; if (run > 1) return true; } return false; }
        public static bool IsArabic(string s) { if (s != null) foreach (char c in s) if (c is >= '\u0600' and <= '\u06FF') return true; return false; }

        /// <summary>Sets translated text. TextMesh Pro does not join Arabic letters, so they are shaped here first.</summary>
        public static void Say(this TMP_Text t, string s, bool raw = false)
        {
            if (!raw) s = T(s); bool ar = IsArabic(s); t.isRightToLeftText = ar; if (ar) t.characterSpacing = 0; t.text = ar ? Shape(s) : s;
        }

        // First presentation form of each letter, in the order isolated, final, initial, medial. True: joins the letter after it.
        static readonly Dictionary<char, (int form, bool joins)> Forms = new()
        {
            ['ء'] = (0xFE80, false), ['آ'] = (0xFE81, false), ['أ'] = (0xFE83, false), ['ؤ'] = (0xFE85, false), ['إ'] = (0xFE87, false), ['ئ'] = (0xFE89, true), ['ا'] = (0xFE8D, false), ['ب'] = (0xFE8F, true), ['ة'] = (0xFE93, false), ['ت'] = (0xFE95, true), ['ث'] = (0xFE99, true), ['ج'] = (0xFE9D, true), ['ح'] = (0xFEA1, true), ['خ'] = (0xFEA5, true), ['د'] = (0xFEA9, false), ['ذ'] = (0xFEAB, false), ['ر'] = (0xFEAD, false), ['ز'] = (0xFEAF, false), ['س'] = (0xFEB1, true), ['ش'] = (0xFEB5, true), ['ص'] = (0xFEB9, true), ['ض'] = (0xFEBD, true), ['ط'] = (0xFEC1, true), ['ظ'] = (0xFEC5, true), ['ع'] = (0xFEC9, true), ['غ'] = (0xFECD, true), ['ف'] = (0xFED1, true), ['ق'] = (0xFED5, true), ['ك'] = (0xFED9, true), ['ل'] = (0xFEDD, true), ['م'] = (0xFEE1, true), ['ن'] = (0xFEE5, true), ['ه'] = (0xFEE9, true), ['و'] = (0xFEED, false), ['ى'] = (0xFEEF, false), ['ي'] = (0xFEF1, true)
        };
        /// <summary>Joins letters and flips the runs of digits and Latin, which still read left to right inside a right-to-left line.</summary>
        public static string Shape(string s)
        {
            var b = new StringBuilder(s.Length); foreach (char c in s) if (c is < '\u064B' or > '\u0652') b.Append(c); s = b.ToString(); b.Clear();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; if (!Forms.TryGetValue(c, out var f)) { b.Append(c); continue; }
                bool before = c != 'ء' && i > 0 && Forms.TryGetValue(s[i - 1], out var p) && p.joins, lam = c == 'ل' && i + 1 < s.Length && s[i + 1] is 'ا' or 'أ' or 'إ' or 'آ';
                if (c == 'ل' && lam) { int l = s[i + 1] switch { 'آ' => 0xFEF5, 'أ' => 0xFEF7, 'إ' => 0xFEF9, _ => 0xFEFB }; b.Append((char)(l + (before ? 1 : 0))); i++; continue; }
                bool after = f.joins && i + 1 < s.Length && s[i + 1] != 'ء' && Forms.ContainsKey(s[i + 1]); b.Append((char)(f.form + (before ? after ? 3 : 1 : after ? 2 : 0)));
            }
            // Flip each left-to-right run in place.
            static bool Ltr(char c) => c is >= '0' and <= '9' or >= 'a' and <= 'z' or >= 'A' and <= 'Z' or '×' or '+' or '%';
            for (int i = 0; i < b.Length; i++)
            {
                if (!Ltr(b[i])) continue; int e = i; for (int j = i + 1; j < b.Length; j++) { if (Ltr(b[j])) e = j; else if (b[j] is not ('.' or ',' or ':' or '/' or ' ')) break; }
                for (int x = i, y = e; x < y; x++, y--) (b[x], b[y]) = (b[y], b[x]); i = e;
            }
            return b.ToString();
        }
    }
}
