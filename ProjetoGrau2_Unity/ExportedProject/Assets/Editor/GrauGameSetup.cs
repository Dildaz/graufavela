using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GrauGame.Editor
{
    /// <summary>
    /// Automates URP pipeline creation, dummy-shader material repair, playable 3D scene creation,
    /// and iOS Metal/IL2CPP PlayerSettings configuration.
    /// </summary>
    public static class GrauGameSetup
    {
        private const string UrpAssetPath = "Assets/Settings/GrauURPAsset.asset";
        private const string PlayableScenePath = "Assets/Scenes/GrauPlayable.unity";
        private const string ExtractedCityScenePath = "Assets/Ash Assets/Arcade Bike Physics Pro/Demo Scenes/Demo Scene.unity";
        private const string CityPlayableScenePath = "Assets/Scenes/GrauCityPlayable.unity";

        [InitializeOnLoadMethod]
        private static void AutoWireAppIconOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                const string iconPath = "Assets/Settings/AppIcon_1024x1024.png";
                var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
                if (iconTex == null) return;

                var current = PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any);
                if (current != null && current.Length > 0 && current[0] == iconTex)
                    return;

                ConfigureiOSPlayerSettings();
                AssetDatabase.SaveAssets();
            };
        }

        [MenuItem("GrauGame/Run Full URP + Scene + iOS Setup")]
        public static void RunFullSetup()
        {
            Debug.Log("[GrauGameSetup] Starting full Unity 6 URP + Real City Scene + iOS setup...");
            EnsureURPPipelineAsset();
            UpgradeDummyMaterialsToURP();
            FixAlphaCutoutAndGlassMaterials();
            SetupRealCityMap();
            ConfigureiOSPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GrauGameSetup] Full setup completed successfully!");
        }

        [MenuItem("GrauGame/Setup REAL City Map (Demo Scene.unity -> GrauCityPlayable)")]
        public static void SetupRealCityMap()
        {
            if (!File.Exists(ExtractedCityScenePath))
            {
                Debug.LogWarning("[GrauGameSetup] Extracted city scene not found; falling back to GrauPlayable.");
                CreatePlayableGrauScene();
                return;
            }

            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.OpenScene(ExtractedCityScenePath, OpenSceneMode.Single);

            // Disable any old cameras & audio listeners so our GrauCameraRig owns rendering cleanly
            foreach (var oldCam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                oldCam.gameObject.SetActive(false);
            }
            foreach (var oldAl in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                oldAl.enabled = false;
            }
            // Hide any old broken UI canvases from the extracted scene
            foreach (var oldCanvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                oldCanvas.gameObject.SetActive(false);
            }

            // Pick a real road spawn point in the extracted city (shifted left onto the open asphalt lane)
            Vector3 spawnPos = new Vector3(-4.5f, 1.5f, 0f);
            Quaternion spawnRot = Quaternion.Euler(0f, -6f, 0f);
            string[] preferredMarkers = { "Rua do Grau", "InicioAulaMoto", "Garagem do Jogador", "GaragemPoint", "Inicio/Chegada" };
            foreach (string markerName in preferredMarkers)
            {
                var marker = GameObject.Find(markerName);
                if (marker != null)
                {
                    Vector3 leftOffset = -marker.transform.right * 4.5f;
                    spawnPos = marker.transform.position + leftOffset + Vector3.up * 1.5f;
                    spawnRot = Quaternion.Euler(0f, marker.transform.eulerAngles.y - 6f, 0f);
                    Debug.Log($"[GrauGameSetup] Using city spawn marker '{markerName}' (shifted to open lane) at {spawnPos}");
                    break;
                }
            }

            // Create clean Grau Camera
            var camGo = new GameObject("GrauMainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = spawnPos + new Vector3(0f, 3f, -6f);
            var camRig = camGo.AddComponent<GrauCameraRig>();

            // Create Spawn Point
            var spawnGo = new GameObject("PlayerSpawnPoint");
            spawnGo.transform.SetPositionAndRotation(spawnPos, spawnRot);

            // Create GrauGameManager (Spawner + iOS Mobile HUD + AdMob/UMP)
            var gmGo = new GameObject("GrauGameManager");
            var hud = gmGo.AddComponent<GrauMobileHUD>();
            var spawner = gmGo.AddComponent<GrauVehicleSpawner>();
            spawner.spawnPoint = spawnGo.transform;
            spawner.cameraRig = camRig;
            spawner.hud = hud;

            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources"));
            const string adMobConfigPath = "Assets/Resources/AdMobConfig.asset";
            var adMobConfig = AssetDatabase.LoadAssetAtPath<AdMobConfig>(adMobConfigPath);
            if (adMobConfig == null)
            {
                adMobConfig = ScriptableObject.CreateInstance<AdMobConfig>();
                AssetDatabase.CreateAsset(adMobConfig, adMobConfigPath);
            }
            SyncProductionAdMobConfig(adMobConfig);
            var adMob = gmGo.AddComponent<AdMobManager>();
            adMob.config = adMobConfig;
            gmGo.AddComponent<AppRateManager>();

            EditorSceneManager.SaveScene(scene, CityPlayableScenePath);

            // Set GrauCityPlayable as Scene 0 in Build Settings
            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(CityPlayableScenePath, true)
            };
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != CityPlayableScenePath && File.Exists(existing.path))
                    buildScenes.Add(existing);
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            Debug.Log("[GrauGameSetup] Real 3D city scene saved to " + CityPlayableScenePath + " and set as Scene 0!");
        }

        [MenuItem("GrauGame/1. Setup URP Pipeline Asset")]
        public static void EnsureURPPipelineAsset()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Settings"));

            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (existing == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                string rendererPath = "Assets/Settings/GrauURPRenderer.asset";
                AssetDatabase.CreateAsset(rendererData, rendererPath);

                var pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                pipelineAsset.shadowDistance = 75f;
                pipelineAsset.msaaSampleCount = 2;
                pipelineAsset.renderScale = 1.0f;
                AssetDatabase.CreateAsset(pipelineAsset, UrpAssetPath);
                existing = pipelineAsset;
                Debug.Log("[GrauGameSetup] Created new URP Pipeline Asset at " + UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = existing;
            int qualityCount = QualitySettings.names.Length;
            for (int i = 0; i < qualityCount; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = existing;
            }
            Debug.Log("[GrauGameSetup] Assigned URP Pipeline Asset to GraphicsSettings and all Quality levels.");
        }

        [MenuItem("GrauGame/2. Upgrade Dummy Materials to URP")]
        public static void UpgradeDummyMaterialsToURP()
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            var urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            if (urpLit == null)
            {
                Debug.LogError("[GrauGameSetup] Could not find 'Universal Render Pipeline/Lit' shader!");
                return;
            }

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            int upgraded = 0;

            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                string shaderName = mat.shader != null ? mat.shader.name : string.Empty;
                bool isBrokenOrDummy = mat.shader == null
                    || shaderName == "Hidden/InternalErrorShader"
                    || !mat.shader.isSupported
                    || shaderName.StartsWith("Atlas/")
                    || shaderName.StartsWith("BoneCracker")
                    || shaderName.StartsWith("RCCP")
                    || shaderName.StartsWith("Shader Graphs/RCCP")
                    || shaderName.StartsWith("ProjetoGrau2/")
                    || shaderName.Contains("Skidmark");

                if (!isBrokenOrDummy) continue;

                Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                if (mainTex == null && mat.HasProperty("_MainTex"))
                    mainTex = mat.GetTexture("_MainTex");

                Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                Color baseColor = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    baseColor = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    baseColor = mat.GetColor("_Color");

                string lower = (shaderName + " " + mat.name).ToLowerInvariant();
                Shader targetShader = urpLit;
                if ((lower.Contains("particle") || lower.Contains("fogo") || lower.Contains("smoke") || lower.Contains("spark") || lower.Contains("raspada")) && urpParticle != null)
                    targetShader = urpParticle;
                else if ((lower.Contains("unlit") || lower.Contains("neon") || lower.Contains("sky") || lower.Contains("ceu")) && urpUnlit != null)
                    targetShader = urpUnlit;

                mat.shader = targetShader;
                if (mainTex != null && mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", mainTex);
                if (bumpMap != null && mat.HasProperty("_BumpMap"))
                    mat.SetTexture("_BumpMap", bumpMap);
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", baseColor);

                EditorUtility.SetDirty(mat);
                upgraded++;
            }

            Debug.Log($"[GrauGameSetup] Upgraded {upgraded} materials to real Unity 6 URP shaders.");
        }

        [MenuItem("GrauGame/2b. Fix Alpha Cutout (Trees, Wheels) & Glass Materials")]
        public static void FixAlphaCutoutAndGlassMaterials()
        {
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            int cutoutFixed = 0;
            int glassFixed = 0;

            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                if (!mat.shader.name.StartsWith("Universal Render Pipeline/")) continue;

                Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                string texName = baseTex != null ? baseTex.name.ToLowerInvariant() : string.Empty;
                string matName = mat.name.ToLowerInvariant();
                string combined = matName + " " + texName;

                bool isGlass = combined.Contains("vidro") || combined.Contains("glass") || combined.Contains("parabrisa") || combined.Contains("lente");
                bool isFoliage = combined.Contains("folha") || combined.Contains("leaf") || combined.Contains("leaves")
                    || combined.Contains("palm") || combined.Contains("coqueir") || combined.Contains("arvor")
                    || combined.Contains("tree") || combined.Contains("mato") || combined.Contains("bush")
                    || combined.Contains("arbust") || combined.Contains("planta") || combined.Contains("grama")
                    || combined.Contains("veg") || combined.Contains("cerca") || combined.Contains("fence")
                    || combined.Contains("grade");
                bool isBikeCutout = combined.Contains("disco") || combined.Contains("coroa") || combined.Contains("raio")
                    || combined.Contains("spoke") || combined.Contains("brake") || combined.Contains("freio")
                    || combined.Contains("corrente") || combined.Contains("chain") || combined.Contains("roda")
                    || combined.Contains("wheel") || combined.Contains("decal") || combined.Contains("adesivo")
                    || combined.Contains("shadow") || combined.Contains("sombra");

                // Also detect textures that actually have an alpha channel in their importer
                bool textureHasAlpha = false;
                if (baseTex != null)
                {
                    string texPath = AssetDatabase.GetAssetPath(baseTex);
                    if (!string.IsNullOrEmpty(texPath))
                    {
                        var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
                        if (importer != null && importer.DoesSourceTextureHaveAlpha())
                            textureHasAlpha = true;
                    }
                }

                if (isGlass)
                {
                    SetUrpTransparent(mat);
                    EditorUtility.SetDirty(mat);
                    glassFixed++;
                }
                else if (isFoliage || (isBikeCutout && textureHasAlpha) || (textureHasAlpha && mat.renderQueue >= 2450))
                {
                    SetUrpAlphaCutout(mat, doubleSided: isFoliage);
                    EditorUtility.SetDirty(mat);
                    cutoutFixed++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[GrauGameSetup] Fixed {cutoutFixed} alpha-cutout materials (foliage/wheels/decals) and {glassFixed} glass materials.");
        }

        private static void SetUrpAlphaCutout(Material mat, bool doubleSided)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f); // Opaque + AlphaClip
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.42f);
            if (doubleSided && mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Off (double-sided)

            mat.EnableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
        }

        private static void SetUrpTransparent(Material mat)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f); // Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);

            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;

            if (mat.HasProperty("_BaseColor"))
            {
                Color c = mat.GetColor("_BaseColor");
                if (c.a > 0.85f)
                {
                    c.a = 0.38f;
                    mat.SetColor("_BaseColor", c);
                }
            }
        }

        [MenuItem("GrauGame/3. Create Playable Grau 3D Scene")]
        public static void CreatePlayableGrauScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Configure Sun Light
            var light = Object.FindFirstObjectByType<Light>();
            if (light != null)
            {
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                light.color = new Color(1f, 0.96f, 0.88f);
                light.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            // Configure Camera with GrauCameraRig
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.transform.position = new Vector3(0f, 3f, -6f);
            mainCam.clearFlags = CameraClearFlags.Skybox;
            var camRig = mainCam.gameObject.GetComponent<GrauCameraRig>() ?? mainCam.gameObject.AddComponent<GrauCameraRig>();

            // Build Brazilian Grau Street & Stunt Straightaway
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var roadMat = new Material(urpLit) { name = "GrauAsphaltMat" };
            roadMat.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.19f, 1f));
            AssetDatabase.CreateAsset(roadMat, "Assets/Settings/GrauAsphaltMat.mat");

            var stripeMat = new Material(urpLit) { name = "GrauStripeMat" };
            stripeMat.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.12f, 1f));
            AssetDatabase.CreateAsset(stripeMat, "Assets/Settings/GrauStripeMat.mat");

            var grassMat = new Material(urpLit) { name = "GrauGrassMat" };
            grassMat.SetColor("_BaseColor", new Color(0.22f, 0.38f, 0.2f, 1f));
            AssetDatabase.CreateAsset(grassMat, "Assets/Settings/GrauGrassMat.mat");

            var envRoot = new GameObject("Environment");

            // Ground plane
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "GroundTerrain";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(600f, 1f, 600f);
            ground.GetComponent<Renderer>().sharedMaterial = grassMat;

            // Long Grau Avenue
            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "GrauAvenue";
            road.transform.SetParent(envRoot.transform);
            road.transform.position = new Vector3(0f, 0.01f, 150f);
            road.transform.localScale = new Vector3(16f, 0.05f, 500f);
            road.GetComponent<Renderer>().sharedMaterial = roadMat;

            // Center dashed road markings
            for (int i = -10; i < 40; i++)
            {
                var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"RoadDash_{i}";
                dash.transform.SetParent(envRoot.transform);
                dash.transform.position = new Vector3(0f, 0.045f, i * 10f);
                dash.transform.localScale = new Vector3(0.28f, 0.01f, 4.5f);
                dash.GetComponent<Renderer>().sharedMaterial = stripeMat;
                Object.DestroyImmediate(dash.GetComponent<Collider>());
            }

            // Spawn Point
            var spawnGo = new GameObject("PlayerSpawnPoint");
            spawnGo.transform.position = new Vector3(0f, 0.4f, 0f);

            // Game Manager (Spawner + iOS Mobile HUD + AdMob/UMP Manager)
            var gmGo = new GameObject("GrauGameManager");
            var hud = gmGo.AddComponent<GrauMobileHUD>();
            var spawner = gmGo.AddComponent<GrauVehicleSpawner>();
            spawner.spawnPoint = spawnGo.transform;
            spawner.cameraRig = camRig;
            spawner.hud = hud;

            // Ensure AdMobConfig.asset exists in Resources and wire AdMobManager
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources"));
            const string adMobConfigPath = "Assets/Resources/AdMobConfig.asset";
            var adMobConfig = AssetDatabase.LoadAssetAtPath<AdMobConfig>(adMobConfigPath);
            if (adMobConfig == null)
            {
                adMobConfig = ScriptableObject.CreateInstance<AdMobConfig>();
                AssetDatabase.CreateAsset(adMobConfig, adMobConfigPath);
                Debug.Log("[GrauGameSetup] Created AdMobConfig asset at " + adMobConfigPath);
            }
            var adMob = gmGo.AddComponent<AdMobManager>();
            adMob.config = adMobConfig;

            EditorSceneManager.SaveScene(scene, PlayableScenePath);

            // Put GrauPlayable as Scene 0 in Build Settings while keeping extracted scenes listed
            var buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(PlayableScenePath, true)
            };
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != PlayableScenePath && File.Exists(existing.path))
                    buildScenes.Add(existing);
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();

            Debug.Log("[GrauGameSetup] Saved playable scene to " + PlayableScenePath + " and set as Scene 0.");
        }

        [MenuItem("GrauGame/4. Configure iOS Metal + IL2CPP PlayerSettings")]
        public static void ConfigureiOSPlayerSettings()
        {
            PlayerSettings.companyName = "GrauGame";
            PlayerSettings.productName = "Projeto Grau 2 - Favela";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "grau.favela");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.iOS, 1); // ARM64
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.statusBarStyle = iOSStatusBarStyle.Default;
            PlayerSettings.statusBarHidden = true;

            // Keep AdMobConfig.asset synced with production iOS AdMob IDs
            var adMobConfig = AssetDatabase.LoadAssetAtPath<AdMobConfig>("Assets/Resources/AdMobConfig.asset");
            if (adMobConfig != null)
                SyncProductionAdMobConfig(adMobConfig);

            // Landscape orientation for mobile motorcycle controls
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Force Metal on iOS
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });

            // Wire up the 1024x1024 3D App Icon for Default & iOS builds (including Codemagic)
            const string iconPath = "Assets/Settings/AppIcon_1024x1024.png";
            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                int[] iosAppSizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.iOS, IconKind.Application);
                if (iosAppSizes != null && iosAppSizes.Length > 0)
                    PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.iOS, Enumerable.Repeat(iconTex, iosAppSizes.Length).ToArray(), IconKind.Application);

                int[] iosStoreSizes = PlayerSettings.GetIconSizes(UnityEditor.Build.NamedBuildTarget.iOS, IconKind.Store);
                if (iosStoreSizes != null && iosStoreSizes.Length > 0)
                    PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.iOS, Enumerable.Repeat(iconTex, iosStoreSizes.Length).ToArray(), IconKind.Store);

                Debug.Log("[GrauGameSetup] Assigned 3D AppIcon_1024x1024.png to Default and iOS Application/Store icon slots.");
            }
            else
            {
                Debug.LogWarning("[GrauGameSetup] AppIcon_1024x1024.png not found at " + iconPath);
            }

            Debug.Log("[GrauGameSetup] Configured iOS PlayerSettings (IL2CPP, ARM64, Metal, iOS 15.0+, Landscape).");
        }

        private static void SyncProductionAdMobConfig(AdMobConfig cfg)
        {
            cfg.iosAppId = "ca-app-pub-6687779687898901~4614195981";
            cfg.iosAppOpenId = "ca-app-pub-6687779687898901/4286892928";
            cfg.iosInterstitialId = "ca-app-pub-6687779687898901/5626848579";
            cfg.iosNativeAdvancedId = "ca-app-pub-6687779687898901/1687603569";
            cfg.iosRewardedId = "ca-app-pub-6687779687898901/4516470558";
            cfg.iosBannerId = "";
            cfg.enableBanner = false;
            cfg.enableAppOpenAd = true;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
        }
    }
}
