using System;
using UnityEngine;

namespace Lumivore
{
    public static class Haptics
    {
        static float last;
        public static void Tap(int ms = 14)
        {
            if (!SaveService.Data.haptics || Time.unscaledTime - last < .06f) return; last = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (ms < 0) Handheld.Vibrate(); // never runs; its presence makes Unity request the vibrate permission
            try { using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = up.GetStatic<AndroidJavaObject>("currentActivity"); using var v = act.Call<AndroidJavaObject>("getSystemService", "vibrator"); using var fx = new AndroidJavaClass("android.os.VibrationEffect"); using var e = fx.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, 90); v.Call("vibrate", e); } catch (Exception) { }
#elif UNITY_IOS && !UNITY_EDITOR
            if (ms > 40) Handheld.Vibrate();
#endif
        }
    }
}
