using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Lumivore
{
    public enum Hands { Touch, Keys, Pad }

    /// <summary>Everything that is not a finger: keyboard and gamepad, read once a frame as one set of buttons. Also knows which of them the player used last, so hints name the right thing.</summary>
    public static class Controls
    {
        const int Left = 1, Right = 2, Up = 4, Down = 8, DashKey = 16, AcceptKey = 32, BackKey = 64, PauseKey = 128, CloseKey = 256;
        static int held, before, frame = -1; static float repeatAt; static int repeatDir; static Vector2 stick, step;

        /// <summary>The iPad app on a Mac, or the Android app in Google Play Games on Windows: clicks arrive as touches there, so a touch means "swim to here".</summary>
        public static bool Computer { get; private set; } public static Hands Last { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin() { frame = -1; held = before = 0; Computer = OnMac() || HasFeature("com.google.android.play.feature.HPE_EXPERIENCE"); Last = Computer || !Application.isMobilePlatform || HasFeature("org.chromium.arc") ? Hands.Keys : Hands.Touch; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int EmberKeys();
        static int Native() => EmberKeys(); static bool OnMac() => UnityEngine.iOS.Device.iosAppOnMac;
#else
        static int Native() => 0; static bool OnMac() => false;
#endif
        static bool HasFeature(string name)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = player.GetStatic<AndroidJavaObject>("currentActivity"); using var pm = act.Call<AndroidJavaObject>("getPackageManager"); return pm.Call<bool>("hasSystemFeature", name); } catch (System.Exception) { return false; }
#else
            return false;
#endif
        }

        /// <summary>For the playtest only: behave as on a Mac.</summary>
        public static void Pretend() => Computer = true;
        public static void Touched() { if (!Computer) Last = Hands.Touch; }
        /// <summary>Held direction, for swimming.</summary>
        public static Vector2 Swim { get { Read(); return stick; } }
        /// <summary>One menu step per press, repeating while held.</summary>
        public static Vector2 Step { get { Read(); return step; } }
        public static bool Dash => Pressed(DashKey); public static bool Accept => Pressed(AcceptKey | DashKey); public static bool Back => Pressed(BackKey | PauseKey); /* leaves a menu; mid-dive it would pause by accident */ public static bool Close => Pressed(CloseKey);
        /// <summary>Spends this frame's presses, so choosing in a menu never also dashes.</summary>
        public static void Use() { Read(); before = held; }
        /// <summary>Someone is typing a name: letters are letters, not moves.</summary>
        public static bool Typing;
        static bool Pressed(int b) { Read(); return !Typing && (held & ~before & b) != 0; }

        static void Read()
        {
            if (frame == Time.frameCount) return; frame = Time.frameCount; before = held; int keys = Native(), pad = 0; var k = Keyboard.current; var g = Gamepad.current; stick = Vector2.zero;
            if (k != null)
            {
                if (k.leftArrowKey.isPressed || k.aKey.isPressed) keys |= Left; if (k.rightArrowKey.isPressed || k.dKey.isPressed) keys |= Right; if (k.upArrowKey.isPressed || k.wKey.isPressed) keys |= Up; if (k.downArrowKey.isPressed || k.sKey.isPressed) keys |= Down;
                if (k.spaceKey.isPressed || k.leftShiftKey.isPressed) keys |= DashKey; if (k.enterKey.isPressed || k.numpadEnterKey.isPressed) keys |= AcceptKey; if (k.escapeKey.isPressed) keys |= BackKey;
            }
            if (g != null)
            {
                var v = g.leftStick.ReadValue(); if (v.magnitude < .2f) v = Vector2.zero; var d = g.dpad.ReadValue(); if (d != Vector2.zero) v = d.normalized; stick = Vector2.ClampMagnitude(v, 1);
                if (v.x < -.5f) pad |= Left; if (v.x > .5f) pad |= Right; if (v.y > .5f) pad |= Up; if (v.y < -.5f) pad |= Down; if (g.buttonSouth.isPressed || g.rightTrigger.isPressed) pad |= DashKey; if (g.buttonEast.isPressed) pad |= CloseKey; if (g.startButton.isPressed) pad |= PauseKey;
            }
            held = keys | pad; if (keys != 0) Last = Hands.Keys; else if (pad != 0 || stick != Vector2.zero) Last = Hands.Pad;
            var way = Direction(keys); if (way != Vector2.zero) stick = way.normalized;
            if (Typing) { stick = step = Vector2.zero; repeatDir = 0; return; }
            int dir = held & (Left | Right | Up | Down); step = Vector2.zero; if (dir == 0) repeatDir = 0; else if (dir != repeatDir) { repeatDir = dir; repeatAt = Time.unscaledTime + .4f; step = Direction(dir); } else if (Time.unscaledTime > repeatAt) { repeatAt = Time.unscaledTime + .13f; step = Direction(dir); }
        }
        static Vector2 Direction(int m) => new((m & Right) != 0 ? (m & Left) != 0 ? 0 : 1 : (m & Left) != 0 ? -1 : 0, (m & Up) != 0 ? (m & Down) != 0 ? 0 : 1 : (m & Down) != 0 ? -1 : 0);
    }
}
