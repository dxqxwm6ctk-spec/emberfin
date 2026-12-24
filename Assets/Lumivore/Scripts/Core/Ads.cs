using System;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

namespace Lumivore
{
    public enum AdState { Off, Loading, Ready, None, Showing }

    /// <summary>One kind of ad only: a video the player asks for, paid in pearls. Nothing is loaded until the shop is opened.</summary>
    public static class Ads
    {
        /// <summary>Google's own always-test units. They earn nothing; the real ones go in once the AdMob account is approved.</summary>
        const string TestAndroid = "ca-app-pub-3940256099942544/5224354917", TestApple = "ca-app-pub-3940256099942544/1712485313";
        const float RetryAfter = 30;

        public static AdState State { get; private set; } static float failedAt;
        static int Today => (DateTime.Now.Date - new DateTime(2025, 1, 1)).Days;
        public static int Left => Rules.AdsLeft(Today, SaveService.Data.adDay, SaveService.Data.adsSeen);
        /// <summary>Phones only; a computer has no such ads, so it never sees the button.</summary>
        public static bool Offered =>
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            true;
#else
            PlaytestBot.Active && PlaytestBot.Arg("ad") != null;
#endif

        static void Pay()
        {
            var d = SaveService.Data; if (Left <= 0) return; if (d.adDay != Today) { d.adDay = Today; d.adsSeen = 0; }
            d.adsSeen++; d.pearls += Rules.AdPearls; SaveService.Write(); AudioDirector.Play("evolve", .7f);
        }
        static void Failed(string why) { Debug.Log($"[Ads] {why}"); State = AdState.None; failedAt = Time.realtimeSinceStartup; }

        /// <summary>Called while the shop is open; keeps one ad ready.</summary>
        public static void Prepare()
        {
            if (!Offered || Left <= 0 || State is AdState.Loading or AdState.Ready or AdState.Showing) return;
            if (State == AdState.None && Time.realtimeSinceStartup - failedAt < RetryAfter) return;
            State = AdState.Loading; Load();
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        static RewardedAd ad; static bool started, asked;
        // Google answers on its own threads; everything below comes back to Unity's first
        static void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);

        static void Load()
        {
            if (started) { Fetch(); return; }
            MobileAdsEventExecutor.Initialize(); if (asked) { Begin(); return; }
            // In Europe the law wants the player asked first; elsewhere this passes without showing anything
            ConsentInformation.Update(new ConsentRequestParameters(), e => Main(() =>
            {
                if (e != null) { Debug.Log($"[Ads] consent: {e.Message}"); Begin(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(f => Main(() => { asked = f == null; if (f != null) Debug.Log($"[Ads] consent form: {f.Message}"); Begin(); }));
            }));
        }
        static void Begin()
        {
            if (!ConsentInformation.CanRequestAds()) { Failed("no consent"); return; }
            MobileAds.SetiOSAppPauseOnBackground(true); MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
            MobileAds.Initialize(s => Main(() => { if (s == null) { Failed("did not start"); return; } started = true; Debug.Log("[Ads] started"); Fetch(); }));
        }
        static void Fetch() => RewardedAd.Load(Application.platform == RuntimePlatform.IPhonePlayer ? TestApple : TestAndroid, new AdRequest(), (a, e) => Main(() =>
        {
            if (e != null || a == null) { Failed($"none: {e?.GetMessage()}"); return; }
            ad = a; State = AdState.Ready; Debug.Log("[Ads] ready");
            a.OnAdFullScreenContentClosed += () => Main(() => { Debug.Log("[Ads] closed"); Drop(); });
            a.OnAdFullScreenContentFailed += x => Main(() => { Drop(); Failed($"would not open: {x.GetMessage()}"); });
        }));
        static void Drop() { ad?.Destroy(); ad = null; State = AdState.Off; }
        public static void Watch()
        {
            if (State != AdState.Ready || Left <= 0) return; if (ad == null || !ad.CanShowAd()) { Drop(); return; } // an ad goes stale after an hour
            State = AdState.Showing; ad.Show(_ => Main(() => { Debug.Log("[Ads] earned"); Pay(); }));
        }
#else
        // Playtests on a computer: "-ad ok" always has one, "-ad none" never does
        static void Load() { if (PlaytestBot.Arg("ad") == "none") Failed("none"); else State = AdState.Ready; }
        public static void Watch() { if (State != AdState.Ready || Left <= 0) return; Pay(); State = AdState.Off; }
#endif
    }
}
