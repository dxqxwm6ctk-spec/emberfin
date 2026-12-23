using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Photographs, kept as files beside the save. Nothing leaves the device and no permission is asked for.</summary>
    public static class DeepAlbum
    {
        public const int Most = 24; static readonly Dictionary<string, Texture2D> loaded = new();
        static string Folder => Path.Combine(Application.persistentDataPath, SaveService.Folder, "album"); static List<DeepShot> All => SaveService.Data.deepShots;
        public static bool Full => All.Count >= Most;
        static string Small(string file) => file.Replace(".jpg", "_s.jpg");
        static Texture2D Fit(Texture2D from, int most) { int w = Mathf.Min(most, from.width), h = Mathf.RoundToInt(from.height * (w / (float)from.width)); var rt = RenderTexture.GetTemporary(w, h, 0); from.filterMode = FilterMode.Bilinear; Graphics.Blit(from, rt); var was = RenderTexture.active; RenderTexture.active = rt; var to = new Texture2D(w, h, TextureFormat.RGB24, false); to.ReadPixels(new Rect(0, 0, w, h), 0, 0); to.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); return to; }
        /// <summary>Shrinks the frame to a sensible size, writes it with a thumbnail beside it, and lists it in the save. A full album takes nothing more: the player's pictures are never thrown away for them.</summary>
        public static DeepShot Keep(Texture2D shot, string id, int metres)
        {
            if (Full) return null; try
            {
                var s = new DeepShot { file = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}.jpg", id = id ?? "", metres = metres, day = DateTime.Now.ToString("yyyy-MM-dd") }; Directory.CreateDirectory(Folder); var big = Fit(shot, 1600); var mid = Fit(big, 800); var small = Fit(mid, 400); File.WriteAllBytes(Path.Combine(Folder, s.file), big.EncodeToJPG(90)); File.WriteAllBytes(Path.Combine(Folder, Small(s.file)), small.EncodeToJPG(85)); foreach (var t in new[] { big, mid, small }) UnityEngine.Object.Destroy(t); All.Add(s); SaveService.Write(); return s;
            }
            catch (Exception e) { Debug.LogWarning("Photo not kept: " + e.Message); return null; }
        }
        public static Texture2D Picture(DeepShot s, bool thumb)
        {
            string file = thumb ? Small(s.file) : s.file; if (loaded.TryGetValue(file, out var t) && t) return t; try { t = new Texture2D(2, 2, TextureFormat.RGB24, false); if (!t.LoadImage(File.ReadAllBytes(Path.Combine(Folder, file)), true)) return null; return loaded[file] = t; } catch (Exception) { return null; }
        }
        static void Drop(string file) { if (loaded.Remove(file, out var t) && t) UnityEngine.Object.Destroy(t); }
        public static void Close(DeepShot s) => Drop(s.file);
        public static void Remove(DeepShot s) { All.Remove(s); foreach (var f in new[] { s.file, Small(s.file) }) { Drop(f); try { File.Delete(Path.Combine(Folder, f)); } catch (Exception) { } } SaveService.Write(); }
        /// <summary>Pictures are large; they are only held while someone looks at them.</summary>
        public static void Forget() { foreach (var t in loaded.Values) if (t) UnityEngine.Object.Destroy(t); loaded.Clear(); }
    }
}
