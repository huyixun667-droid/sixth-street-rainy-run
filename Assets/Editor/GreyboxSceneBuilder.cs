using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ZenlessRunner.Editor
{
    /// <summary>
    /// Builds the complete Stage 2 URP greybox parkour scene, materials, Volume profile, Cinemachine rig, and uGUI HUD.
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        private const string MaterialsDir = "Assets/Materials/Greybox";
        private const string SettingsDir = "Assets/Settings";
        private const string ScenesDir = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/RunnerGreybox.unity";
        private const string VolumeProfilePath = "Assets/Settings/RunnerGreyboxVolumeProfile.asset";
        private const string WhiteSpritePath = "Assets/Materials/Greybox/UIWhite.png";

        [MenuItem("ZenlessRunner/Build Stage 2 Greybox Scene")]
        public static void BuildFromMenu()
        {
            string result = BuildAndSaveScene();
            Debug.Log(result);
        }

        public static string BuildAndSaveScene()
        {
            EnsureDirectories();
            SetHighestDesktopQualityTier();

            // Persistent 4x4 white sprite for filled UI bars
            Sprite whiteSprite = EnsureWhiteSprite();

            // Persistent URP Lit materials
            Material matRoadDeck = CreateOrUpdateUrpMaterial("Mat_RoadDeck", new Color(0.082f, 0.094f, 0.141f), Color.black, 0.15f, 0.35f);
            Material matLaneCyan = CreateOrUpdateUrpMaterial("Mat_LaneNeonCyan", new Color(0f, 0.94f, 1f), new Color(0f, 0.94f, 1f) * 2.2f, 0.1f, 0.8f);
            Material matEdgeYellow = CreateOrUpdateUrpMaterial("Mat_EdgeNeonYellow", new Color(0.85f, 1f, 0f), new Color(0.85f, 1f, 0f) * 2.2f, 0.1f, 0.8f);
            Material matBuildingDark = CreateOrUpdateUrpMaterial("Mat_BuildingDark", new Color(0.11f, 0.125f, 0.20f), Color.black, 0.2f, 0.25f);
            Material matBuildingPink = CreateOrUpdateUrpMaterial("Mat_BuildingNeonPink", new Color(1f, 0.165f, 0.427f), new Color(1f, 0.165f, 0.427f) * 2.0f, 0.1f, 0.8f);

            Material matPlayerBody = CreateOrUpdateUrpMaterial("Mat_PlayerBody", new Color(0.16f, 0.95f, 1f), new Color(0.08f, 0.55f, 0.7f) * 0.9f, 0.2f, 0.75f);
            Material matPlayerVisor = CreateOrUpdateUrpMaterial("Mat_PlayerVisor", new Color(0.067f, 0.075f, 0.11f), new Color(0.03f, 0.05f, 0.08f), 0.7f, 0.9f);
            Material matPlayerTrim = CreateOrUpdateUrpMaterial("Mat_PlayerTrim", new Color(0.85f, 1f, 0f), new Color(0.85f, 1f, 0f) * 1.8f, 0.2f, 0.7f);

            Material matObsLow = CreateOrUpdateUrpMaterial("Mat_ObstacleLow", new Color(1f, 0.42f, 0.10f), new Color(1f, 0.35f, 0.05f) * 1.1f, 0.3f, 0.5f);
            Material matObsHigh = CreateOrUpdateUrpMaterial("Mat_ObstacleHigh", new Color(1f, 0.118f, 0.431f), new Color(1f, 0.118f, 0.431f) * 2.1f, 0.1f, 0.85f);
            Material matObsFull = CreateOrUpdateUrpMaterial("Mat_ObstacleFull", new Color(0.557f, 0.110f, 0.212f), new Color(0.25f, 0.03f, 0.08f), 0.35f, 0.4f);
            Material matParrySentinel = CreateOrUpdateUrpMaterial("Mat_ParrySentinel", new Color(1f, 0.902f, 0f), new Color(1f, 0.902f, 0f) * 2.6f, 0.3f, 0.8f);
            Material matCollectible = CreateOrUpdateUrpMaterial("Mat_Collectible", new Color(0f, 1f, 0.784f), new Color(0f, 1f, 0.784f) * 2.2f, 0.4f, 0.9f);

            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

            // Build fresh scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Urban night lighting & fog
            Color nightSky = new Color(0.043f, 0.051f, 0.094f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.055f, 0.067f, 0.133f);
            RenderSettings.fogDensity = 0.0085f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.21f, 0.34f);

            // Key light (shadows on)
            var keyLightGo = new GameObject("KeyDirectionalLight");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.95f, 0.97f, 1.0f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            // Cyan rim light (no shadows)
            var rimLightGo = new GameObject("CyanRimLight");
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.15f, 0.82f, 1.0f);
            rimLight.intensity = 0.75f;
            rimLight.shadows = LightShadows.None;
            rimLightGo.transform.rotation = Quaternion.Euler(22f, 145f, 0f);

            // Global Volume
            var volumeGo = new GameObject("GlobalVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = volumeProfile;

            // Main Camera + CinemachineBrain + URP PostProcessing
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = nightSky;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 260f;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(0f, 5.2f, -7.8f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            // Cinemachine 3 Virtual Camera (no Deoccluder!)
            var vcamGo = new GameObject("RunnerCinemachineCam");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = 60f;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 260f;
            vcam.Lens = lens;

            var follow = vcamGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 3.6f, -6.8f);
            follow.TrackerSettings.PositionDamping = new Vector3(0.35f, 0.2f, 0.05f);

            var composer = vcamGo.AddComponent<CinemachineRotationComposer>();
            composer.TargetOffset = new Vector3(0f, 0.6f, 0f);
            composer.Damping = new Vector2(0.25f, 0.25f);

            vcamGo.AddComponent<CinemachineImpulseListener>();

            // Player + VisualRoot (Tripo normalized model if available, else Bangboo placeholder) + Camera Proxies
            TripoAssetCatalog catalog = TripoModelSyncTool.LoadOrCreateCatalog();
            var playerGo = new GameObject("Player");
            playerGo.transform.position = Vector3.zero;
            var playerController = playerGo.AddComponent<PlayerRunnerController>();

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(playerGo.transform, false);
            if (catalog.playerModel != null)
            {
                TripoAssetCatalog.TryInstantiateNormalized(catalog.playerModel, visualRoot.transform, new Vector3(0.95f, 1.7f, 1.25f));
            }
            else
            {
                BuildBangbooPlaceholder(visualRoot.transform, matPlayerBody, matPlayerVisor, matPlayerTrim);
            }

            var followProxy = new GameObject("CameraFollowProxy");
            followProxy.transform.SetParent(null, false);
            followProxy.transform.position = new Vector3(0f, 1.0f, 0f);

            var lookProxy = new GameObject("CameraLookProxy");
            lookProxy.transform.SetParent(null, false);
            lookProxy.transform.position = new Vector3(0f, 1.4f, 7.5f);

            vcam.Follow = followProxy.transform;
            vcam.LookAt = lookProxy.transform;

            // Core Game Systems
            var systemsGo = new GameObject("GameSystems");
            systemsGo.AddComponent<GameLoopManager>();
            var trackGen = systemsGo.AddComponent<TrackGenerator>();
            var parrySys = systemsGo.AddComponent<ParryDodgeSystem>();
            var camCtrl = systemsGo.AddComponent<RunnerCameraController>();
            var vfxCtrl = systemsGo.AddComponent<RunnerVfxController>();
            var audioCtrl = systemsGo.AddComponent<RunnerAudioController>();
            var impulseSource = systemsGo.AddComponent<CinemachineImpulseSource>();
            impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulseSource.ImpulseDefinition.ImpulseDuration = 0.22f;

            trackGen.ConfigureReferences(
                playerGo.transform,
                catalog,
                matRoadDeck,
                matLaneCyan,
                matEdgeYellow,
                matBuildingDark,
                matBuildingPink,
                matObsLow,
                matObsHigh,
                matObsFull,
                matParrySentinel,
                matCollectible);

            camCtrl.ConfigureReferences(vcam, impulseSource, volume);
            vfxCtrl.ConfigureReferences(playerGo.transform, camGo.transform);
            parrySys.ConfigureReferences(playerController, trackGen, camCtrl, vfxCtrl, audioCtrl);
            playerController.ConfigureReferences(visualRoot.transform, followProxy.transform, lookProxy.transform, parrySys, camCtrl, vfxCtrl, audioCtrl);

            // Stylized uGUI HUD & Overlays
            BuildHUDAndEventSystem(systemsGo, parrySys, audioCtrl, whiteSprite);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"OK: RunnerGreybox built and saved at {ScenePath}";
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }
            if (!AssetDatabase.IsValidFolder(MaterialsDir))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "Greybox");
            }
            if (!AssetDatabase.IsValidFolder(SettingsDir))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }
            if (!AssetDatabase.IsValidFolder(ScenesDir))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
        }

        private static void SetHighestDesktopQualityTier()
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0)
            {
                return;
            }

            int chosen = names.Length - 1;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].Contains("PC") || names[i].Contains("High") || names[i].Contains("Ultra"))
                {
                    chosen = i;
                }
            }

            QualitySettings.SetQualityLevel(chosen, true);
        }

        private static Sprite EnsureWhiteSprite()
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), WhiteSpritePath);
            if (!File.Exists(fullPath))
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(WhiteSpritePath, ImportAssetOptions.ForceUpdate);
            }

            var importer = AssetImporter.GetAtPath(WhiteSpritePath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
        }

        private static Material CreateOrUpdateUrpMaterial(
            string matName,
            Color baseColor,
            Color emissionColor,
            float metallic,
            float smoothness)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null && GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultMaterial != null)
            {
                urpLit = GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            }

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emissionColor.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tone))
            {
                tone = profile.Add<Tonemapping>(true);
            }
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.75f);
            bloom.scatter.Override(0.65f);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.4f);

            if (!profile.TryGet(out ChromaticAberration ca))
            {
                ca = profile.Add<ChromaticAberration>(true);
            }
            ca.active = true;
            ca.intensity.Override(0f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildBangbooPlaceholder(Transform visualRoot, Material bodyMat, Material visorMat, Material trimMat)
        {
            // Stylized Bangboo/mech silhouette (~1.7m tall) inside VisualRoot so Stage 3 swaps cleanly
            CreatePart("BodyCapsule", PrimitiveType.Capsule, visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(0.72f, 0.72f, 0.72f), Quaternion.identity, bodyMat);
            CreatePart("Visor", PrimitiveType.Cube, visualRoot, new Vector3(0f, 1.08f, 0.28f), new Vector3(0.52f, 0.22f, 0.24f), Quaternion.identity, visorMat);
            CreatePart("Ear_L", PrimitiveType.Cube, visualRoot, new Vector3(-0.22f, 1.62f, -0.02f), new Vector3(0.14f, 0.38f, 0.14f), Quaternion.Euler(0f, 0f, 14f), trimMat);
            CreatePart("Ear_R", PrimitiveType.Cube, visualRoot, new Vector3(0.22f, 1.62f, -0.02f), new Vector3(0.14f, 0.38f, 0.14f), Quaternion.Euler(0f, 0f, -14f), trimMat);
            CreatePart("JetPack", PrimitiveType.Cube, visualRoot, new Vector3(0f, 0.86f, -0.34f), new Vector3(0.46f, 0.52f, 0.24f), Quaternion.identity, visorMat);
            CreatePart("HoverBoard", PrimitiveType.Cube, visualRoot, new Vector3(0f, 0.10f, 0.05f), new Vector3(0.68f, 0.10f, 1.15f), Quaternion.identity, trimMat);
        }

        private static void CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        private static void BuildHUDAndEventSystem(GameObject systemsGo, ParryDodgeSystem parrySys, RunnerAudioController audioCtrl, Sprite whiteSprite)
        {
            var eventSysGo = new GameObject("EventSystem");
            eventSysGo.AddComponent<EventSystem>();
            eventSysGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("RunnerHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color zzzYellow = new Color(0.85f, 1f, 0f, 1f);
            Color zzzCyan = new Color(0f, 0.94f, 1f, 1f);
            Color darkPlate = new Color(0.06f, 0.07f, 0.11f, 0.85f);

            // Fullscreen non-blocking hit/parry flash overlay
            var flashGo = CreatePanel("FlashOverlay", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 0f, 0f));
            var flashOverlay = flashGo.GetComponent<Image>();
            flashOverlay.raycastTarget = false;

            // Top-left plate: Score, Distance, Speed, Health Bars
            var topLeft = CreatePanel("TopLeftPlate", canvasGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(460f, 175f), darkPlate);
            CreatePanel("TopLeftAccent", topLeft.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 0f), zzzYellow);

            Text scoreText = CreateText("ScoreText", topLeft.transform, uiFont, "SCORE  0", 40, FontStyle.BoldAndItalic, Color.white, TextAnchor.MiddleLeft, new Vector2(26f, -18f), new Vector2(410f, 52f), new Vector2(0f, 1f));
            Text distText = CreateText("DistanceText", topLeft.transform, uiFont, "0000 m", 26, FontStyle.Bold, zzzCyan, TextAnchor.MiddleLeft, new Vector2(26f, -70f), new Vector2(210f, 36f), new Vector2(0f, 1f));
            Text speedText = CreateText("SpeedText", topLeft.transform, uiFont, "16.0 m/s", 24, FontStyle.Bold, new Color(0.8f, 0.85f, 0.95f), TextAnchor.MiddleRight, new Vector2(236f, -70f), new Vector2(195f, 36f), new Vector2(0f, 1f));

            // 3 Health blocks
            var hpBars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var hpGo = CreatePanel($"HP_Block_{i}", topLeft.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f + i * 136f, 20f), new Vector2(124f, 22f), zzzYellow);
                hpBars[i] = hpGo.GetComponent<Image>();
            }

            // Top-right plate: Combo + Parry Energy Gauge
            var topRight = CreatePanel("TopRightPlate", canvasGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(360f, 132f), darkPlate);
            CreatePanel("TopRightAccent", topRight.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(10f, 0f), zzzCyan);
            Text comboText = CreateText("ComboText", topRight.transform, uiFont, "COMBO  x1", 42, FontStyle.BoldAndItalic, zzzYellow, TextAnchor.MiddleRight, new Vector2(-24f, -16f), new Vector2(310f, 56f), new Vector2(1f, 1f));
            CreateText("EnergyLabel", topRight.transform, uiFont, "PARRY CHARGE", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, new Vector2(-334f, -84f), new Vector2(160f, 28f), new Vector2(1f, 1f));

            var energyBg = CreatePanel("ParryEnergyBg", topRight.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 20f), new Vector2(310f, 18f), new Color(0.18f, 0.2f, 0.26f, 1f));
            var energyFillGo = CreatePanel("ParryEnergyFill", energyBg.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, zzzCyan);
            var energyFillImg = energyFillGo.GetComponent<Image>();
            energyFillImg.sprite = whiteSprite;
            energyFillImg.type = Image.Type.Filled;
            energyFillImg.fillMethod = Image.FillMethod.Horizontal;
            energyFillImg.fillAmount = 0f;

            // Bottom Controls Hint Strip
            CreateText("ControlsHint", canvasGo.transform, uiFont, "[A / D] LANE   |   [W / SPACE] JUMP   |   [S] SLIDE / DROP   |   [SHIFT / RMB] PARRY", 20, FontStyle.Bold, new Color(0.85f, 0.9f, 1f, 0.78f), TextAnchor.MiddleCenter, new Vector2(0f, 24f), new Vector2(1200f, 36f), new Vector2(0.5f, 0f));

            // Center Parry Window Alert Banner
            var parryAlert = CreatePanel("ParryAlertBanner", canvasGo.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 68f), new Color(0.85f, 1f, 0f, 0.94f));
            CreateText("ParryAlertLabel", parryAlert.transform, uiFont, "[SHIFT / RMB]  PARRY NOW!", 32, FontStyle.BoldAndItalic, new Color(0.05f, 0.06f, 0.1f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(440f, 60f), new Vector2(0.5f, 0.5f));
            parryAlert.SetActive(false);

            // Center Perfect Parry Slam Banner
            Text perfectSlam = CreateText("PerfectParrySlam", canvasGo.transform, uiFont, "PERFECT PARRY!  +500", 56, FontStyle.BoldAndItalic, zzzYellow, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(920f, 96f), new Vector2(0.5f, 0.5f));
            perfectSlam.gameObject.SetActive(false);

            // Ready Overlay Panel
            var readyPanel = CreatePanel("ReadyPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.04f, 0.05f, 0.09f, 0.76f));
            var readyCard = CreatePanel("ReadyCard", readyPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 380f), darkPlate);
            CreatePanel("ReadyCardBar", readyCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 12f), zzzYellow);
            CreateText("Title", readyCard.transform, uiFont, "HOLLOW RUNNER // GREYBOX", 46, FontStyle.BoldAndItalic, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -68f), new Vector2(720f, 64f), new Vector2(0.5f, 1f));
            CreateText("Subtitle", readyCard.transform, uiFont, "STAGE 2 PLAYABLE PROTOTYPE  •  PRESS SPACE OR CLICK START\nSHIFT / RIGHT-CLICK ON YELLOW FLASH TO PARRY", 22, FontStyle.Bold, zzzCyan, TextAnchor.MiddleCenter, new Vector2(0f, -158f), new Vector2(720f, 76f), new Vector2(0.5f, 1f));
            Button startBtn = CreateButton("StartButton", readyCard.transform, uiFont, "START RUN  [SPACE]", new Vector2(0f, 52f), new Vector2(360f, 74f), zzzYellow, new Color(0.05f, 0.06f, 0.1f));

            // Game Over Overlay Panel
            var lostPanel = CreatePanel("LostPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.02f, 0.05f, 0.82f));
            var lostCard = CreatePanel("LostCard", lostPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 400f), darkPlate);
            CreatePanel("LostCardBar", lostCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 12f), new Color(1f, 0.165f, 0.427f));
            CreateText("LostTitle", lostCard.transform, uiFont, "SIGNAL LOST", 52, FontStyle.BoldAndItalic, new Color(1f, 0.22f, 0.46f), TextAnchor.MiddleCenter, new Vector2(0f, -62f), new Vector2(680f, 68f), new Vector2(0.5f, 1f));
            Text lostSummary = CreateText("LostSummary", lostCard.transform, uiFont, "SCORE  0", 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -172f), new Vector2(680f, 130f), new Vector2(0.5f, 1f));
            Button restartBtn = CreateButton("RestartButton", lostCard.transform, uiFont, "RETRY  [R / SPACE]", new Vector2(0f, 48f), new Vector2(360f, 72f), zzzYellow, new Color(0.05f, 0.06f, 0.1f));
            lostPanel.SetActive(false);

            // Bottom-right Audio Mute Toggle Button
            var muteGo = CreatePanel("MuteButton", canvasGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 22f), new Vector2(180f, 40f), darkPlate);
            var muteBtn = muteGo.AddComponent<Button>();
            var muteLabel = CreateText("MuteLabel", muteGo.transform, uiFont, "[M] AUDIO: ON", 18, FontStyle.Bold, zzzCyan, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(170f, 36f), new Vector2(0.5f, 0.5f));

            var hud = systemsGo.AddComponent<RunnerHUDController>();
            hud.ConfigureReferences(
                parrySys,
                audioCtrl,
                scoreText,
                distText,
                speedText,
                comboText,
                energyFillImg,
                hpBars,
                parryAlert,
                perfectSlam,
                flashOverlay,
                readyPanel,
                startBtn,
                lostPanel,
                lostSummary,
                restartBtn,
                muteBtn,
                muteLabel);
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Font font,
            string label,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color bgColor,
            Color textColor)
        {
            var go = CreatePanel(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), anchoredPos, sizeDelta, bgColor);
            var btn = go.AddComponent<Button>();
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var rt = labelGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var txt = labelGo.AddComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = 28;
            txt.fontStyle = FontStyle.BoldAndItalic;
            txt.color = textColor;
            txt.alignment = TextAnchor.MiddleCenter;
            return btn;
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            foreach (var existing in EditorBuildSettings.scenes)
            {
                if (existing.path != scenePath)
                {
                    list.Add(existing);
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
