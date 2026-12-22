using System;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Rewarded-ad seam. The game only ever offers ads where IsReady is true, so with no SDK installed the offers do not appear.</summary>
    public interface IRewardedAds { bool IsReady { get; } void Show(string placement, Action<bool> done); }
    public sealed class NoAds : IRewardedAds { public bool IsReady => false; public void Show(string p, Action<bool> done) => done(false); }
    /// <summary>Development stand-in: grants the reward at once and says so in the log.</summary>
    public sealed class SimulatedAds : IRewardedAds { public bool IsReady => true; public void Show(string p, Action<bool> done) { Debug.Log($"[Ads] simulated rewarded ad: {p}"); done(true); } }

    public static class Services
    {
        public static IRewardedAds Ads = Debug.isDebugBuild ? new SimulatedAds() : new NoAds();
    }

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
