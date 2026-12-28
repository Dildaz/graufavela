using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GrauGame
{
    /// <summary>
    /// Spawns and swaps between all extracted 3D motorcycle/vehicle prefabs from
    /// Assets/Resources/veiculos/ at runtime, normalizing colliders and attaching GrauBikeController.
    /// </summary>
    public class GrauVehicleSpawner : MonoBehaviour
    {
        public static readonly string[] DefaultVehicles =
        {
            "Titan2025",
            "Titan",
            "XRE",
            "XT66",
            "MT07",
            "R1250",
            "AfricaTwin",
            "Tiger",
            "s1000rr",
            "T800",
            "TR250",
            "PP110",
            "ZJ6",
            "IBEX450",
            "MSV4",
            "SA300",
            "monsterb",
            "sabre",
            "stretch",
            "SW4PG"
        };

        public Transform spawnPoint;
        public GrauCameraRig cameraRig;
        public GrauMobileHUD hud;

        public GrauBikeController ActiveBike { get; private set; }
        public string ActiveVehicleName { get; private set; } = "None";

        [Header("Ad Triggers")]
        public int rewardedVideosRequiredToSwitchMoto = 3;
        public int resetsPerInterstitial = 3;

        public int MotoSwitchAdProgress { get; private set; }

        private int _currentIndex;
        private int _resetCounter;
        private readonly List<string> _availableVehicles = new List<string>();

        private void Start()
        {
            if (cameraRig == null)
                cameraRig = FindFirstObjectByType<GrauCameraRig>();
            if (hud == null)
                hud = FindFirstObjectByType<GrauMobileHUD>();

            foreach (string v in DefaultVehicles)
            {
                if (Resources.Load<GameObject>("veiculos/" + v) != null)
                    _availableVehicles.Add(v);
            }

            if (_availableVehicles.Count > 0)
            {
                SpawnVehicleAtIndex(0);
            }
            else
            {
                SpawnFallbackBike();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.bKey.wasPressedThisFrame)
                RequestSwitchVehicleWithRewardedGate();
            if (kb.fKey.wasPressedThisFrame)
                ResetCurrentVehicle();
        }

        public void ResetCurrentVehicle()
        {
            if (ActiveBike == null) return;
            ActiveBike.ResetBikeUpright();
            _resetCounter++;
            if (resetsPerInterstitial > 0 && _resetCounter % resetsPerInterstitial == 0)
                AdMobManager.Instance?.ShowInterstitialIfReady();
        }

        /// <summary>
        /// Requires watching 3 rewarded videos to switch motorcycles when rewarded ads are available.
        /// App Reviewer / No-Fill safe: if no rewarded ad is ready, reloads in background and
        /// immediately switches the motorcycle so the button always works.
        /// </summary>
        public void RequestSwitchVehicleWithRewardedGate()
        {
            if (_availableVehicles.Count == 0) return;

            int required = Mathf.Max(1, rewardedVideosRequiredToSwitchMoto);
            var adMob = AdMobManager.Instance;

            // If rewarded ad is not ready (e.g. App Store reviewer, offline, or no-fill),
            // never block the button — trigger a background reload and switch bike immediately.
            if (adMob == null || !adMob.IsRewardedReady)
            {
                Debug.Log("[GrauVehicleSpawner] Rewarded ad not ready — allowing immediate bike switch (App Reviewer safe fallback).");
                adMob?.LoadRewardedAd();
                MotoSwitchAdProgress = 0;
                SpawnNextVehicle();
                return;
            }

            adMob.ShowRewardedAd(
                onRewardEarned: (amount, type) =>
                {
                    MotoSwitchAdProgress++;
                    Debug.Log($"[GrauVehicleSpawner] Moto switch rewarded video {MotoSwitchAdProgress}/{required} completed.");
                    if (MotoSwitchAdProgress >= required)
                    {
                        MotoSwitchAdProgress = 0;
                        SpawnNextVehicle();
                    }
                },
                onUnavailable: () =>
                {
                    MotoSwitchAdProgress = 0;
                    SpawnNextVehicle();
                });
        }

        public void SpawnNextVehicle()
        {
            if (_availableVehicles.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _availableVehicles.Count;
            SpawnVehicleAtIndex(_currentIndex);
        }

        public void SpawnVehicleAtIndex(int index)
        {
            if (index < 0 || index >= _availableVehicles.Count) return;

            Vector3 pos = spawnPoint != null ? spawnPoint.position : new Vector3(0f, 1.0f, 0f);
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

            if (ActiveBike != null)
            {
                pos = ActiveBike.transform.position + Vector3.up * 0.5f;
                rot = Quaternion.Euler(0f, ActiveBike.transform.eulerAngles.y, 0f);
                Destroy(ActiveBike.gameObject);
            }

            string vehicleName = _availableVehicles[index];
            var prefab = Resources.Load<GameObject>("veiculos/" + vehicleName);
            if (prefab == null)
            {
                SpawnFallbackBike();
                return;
            }

            var root = new GameObject("PlayerBike_" + vehicleName);
            root.transform.SetPositionAndRotation(pos, rot);

            var visualHolder = new GameObject("VisualRig");
            visualHolder.transform.SetParent(root.transform, false);

            var modelInstance = Instantiate(prefab, visualHolder.transform);
            modelInstance.name = vehicleName + "_Model";
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;

            // Remove old Rigidbody / WheelCollider / AudioListener components from extracted prefab so our clean arcade physics owns it
            foreach (var rb in modelInstance.GetComponentsInChildren<Rigidbody>(true))
                Destroy(rb);
            foreach (var wc in modelInstance.GetComponentsInChildren<WheelCollider>(true))
                Destroy(wc);
            foreach (var al in modelInstance.GetComponentsInChildren<AudioListener>(true))
                Destroy(al);
            foreach (var cam in modelInstance.GetComponentsInChildren<Camera>(true))
                cam.gameObject.SetActive(false);

            // Disable complex mesh colliders on extracted model and add one clean BoxCollider on root
            foreach (var col in modelInstance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            // Compute visual bounds and align bottom of bike to y = 0
            Bounds bounds = CalculateRenderBounds(modelInstance);
            if (bounds.size.sqrMagnitude > 0.01f)
            {
                float bottomOffset = bounds.min.y - root.transform.position.y;
                modelInstance.transform.localPosition -= new Vector3(0f, bottomOffset, 0f);
            }

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.75f, 0f);
            box.size = new Vector3(0.75f, 1.35f, 2.05f);

            // Upgrade any missing/error shaders at runtime just in case
            FixPinkMaterials(modelInstance);

            var controller = root.AddComponent<GrauBikeController>();
            controller.visualRoot = visualHolder.transform;

            // Mount an extracted 3D rider (MotocaLoko / Mandraka / Drake) onto the motorcycle seat
            AttachRiderToBike(visualHolder.transform, modelInstance, controller);

            ActiveBike = controller;
            ActiveVehicleName = vehicleName;

            if (cameraRig != null)
                cameraRig.SetTarget(ActiveBike);
            if (hud != null)
                hud.Bind(this, ActiveBike, cameraRig);
        }

        private void SpawnFallbackBike()
        {
            var root = new GameObject("PlayerBike_Fallback");
            root.transform.position = spawnPoint != null ? spawnPoint.position : new Vector3(0f, 1f, 0f);
            var visual = new GameObject("VisualRig");
            visual.transform.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(visual.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.65f, 1.9f);
            Destroy(body.GetComponent<Collider>());

            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.65f, 0f);
            box.size = new Vector3(0.7f, 1.2f, 2.0f);

            ActiveBike = root.AddComponent<GrauBikeController>();
            ActiveBike.visualRoot = visual.transform;
            ActiveVehicleName = "Prototype Moto";

            if (cameraRig != null) cameraRig.SetTarget(ActiveBike);
            if (hud != null) hud.Bind(this, ActiveBike, cameraRig);
        }

        private static void AttachRiderToBike(Transform visualHolder, GameObject bikeModel, GrauBikeController controller)
        {
            string[] riderPaths =
            {
                "personagens/MotocaLoko",
                "personagens/Mandraka",
                "personagens/Drake",
                "personagens/base"
            };

            GameObject riderPrefab = null;
            foreach (string path in riderPaths)
            {
                riderPrefab = Resources.Load<GameObject>(path);
                if (riderPrefab != null) break;
            }
            if (riderPrefab == null) return;

            var rider = Instantiate(riderPrefab, visualHolder);
            rider.name = "Rider_" + riderPrefab.name;

            // Strip any physics/colliders/audio from the rider prefab so it never interferes with the bike
            foreach (var rb in rider.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var col in rider.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (var al in rider.GetComponentsInChildren<AudioListener>(true)) Destroy(al);

            // Find seat marker if present on the bike, otherwise place cleanly on the saddle
            Transform seatMarker = null;
            foreach (var t in bikeModel.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("seat") || n.Contains("banco") || n.Contains("rider") || n.Contains("piloto"))
                {
                    seatMarker = t;
                    break;
                }
            }

            if (seatMarker != null)
            {
                Vector3 localSeat = visualHolder.InverseTransformPoint(seatMarker.position);
                rider.transform.localPosition = new Vector3(0f, Mathf.Clamp(localSeat.y - 0.58f, 0.05f, 0.55f), Mathf.Clamp(localSeat.z - 0.12f, -0.55f, 0.05f));
            }
            else
            {
                rider.transform.localPosition = new Vector3(0f, 0.12f, -0.26f);
            }
            rider.transform.localRotation = Quaternion.identity;

            FixPinkMaterials(rider);

            var rig = rider.AddComponent<GrauRiderRig>();
            rig.bike = controller;
        }

        private static Bounds CalculateRenderBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void FixPinkMaterials(GameObject go)
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || !m.shader.isSupported)
                    {
                        Texture mainTex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                        Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                        m.shader = urpLit;
                        if (mainTex != null && m.HasProperty("_BaseMap"))
                            m.SetTexture("_BaseMap", mainTex);
                        if (m.HasProperty("_BaseColor"))
                            m.SetColor("_BaseColor", color);
                    }

                    // Ensure brake discs, sprockets, spokes, and decals use Alpha Clipping instead of opaque black squares
                    string lower = m.name.ToLowerInvariant();
                    if (m.HasProperty("_AlphaClip") && (lower.Contains("disco") || lower.Contains("coroa") || lower.Contains("raio") || lower.Contains("spoke") || lower.Contains("brake") || lower.Contains("corrente")))
                    {
                        m.SetFloat("_AlphaClip", 1f);
                        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.42f);
                        m.EnableKeyword("_ALPHATEST_ON");
                        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                    }
                }
            }
        }
    }
}
