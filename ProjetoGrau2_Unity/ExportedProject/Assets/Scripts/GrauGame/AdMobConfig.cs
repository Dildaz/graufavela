using UnityEngine;

namespace GrauGame
{
    /// <summary>
    /// Centralized AdMob App IDs, Ad Unit IDs, and UMP consent settings.
    /// Configured with production iOS AdMob IDs for Projeto Grau 2 - Favela.
    /// </summary>
    [CreateAssetMenu(fileName = "AdMobConfig", menuName = "GrauGame/AdMob Config")]
    public class AdMobConfig : ScriptableObject
    {
        [Header("AdMob App IDs (Written to Info.plist / AndroidManifest)")]
        public string iosAppId = "ca-app-pub-6687779687898901~4614195981";
        public string androidAppId = "ca-app-pub-3940256099942544~3347511713";

        [Header("iOS Ad Unit IDs (Production)")]
        public string iosAppOpenId = "ca-app-pub-6687779687898901/4286892928";
        public string iosInterstitialId = "ca-app-pub-6687779687898901/5626848579";
        public string iosNativeAdvancedId = "ca-app-pub-6687779687898901/1687603569";
        public string iosRewardedId = "ca-app-pub-6687779687898901/4516470558";
        public string iosBannerId = "";

        [Header("Android Ad Unit IDs")]
        public string androidAppOpenId = "ca-app-pub-3940256099942544/9257395921";
        public string androidInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public string androidNativeAdvancedId = "";
        public string androidRewardedId = "ca-app-pub-3940256099942544/5224354917";
        public string androidBannerId = "";

        [Header("Behavior & UMP Consent")]
        public bool enableBanner = false;
        public bool enableAppOpenAd = true;
        public float interstitialCooldownSeconds = 60f;
        public float appOpenCooldownSeconds = 180f;
        public bool tagForUnderAgeOfConsent = false;

        [Header("iOS ATT Prompt")]
        public string iosTrackingUsageDescription = "This identifier will be used to deliver personalized ads to you.";

        public string GetAppOpenUnitId()
        {
#if UNITY_IOS
            return iosAppOpenId;
#elif UNITY_ANDROID
            return androidAppOpenId;
#else
            return "unused";
#endif
        }

        public string GetInterstitialUnitId()
        {
#if UNITY_IOS
            return iosInterstitialId;
#elif UNITY_ANDROID
            return androidInterstitialId;
#else
            return "unused";
#endif
        }

        public string GetNativeAdvancedUnitId()
        {
#if UNITY_IOS
            return iosNativeAdvancedId;
#elif UNITY_ANDROID
            return androidNativeAdvancedId;
#else
            return "unused";
#endif
        }

        public string GetRewardedUnitId()
        {
#if UNITY_IOS
            return iosRewardedId;
#elif UNITY_ANDROID
            return androidRewardedId;
#else
            return "unused";
#endif
        }

        public string GetBannerUnitId()
        {
#if UNITY_IOS
            return iosBannerId;
#elif UNITY_ANDROID
            return androidBannerId;
#else
            return "unused";
#endif
        }
    }
}
