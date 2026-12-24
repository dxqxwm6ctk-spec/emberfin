using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Lumivore
{
    /// <summary>One photograph in the Book of the Deep: a file beside the save, and what was in it.</summary>
    [Serializable] public sealed class DeepShot { public string file, id, day; public int metres; }

    [Serializable] public sealed class SaveData
    {
        public int version = 1, xp, levelPaid, pearls, hero, skin, bestEndless, streak, missionSeed, adDay, adsSeen;
        public string lastDaily = "", lang = "";
        public int[] stars = Array.Empty<int>();
        public List<int> heroes = new() { 0 }, skins = new() { 0 };
        public int[] upgrades = new int[4];
        public List<string> statKeys = new(); public List<int> statValues = new();
        public List<string> claimed = new(), seenHints = new();
        public List<string> missions = new(); public List<int> missionBase = new();
        public float music = .8f, sfx = 1; public bool haptics = true, reducedMotion, ranked;
        public List<string> deepFound = new(); public int deepBest; public float deepGrown; public bool deepGarden;
        public int arenaA = -1, arenaB, arenaNum, arenaBest, arenaCrowns; public List<string> hiddenNames = new(); public string arenaName = ""; /* typed; empty means the rolled one */
        public int[] deepUp = new int[4]; public int deepPages, deepDay; public bool deepDayDone, deepBell; public List<string> deepMoments = new(); public List<DeepShot> deepShots = new();

        public int Stat(string k) { int i = statKeys.IndexOf(k); return i < 0 ? 0 : statValues[i]; }
        public void AddStat(string k, int n = 1) { int i = statKeys.IndexOf(k); if (i < 0) { statKeys.Add(k); statValues.Add(n); } else statValues[i] += n; }
        public void MaxStat(string k, int n) { int d = n - Stat(k); if (d > 0) AddStat(k, d); }
        public int StarsAt(int level) => level < stars.Length ? stars[level] : 0;
        public void SetStars(int level, int n) { if (level < 0) return; if (level >= stars.Length) Array.Resize(ref stars, level + 1); stars[level] = Math.Max(stars[level], n); }
        public int TotalStars { get { int t = 0; foreach (int s in stars) t += s; return t; } }
    }

    /// <summary>Local save: written to a temp file, then swapped, keeping the previous copy as a fallback.</summary>
    public static class SaveService
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, Folder, "emberfin.json");
        /// <summary>Playtests set this so they never touch a real save.</summary>
        public static string Folder = "";
        static SaveData data;
        public static SaveData Data => data ??= Load();

        static SaveData Load()
        {
            foreach (var p in new[] { FilePath, FilePath + ".bak" })
                try { if (File.Exists(p)) { var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p)); if (d != null) return d; } }
                catch (Exception e) { Debug.LogWarning($"Save unreadable at {p}: {e.Message}"); }
            return new SaveData();
        }
        public static void Write()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)); string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(Data));
                if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true);
                File.Copy(tmp, FilePath, true); File.Delete(tmp);
            }
            catch (Exception e) { Debug.LogError($"Save failed: {e.Message}"); }
        }
        public static void Reset() { data = new SaveData(); }
    }
}
