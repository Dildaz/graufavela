using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GrauGame
{
    /// <summary>
    /// Self-building iOS-friendly responsive uGUI HUD with Safe Area support and multi-touch
    /// arcade controls (Left/Right steer, Gas, Brake, Grau/Wheelie, Corte, Moto swap, Cam, Reset).
    /// </summary>
    public class GrauMobileHUD : MonoBehaviour
    {
        private GrauVehicleSpawner _spawner;
        private GrauBikeController _bike;
        private GrauCameraRig _camRig;

        private Text _speedText;
        private Text _gearText;
        private Text _bikeNameText;
        private Text _grauBannerText;
        private Text _scoreText;
        private Text _boostStatusText;
        private Text _motoButtonText;
        private GameObject _privacyButtonGo;
        private Image _rpmFill;

        private bool _built;

        private void Awake()
        {
            if (AppRateManager.Instance == null)
                gameObject.AddComponent<AppRateManager>();
            BuildHudIfNeeded();
        }

        public void Bind(GrauVehicleSpawner spawner, GrauBikeController bike, GrauCameraRig camRig)
        {
            _spawner = spawner;
            _bike = bike;
            _camRig = camRig;
            BuildHudIfNeeded();

            if (_bikeNameText != null && _spawner != null)
                _bikeNameText.text = _spawner.ActiveVehicleName.ToUpperInvariant();
        }

        private void Update()
        {
            if (_bike == null) return;

            if (_speedText != null)
                _speedText.text = $"{Mathf.RoundToInt(_bike.SpeedKmh):000}";

            if (_gearText != null)
                _gearText.text = $"G{_bike.CurrentGear}";

            if (_rpmFill != null)
            {
                _rpmFill.fillAmount = _bike.NormalizedRpm;
                _rpmFill.color = _bike.IsCorteActive
                    ? new Color(1f, 0.2f, 0.15f, 1f)
                    : Color.Lerp(new Color(0.2f, 0.9f, 0.4f), new Color(1f, 0.3f, 0.1f), _bike.NormalizedRpm);
            }

            if (_grauBannerText != null)
            {
                if (_bike.IsDoingGrau)
                {
                    _grauBannerText.text = $"GRAU! {Mathf.RoundToInt(_bike.CurrentGrauAngle)}°  +{Mathf.RoundToInt(_bike.CurrentGrauScore)}";
                    _grauBannerText.color = new Color(1f, 0.85f, 0.1f, 1f);
                }
                else
                {
                    _grauBannerText.text = "";
                }
            }

            if (_scoreText != null)
                _scoreText.text = $"PTS {Mathf.RoundToInt(_bike.TotalScore):N0}";

            if (_boostStatusText != null)
            {
                _boostStatusText.text = _bike.IsDoubleGrauActive
                    ? $"2X GRAU ({Mathf.CeilToInt(_bike.DoubleGrauRemainingSeconds)}s)"
                    : "";
            }

            if (_motoButtonText != null && _spawner != null)
            {
                int req = Mathf.Max(1, _spawner.rewardedVideosRequiredToSwitchMoto);
                int prog = _spawner.MotoSwitchAdProgress;
                bool adReady = AdMobManager.Instance != null && AdMobManager.Instance.IsRewardedReady;
                _motoButtonText.text = (prog > 0 || adReady) ? $"MOTO {prog}/{req}" : "MOTO";
            }

            if (_privacyButtonGo != null)
            {
                bool showPrivacy = AdMobManager.Instance != null && AdMobManager.Instance.IsPrivacyOptionsRequired;
                if (_privacyButtonGo.activeSelf != showPrivacy)
                    _privacyButtonGo.SetActive(showPrivacy);
            }
        }

        private void BuildHudIfNeeded()
        {
            if (_built) return;
            _built = true;

            // Ensure EventSystem exists for iOS touch & mouse clicks
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("GrauMobileHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Safe area container for iOS notch / Dynamic Island / home indicator
            var safeGo = new GameObject("SafeArea");
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRect = safeGo.AddComponent<RectTransform>();
            ApplySafeArea(safeRect);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-Left: Bike Name + Score + 2X Boost Timer
            var topLeft = CreatePanel(safeRect, "TopLeftPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(380f, 138f), new Color(0f, 0f, 0f, 0.52f));
            _bikeNameText = CreateLabel(topLeft, "BikeName", "TITAN2025", font, 30, TextAnchor.UpperLeft, new Vector2(18f, -10f), new Vector2(340f, 40f), Color.white);
            _scoreText = CreateLabel(topLeft, "Score", "PTS 0", font, 24, TextAnchor.MiddleLeft, new Vector2(18f, -52f), new Vector2(340f, 36f), new Color(1f, 0.85f, 0.25f, 1f));
            _boostStatusText = CreateLabel(topLeft, "BoostStatus", "", font, 22, TextAnchor.LowerLeft, new Vector2(18f, -92f), new Vector2(340f, 32f), new Color(0.25f, 1f, 0.55f, 1f));

            // Top-Center: Grau Combo Banner
            _grauBannerText = CreateLabel(safeRect, "GrauBanner", "", font, 46, TextAnchor.MiddleCenter, new Vector2(0f, -65f), new Vector2(680f, 70f), new Color(1f, 0.85f, 0.1f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            // Top-Right: Quick Action Buttons (+2X AD, MOTO, CAM, RESET, and GDPR PRIVACY)
            // Right-anchored with pivot (1,1) so nothing clips off the right edge on iPhone/landscape
            CreateClickButton(safeRect, "BtnReset", "RESET", font, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(115f, 62f), new Color(0.75f, 0.2f, 0.2f, 0.88f), () => _spawner?.ResetCurrentVehicle());
            CreateClickButton(safeRect, "BtnCam", "CAM", font, new Vector2(1f, 1f), new Vector2(-150f, -24f), new Vector2(105f, 62f), new Color(0.25f, 0.25f, 0.3f, 0.88f), () => _camRig?.CycleMode());
            var motoBtnGo = CreateClickButton(safeRect, "BtnMoto", "MOTO", font, new Vector2(1f, 1f), new Vector2(-266f, -24f), new Vector2(130f, 62f), new Color(0.15f, 0.45f, 0.9f, 0.88f), () => _spawner?.RequestSwitchVehicleWithRewardedGate());
            _motoButtonText = motoBtnGo.GetComponentInChildren<Text>();
            CreateClickButton(safeRect, "BtnRewarded", "+2X AD", font, new Vector2(1f, 1f), new Vector2(-408f, -24f), new Vector2(138f, 62f), new Color(0.9f, 0.55f, 0.08f, 0.92f), OnRewardedButtonClicked);

            _privacyButtonGo = CreateClickButton(safeRect, "BtnPrivacy", "PRIVACY", font, new Vector2(1f, 1f), new Vector2(-24f, -96f), new Vector2(135f, 44f), new Color(0.18f, 0.18f, 0.22f, 0.85f), () => AdMobManager.Instance?.ShowPrivacyOptionsForm());
            _privacyButtonGo.SetActive(false);

            // Bottom-Center: Speedometer & RPM (raised above bottom Adaptive Banner)
            var speedPanel = CreatePanel(safeRect, "SpeedPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(280f, 125f), new Color(0f, 0f, 0f, 0.58f));
            speedPanel.pivot = new Vector2(0.5f, 0f);
            _speedText = CreateLabel(speedPanel, "Speed", "000", font, 58, TextAnchor.MiddleCenter, new Vector2(-22f, 14f), new Vector2(180f, 72f), Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            _gearText = CreateLabel(speedPanel, "Gear", "G1", font, 32, TextAnchor.MiddleCenter, new Vector2(88f, 18f), new Vector2(70f, 50f), new Color(0.3f, 0.9f, 1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            CreateLabel(speedPanel, "Unit", "KM/H", font, 18, TextAnchor.MiddleCenter, new Vector2(88f, -14f), new Vector2(70f, 26f), new Color(0.8f, 0.8f, 0.8f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            var rpmBg = CreatePanel(speedPanel, "RpmBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(240f, 14f), new Color(1f, 1f, 1f, 0.18f));
            rpmBg.pivot = new Vector2(0.5f, 0f);
            var rpmFillGo = new GameObject("RpmFill");
            rpmFillGo.transform.SetParent(rpmBg, false);
            var rpmFillRect = rpmFillGo.AddComponent<RectTransform>();
            rpmFillRect.anchorMin = Vector2.zero;
            rpmFillRect.anchorMax = Vector2.one;
            rpmFillRect.offsetMin = Vector2.zero;
            rpmFillRect.offsetMax = Vector2.zero;
            _rpmFill = rpmFillGo.AddComponent<Image>();
            _rpmFill.type = Image.Type.Filled;
            _rpmFill.fillMethod = Image.FillMethod.Horizontal;
            _rpmFill.color = new Color(0.2f, 0.9f, 0.4f, 1f);

            // Bottom-Left: Steering Touch Controls (pivot 0,0)
            CreateHoldButton(safeRect, "BtnLeft", "<", font, new Vector2(0f, 0f), new Vector2(36f, 115f), new Vector2(155f, 135f), new Color(0.1f, 0.1f, 0.12f, 0.72f),
                pressed => { if (_bike != null) _bike.TouchSteer = pressed ? -1f : 0f; });
            CreateHoldButton(safeRect, "BtnRight", ">", font, new Vector2(0f, 0f), new Vector2(210f, 115f), new Vector2(155f, 135f), new Color(0.1f, 0.1f, 0.12f, 0.72f),
                pressed => { if (_bike != null) _bike.TouchSteer = pressed ? 1f : 0f; });

            // Bottom-Right: Gas, Brake, Grau (Wheelie), Corte (pivot 1,0 so right edge never clips)
            CreateHoldButton(safeRect, "BtnGas", "GAS", font, new Vector2(1f, 0f), new Vector2(-36f, 115f), new Vector2(150f, 180f), new Color(0.15f, 0.72f, 0.25f, 0.88f),
                pressed => { if (_bike != null) _bike.TouchThrottle = pressed ? 1f : 0f; });
            CreateHoldButton(safeRect, "BtnBrake", "FREIO", font, new Vector2(1f, 0f), new Vector2(-204f, 115f), new Vector2(150f, 120f), new Color(0.8f, 0.18f, 0.18f, 0.88f),
                pressed => { if (_bike != null) _bike.TouchBrake = pressed ? 1f : 0f; });
            CreateHoldButton(safeRect, "BtnGrau", "GRAU", font, new Vector2(1f, 0f), new Vector2(-36f, 312f), new Vector2(150f, 115f), new Color(0.95f, 0.65f, 0.08f, 0.92f),
                pressed => { if (_bike != null) _bike.TouchGrau = pressed; });
            CreateHoldButton(safeRect, "BtnCorte", "CORTE", font, new Vector2(1f, 0f), new Vector2(-204f, 252f), new Vector2(150f, 100f), new Color(0.55f, 0.18f, 0.85f, 0.88f),
                pressed => { if (_bike != null) _bike.TouchCorte = pressed; });
        }

        private void OnRewardedButtonClicked()
        {
            if (AdMobManager.Instance == null) return;
            AdMobManager.Instance.ShowRewardedAd((amount, type) =>
            {
                if (_bike != null)
                {
                    _bike.AddBonusScore(1000f);
                    _bike.ActivateDoubleGrauBoost(60f);
                }
            });
        }

        private static void ApplySafeArea(RectTransform rect)
        {
            Rect sa = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                return;
            }
            rect.anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            rect.anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, anchorMax.y);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            return rect;
        }

        private static Text CreateLabel(Transform parent, string name, string text, Font font, int fontSize, TextAnchor align, Vector2 pos, Vector2 size, Color color, Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin ?? new Vector2(0f, 1f);
            rect.anchorMax = anchorMax ?? new Vector2(0f, 1f);
            rect.pivot = new Vector2(rect.anchorMin.x, rect.anchorMax.y);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            var lbl = go.AddComponent<Text>();
            lbl.font = font;
            lbl.text = text;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = align;
            lbl.color = color;
            return lbl;
        }

        private static GameObject CreateClickButton(Transform parent, string name, string label, Font font, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Action onClick)
        {
            var panel = CreatePanel(parent, name, anchor, anchor, pos, size, bgColor);
            panel.pivot = anchor;
            var btn = panel.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateStretchLabel(panel, "Label", label, font, 24, Color.white);
            return panel.gameObject;
        }

        private static void CreateHoldButton(Transform parent, string name, string label, Font font, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, Action<bool> onStateChanged)
        {
            var panel = CreatePanel(parent, name, anchor, anchor, pos, size, bgColor);
            panel.pivot = anchor;
            var hold = panel.gameObject.AddComponent<TouchHoldButton>();
            hold.OnStateChanged = onStateChanged;
            CreateStretchLabel(panel, "Label", label, font, 30, Color.white);
        }

        private static void CreateStretchLabel(Transform parent, string name, string text, Font font, int fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var lbl = go.AddComponent<Text>();
            lbl.font = font;
            lbl.text = text;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = color;
            lbl.raycastTarget = false;
        }

        private sealed class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public Action<bool> OnStateChanged;
            public void OnPointerDown(PointerEventData eventData) => OnStateChanged?.Invoke(true);
            public void OnPointerUp(PointerEventData eventData) => OnStateChanged?.Invoke(false);
            public void OnPointerExit(PointerEventData eventData) => OnStateChanged?.Invoke(false);
        }
    }
}
