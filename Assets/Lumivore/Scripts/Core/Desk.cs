#if UNITY_STANDALONE
using System.Collections;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Two windows on one computer, for playing against yourself: "-seat 0" takes the left half of the screen and the usual save, "-seat 1" the right half and a save of its own.</summary>
    public sealed class Desk : MonoBehaviour
    {
        /// <summary>Unity keeps this between runs by itself.</summary>
        public static bool Full
        {
            get => Screen.fullScreen;
            set { var d = Screen.mainWindowDisplayInfo; if (value) Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow); else { int w = Mathf.Min(1600, d.workArea.width * 4 / 5); Screen.SetResolution(w, w * 9 / 16, FullScreenMode.Windowed); } }
        }
        /// <summary>True when F11 was pressed.</summary>
        public static bool Switched() { var k = UnityEngine.InputSystem.Keyboard.current; if (k == null || !k.f11Key.wasPressedThisFrame) return false; Full = !Full; return true; }
        public static void Quit() { SaveService.Write(); Application.Quit(); }
        public static void Prepare()
        {
            Application.runInBackground = true; // the open sea does not wait for a window that lost focus
            if (!int.TryParse(PlaytestBot.Arg("seat"), out int seat)) return;
            if (seat > 0 && !PlaytestBot.Active) SaveService.Folder = "seat" + seat;
            var d = new GameObject("Desk").AddComponent<Desk>(); DontDestroyOnLoad(d.gameObject); d.StartCoroutine(d.Sit(seat));
        }
        IEnumerator Sit(int seat)
        {
            var at = Screen.mainWindowDisplayInfo; int w = at.workArea.width / 2, h = w * 9 / 16; Screen.SetResolution(w, h, FullScreenMode.Windowed); yield return null; yield return null; yield return null;
            yield return Screen.MoveMainWindowTo(at, new Vector2Int(at.workArea.x + (seat > 0 ? w : 0), at.workArea.y + Mathf.Max(32, (at.workArea.height - h) / 2)));
        }
        // Only the window in use is heard.
        void OnApplicationFocus(bool f) { if (!PlaytestBot.Active) AudioListener.volume = f ? 1 : 0; }
    }
}
#endif
