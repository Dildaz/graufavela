using System;
using UnityEngine;

namespace GrauGame
{
    /// <summary>
    /// App Store–compliant rating manager using Apple's native SKStoreReviewController
    /// (UnityEngine.iOS.Device.RequestStoreReview).
    ///
    /// Follows Apple App Store Review Guidelines:
    /// - Never uses custom pre-filtering ("Did you like it? Yes/No") or incentivized reviews.
    /// - Prompts only at natural positive gameplay milestones (e.g. completing a big Grau combo
    ///   after meaningful playtime), never on first launch or during active riding.
    /// - Respects Apple's frequency cap (max 3 prompts per 365 days, min 30 days between prompts).
    /// - Provides a direct user-initiated App Store write-review URL for manual rating buttons.
    /// </summary>
    public class AppRateManager : MonoBehaviour
    {
        public static AppRateManager Instance { get; private set; }

        public const string AppleAppId = "6853211223";

        [Header("Automatic Prompt Rules (App Store Policy Safe)")]
        public int minSessionsBeforePrompt = 2;
        public float minPlaySecondsInSession = 45f;
        public float minGrauComboScoreToTrigger = 400f;
        public int minDaysBetweenPrompts = 30;
        public int maxPromptsPerYear = 3;

        private const string KeySessionCount = "GrauRate_Sessions";
        private const string KeyLastPromptTicks = "GrauRate_LastPromptUtc";
        private const string KeyPromptCountYear = "GrauRate_CountYear";
        private const string KeyPromptYear = "GrauRate_Year";

        private bool _promptedThisSession;
        private float _sessionStartTime;
        private int _sessionCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _sessionStartTime = Time.realtimeSinceStartup;
            _sessionCount = PlayerPrefs.GetInt(KeySessionCount, 0) + 1;
            PlayerPrefs.SetInt(KeySessionCount, _sessionCount);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Call when the player finishes a rewarding Grau combo cleanly.
        /// Safely gates frequency to stay 100% compliant with Apple StoreKit policies.
        /// </summary>
        public void NotifyGrauComboCompleted(float comboScore)
        {
            if (_promptedThisSession) return;
            if (comboScore < minGrauComboScoreToTrigger) return;
            if (_sessionCount < minSessionsBeforePrompt) return;
            if (Time.realtimeSinceStartup - _sessionStartTime < minPlaySecondsInSession) return;

            TryRequestNativeStoreReview();
        }

        /// <summary>
        /// Triggers Apple's native SKStoreReviewController prompt if within policy limits.
        /// </summary>
        public bool TryRequestNativeStoreReview()
        {
            if (_promptedThisSession) return false;

            int currentYear = DateTime.UtcNow.Year;
            int savedYear = PlayerPrefs.GetInt(KeyPromptYear, currentYear);
            int countThisYear = savedYear == currentYear ? PlayerPrefs.GetInt(KeyPromptCountYear, 0) : 0;

            if (countThisYear >= maxPromptsPerYear)
                return false;

            string lastTicksStr = PlayerPrefs.GetString(KeyLastPromptTicks, "");
            if (long.TryParse(lastTicksStr, out long lastTicks))
            {
                var elapsed = DateTime.UtcNow - new DateTime(lastTicks, DateTimeKind.Utc);
                if (elapsed.TotalDays < minDaysBetweenPrompts)
                    return false;
            }

            _promptedThisSession = true;
            PlayerPrefs.SetInt(KeyPromptYear, currentYear);
            PlayerPrefs.SetInt(KeyPromptCountYear, countThisYear + 1);
            PlayerPrefs.SetString(KeyLastPromptTicks, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();

#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.RequestStoreReview();
            Debug.Log("[AppRateManager] Requested native iOS SKStoreReviewController prompt.");
#else
            Debug.Log($"[AppRateManager] Native iOS StoreReview would be requested here (App ID: {AppleAppId}).");
#endif
            return true;
        }

        /// <summary>
        /// Direct user-initiated "Rate App" action (e.g. from a button) — opens App Store write-review sheet.
        /// </summary>
        public void OpenAppStoreReviewPage()
        {
            string url = $"https://apps.apple.com/app/id{AppleAppId}?action=write-review";
            Application.OpenURL(url);
        }
    }
}
