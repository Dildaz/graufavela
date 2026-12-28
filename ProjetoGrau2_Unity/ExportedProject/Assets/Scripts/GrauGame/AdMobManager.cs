using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;

namespace GrauGame
{
    /// <summary>
    /// Handles Google UMP consent flow (GDPR/iOS ATT messaging) followed by Google Mobile Ads
    /// initialization, App Open ads, Interstitial ads, Rewarded ads, and optional Adaptive Banner.
    /// </summary>
    public class AdMobManager : MonoBehaviour
    {
        public static AdMobManager Instance { get; private set; }

        public AdMobConfig config;

        public bool IsInitialized { get; private set; }
        public bool IsRewardedReady => _rewardedAd != null && _rewardedAd.CanShowAd();
        public bool IsPrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        private AppOpenAd _appOpenAd;
        private DateTime _appOpenExpireTime;
        private float _lastAppOpenShownTime = -9999f;

        private InterstitialAd _interstitialAd;
        private float _lastInterstitialShownTime = -9999f;

        private RewardedAd _rewardedAd;
        private BannerView _bannerView;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (config == null)
                config = Resources.Load<AdMobConfig>("AdMobConfig");
            if (config == null)
                config = ScriptableObject.CreateInstance<AdMobConfig>();

            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            AppStateEventNotifier.AppStateChanged += OnAppStateChanged;
        }

        private void Start()
        {
            GatherConsentAndInitialize();
        }

        private void OnDestroy()
        {
            AppStateEventNotifier.AppStateChanged -= OnAppStateChanged;
            _appOpenAd?.Destroy();
            _interstitialAd?.Destroy();
            _rewardedAd?.Destroy();
            _bannerView?.Destroy();
        }

        /// <summary>
        /// Step 1: Run Google UMP consent update & form before initializing Google Mobile Ads.
        /// </summary>
        public void GatherConsentAndInitialize()
        {
            var requestParameters = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = config.tagForUnderAgeOfConsent
            };

            ConsentInformation.Update(requestParameters, updateError =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"[AdMobManager] UMP ConsentInformation.Update error: {updateError.Message}");
                    TryInitializeMobileAds();
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null)
                        Debug.LogWarning($"[AdMobManager] UMP ConsentForm error: {formError.Message}");

                    TryInitializeMobileAds();
                });
            });

            // If consent was already obtained in a previous session, we can start initializing immediately.
            if (ConsentInformation.CanRequestAds())
                TryInitializeMobileAds();
        }

        /// <summary>
        /// Call from a Settings "Privacy Options" button when IsPrivacyOptionsRequired is true.
        /// </summary>
        public void ShowPrivacyOptionsForm(Action<string> onComplete = null)
        {
            ConsentForm.ShowPrivacyOptionsForm(formError =>
            {
                if (formError != null)
                {
                    Debug.LogWarning($"[AdMobManager] Privacy options form error: {formError.Message}");
                    onComplete?.Invoke(formError.Message);
                }
                else
                {
                    onComplete?.Invoke(null);
                }
            });
        }

        private void TryInitializeMobileAds()
        {
            if (IsInitialized || !ConsentInformation.CanRequestAds())
                return;

            IsInitialized = true;
            Debug.Log("[AdMobManager] Consent ready. Initializing Google Mobile Ads...");

            MobileAds.Initialize(initStatus =>
            {
                Debug.Log("[AdMobManager] Google Mobile Ads initialized.");
                if (config.enableAppOpenAd) LoadAppOpenAd();
                LoadInterstitialAd();
                LoadRewardedAd();
                if (config.enableBanner) LoadBannerAd();
            });
        }

        // -------------------------
        // App Open Ad
        // -------------------------
        public void LoadAppOpenAd()
        {
            string unitId = config.GetAppOpenUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || unitId == "unused") return;

            _appOpenAd?.Destroy();
            _appOpenAd = null;

            AppOpenAd.Load(unitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdMobManager] AppOpen load failed: {error?.GetMessage()}");
                    return;
                }

                _appOpenAd = ad;
                _appOpenExpireTime = DateTime.Now + TimeSpan.FromHours(4);
                _appOpenAd.OnAdFullScreenContentClosed += LoadAppOpenAd;
                _appOpenAd.OnAdFullScreenContentFailed += _ => LoadAppOpenAd();
            });
        }

        public bool ShowAppOpenAdIfReady()
        {
            if (!config.enableAppOpenAd) return false;
            if (Time.realtimeSinceStartup - _lastAppOpenShownTime < config.appOpenCooldownSeconds) return false;
            if (_appOpenAd == null || !_appOpenAd.CanShowAd() || DateTime.Now >= _appOpenExpireTime) return false;

            _lastAppOpenShownTime = Time.realtimeSinceStartup;
            _appOpenAd.Show();
            return true;
        }

        private void OnAppStateChanged(AppState state)
        {
            if (state == AppState.Foreground && IsInitialized)
                ShowAppOpenAdIfReady();
        }

        // -------------------------
        // Interstitial Ad
        // -------------------------
        public void LoadInterstitialAd()
        {
            string unitId = config.GetInterstitialUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || unitId == "unused") return;

            _interstitialAd?.Destroy();
            _interstitialAd = null;

            InterstitialAd.Load(unitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdMobManager] Interstitial load failed: {error?.GetMessage()}");
                    return;
                }

                _interstitialAd = ad;
                _interstitialAd.OnAdFullScreenContentClosed += LoadInterstitialAd;
                _interstitialAd.OnAdFullScreenContentFailed += _ => LoadInterstitialAd();
            });
        }

        public bool ShowInterstitialIfReady()
        {
            if (Time.realtimeSinceStartup - _lastInterstitialShownTime < config.interstitialCooldownSeconds)
                return false;

            if (_interstitialAd != null && _interstitialAd.CanShowAd())
            {
                _lastInterstitialShownTime = Time.realtimeSinceStartup;
                _interstitialAd.Show();
                return true;
            }

            LoadInterstitialAd();
            return false;
        }

        // -------------------------
        // Rewarded Ad
        // -------------------------
        public void LoadRewardedAd()
        {
            string unitId = config.GetRewardedUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || unitId == "unused") return;

            _rewardedAd?.Destroy();
            _rewardedAd = null;

            RewardedAd.Load(unitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"[AdMobManager] Rewarded load failed: {error?.GetMessage()}");
                    return;
                }

                _rewardedAd = ad;
                _rewardedAd.OnAdFullScreenContentClosed += LoadRewardedAd;
                _rewardedAd.OnAdFullScreenContentFailed += _ => LoadRewardedAd();
            });
        }

        public bool ShowRewardedAd(Action<double, string> onRewardEarned, Action onUnavailable = null)
        {
            if (_rewardedAd != null && _rewardedAd.CanShowAd())
            {
                _rewardedAd.Show(reward =>
                {
                    Debug.Log($"[AdMobManager] Reward earned: {reward.Amount} {reward.Type}");
                    onRewardEarned?.Invoke(reward.Amount, reward.Type);
                });
                return true;
            }

            Debug.Log("[AdMobManager] Rewarded ad not ready; reloading.");
            LoadRewardedAd();
            onUnavailable?.Invoke();
            return false;
        }

        // -------------------------
        // Adaptive Banner Ad
        // -------------------------
        public void LoadBannerAd()
        {
            string unitId = config.GetBannerUnitId();
            if (string.IsNullOrWhiteSpace(unitId) || unitId == "unused") return;

            _bannerView?.Destroy();
            AdSize adaptiveSize = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
            _bannerView = new BannerView(unitId, adaptiveSize, AdPosition.Bottom);
            _bannerView.LoadAd(new AdRequest());
        }

        public void HideBanner() => _bannerView?.Hide();
        public void ShowBanner() => _bannerView?.Show();
    }
}
