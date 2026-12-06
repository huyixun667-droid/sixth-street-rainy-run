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
    /// Builds the Sixth Street overcast rain-wet URP parkour scene with custom ToonOutline shaders,
    /// planar road reflection, 5 Tripo models, Cinemachine 3 rig, VFX, audio, and uGUI HUD.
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

            Sprite whiteSprite = EnsureWhiteSprite();

            // Sixth Street Shaders & Materials
            Material matWetRoad = CreateOrUpdateShaderMaterial("Mat_WetAsphaltRoad", "ZenlessRunner/WetAsphaltRoad", m =>
            {
                m.SetColor("_AsphaltColor", new Color(0.24f, 0.27f, 0.32f));
                m.SetColor("_WetColor", new Color(0.14f, 0.16f, 0.20f));
                m.SetColor("_LineColor", new Color(0.92f, 0.94f, 0.97f));
                m.SetFloat("_ReflectionStrength", 0.62f);
                m.SetFloat("_LaneHalfWidth", 1.5f);
                m.SetFloat("_EdgeHalfWidth", 4.65f);
            });

            Material matSky = CreateOrUpdateShaderMaterial("Mat_SixthStreetSky", "ZenlessRunner/OvercastSixthStreetSky", m =>
            {
                m.SetColor("_HorizonColor", new Color(0.76f, 0.82f, 0.88f));
                m.SetColor("_MidSkyColor", new Color(0.60f, 0.68f, 0.77f));
                m.SetColor("_ZenithColor", new Color(0.45f, 0.54f, 0.64f));
                m.SetColor("_CloudHighlight", new Color(0.88f, 0.92f, 0.96f));
                m.SetColor("_GroundColor", new Color(0.28f, 0.32f, 0.37f));
            });

            Material matSidewalk = CreateOrUpdateShaderMaterial("Mat_Sidewalk", "ZenlessRunner/WetAsphaltRoad", m =>
            {
                m.SetFloat("_Paving", 1f);
                m.SetColor("_AsphaltColor", new Color(0.49f, 0.50f, 0.52f));
                m.SetColor("_WetColor", new Color(0.28f, 0.30f, 0.33f));
                m.SetFloat("_ReflectionStrength", 0.16f);
            });
            Material matRailMetal = CreateOrUpdateUrpMaterial("Mat_RailMetal", new Color(0.24f, 0.27f, 0.32f), Color.black, 0.65f, 0.55f);
            Material matRailCapGold = CreateOrUpdateUrpMaterial("Mat_RailCapGold", new Color(0.84f, 0.66f, 0.26f), Color.black, 0.72f, 0.65f);
            Material matTreeTrunk = CreateOrUpdateUrpMaterial("Mat_TreeTrunk", new Color(0.24f, 0.21f, 0.19f), Color.black, 0f, 0.2f);
            Material matTreeLeaves = CreateOrUpdateToonMaterial("Mat_TreeLeaves", new Color(0.93f, 0.74f, 0.19f), new Color(0.65f, 0.46f, 0.11f), 0.007f, Color.black);
            Material matOverpass = CreateOrUpdateUrpMaterial("Mat_Overpass", new Color(0.48f, 0.53f, 0.59f), Color.black, 0.05f, 0.25f);
            Material matWarmWindowGlow = CreateOrUpdateUrpMaterial("Mat_WarmWindowGlow", new Color(1f, 0.78f, 0.36f), new Color(1f, 0.68f, 0.24f) * 1.65f, 0f, 0.8f);

            Material matLaneCyan = CreateOrUpdateUrpMaterial("Mat_LaneNeonCyan", new Color(0.15f, 0.94f, 1f), new Color(0.15f, 0.94f, 1f) * 1.6f, 0.1f, 0.8f);
            Material matEdgeYellow = CreateOrUpdateUrpMaterial("Mat_EdgeNeonYellow", new Color(0.96f, 0.82f, 0.08f), new Color(0.96f, 0.82f, 0.08f) * 2.0f, 0.1f, 0.8f);
            Material matBuildingDark = CreateOrUpdateUrpMaterial("Mat_BuildingDark", new Color(0.25f, 0.28f, 0.33f), Color.black, 0.1f, 0.3f);
            Material matBuildingPink = CreateOrUpdateUrpMaterial("Mat_BuildingNeonPink", new Color(0.85f, 0.28f, 0.22f), new Color(0.4f, 0.08f, 0.05f), 0.1f, 0.4f);

            Material matPlayerBody = CreateOrUpdateToonMaterial("Mat_PlayerBody", new Color(0.18f, 0.78f, 0.85f), new Color(0.10f, 0.42f, 0.50f), 0.015f, Color.black);
            Material matPlayerVisor = CreateOrUpdateToonMaterial("Mat_PlayerVisor", new Color(0.13f, 0.15f, 0.20f), new Color(0.06f, 0.08f, 0.12f), 0.014f, Color.black);
            Material matPlayerTrim = CreateOrUpdateUrpMaterial("Mat_PlayerTrim", new Color(1f, 0.82f, 0.12f), new Color(1f, 0.78f, 0.08f) * 2.1f, 0.2f, 0.75f);

            Material matObsLow = CreateOrUpdateToonMaterial("Mat_ObstacleLow", new Color(0.92f, 0.45f, 0.14f), new Color(0.58f, 0.24f, 0.06f), 0.018f, Color.black);
            Material matObsHigh = CreateOrUpdateToonMaterial("Mat_ObstacleHigh", new Color(0.78f, 0.28f, 0.16f), new Color(0.46f, 0.14f, 0.08f), 0.018f, Color.black);
            Material matObsFull = CreateOrUpdateToonMaterial("Mat_ObstacleFull", new Color(0.27f, 0.32f, 0.39f), new Color(0.15f, 0.18f, 0.24f), 0.018f, Color.black);
            Material matParrySentinel = CreateOrUpdateToonMaterial("Mat_ParrySentinel", new Color(0.96f, 0.78f, 0.09f), new Color(0.68f, 0.48f, 0.04f), 0.018f, new Color(0.35f, 0.25f, 0f));
            Material matObsCrossDark = CreateOrUpdateToonMaterial("Mat_ObstacleCrossDark", new Color(0.14f, 0.16f, 0.20f), new Color(0.07f, 0.08f, 0.11f), 0.010f, Color.black);
            Material matCollectible = CreateOrUpdateToonMaterial("Mat_Collectible", new Color(0.15f, 0.94f, 1f), new Color(0.06f, 0.56f, 0.70f), 0.014f, new Color(0f, 0.65f, 0.85f) * 1.1f);

            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();

            // Build fresh scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Overcast Sixth Street Atmosphere & Skybox
            RenderSettings.skybox = matSky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.75f, 0.81f, 0.87f);
            RenderSettings.fogDensity = 0.0075f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.74f, 0.80f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.63f, 0.70f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.36f, 0.42f);

            // Overcast Daylight Key Light (soft shadows)
            var keyLightGo = new GameObject("OvercastKeyLight");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.95f, 0.97f, 1.0f);
            keyLight.intensity = 1.35f;
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

            // Warm Amber Storefront Fill Light
            var rimLightGo = new GameObject("WarmStorefrontFillLight");
            var rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(1.0f, 0.82f, 0.58f);
            rimLight.intensity = 0.45f;
            rimLight.shadows = LightShadows.None;
            rimLightGo.transform.rotation = Quaternion.Euler(22f, 138f, 0f);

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
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 260f;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(0f, 3.6f, -6.8f);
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

            // Player + VisualRoot (Tripo 4-Bangboo Roster or placeholder) + Camera Proxies
            TripoAssetCatalog catalog = TripoModelSyncTool.LoadOrCreateCatalog();
            RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(TripoModelSyncTool.AnimatorControllerPath);

            var playerGo = new GameObject("Player");
            playerGo.transform.position = Vector3.zero;
            var playerController = playerGo.AddComponent<PlayerRunnerController>();

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(playerGo.transform, false);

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
            var roadRefl = systemsGo.AddComponent<RoadPlanarReflection>();
            var impulseSource = systemsGo.AddComponent<CinemachineImpulseSource>();
            impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulseSource.ImpulseDefinition.ImpulseDuration = 0.22f;

            trackGen.ConfigureReferences(
                playerGo.transform,
                catalog,
                matWetRoad,
                matSidewalk,
                matRailMetal,
                matRailCapGold,
                matTreeTrunk,
                matTreeLeaves,
                matOverpass,
                matWarmWindowGlow,
                matBuildingDark,
                matBuildingPink,
                matLaneCyan,
                matEdgeYellow,
                matObsLow,
                matObsHigh,
                matObsFull,
                matParrySentinel,
                matObsCrossDark,
                matCollectible);

            camCtrl.ConfigureReferences(vcam, impulseSource, volume);
            vfxCtrl.ConfigureReferences(playerGo.transform, camGo.transform);
            roadRefl.ConfigureReferences(cam);
            parrySys.ConfigureReferences(playerController, trackGen, camCtrl, vfxCtrl, audioCtrl);
            playerController.ConfigureReferences(
                visualRoot.transform,
                followProxy.transform,
                lookProxy.transform,
                parrySys,
                camCtrl,
                vfxCtrl,
                audioCtrl,
                catalog,
                matPlayerTrim,
                matPlayerVisor,
                animCtrl);

            if (catalog.playerRosterModels != null && catalog.playerRosterModels.Length > 0)
            {
                playerController.RebuildVisualForIndex(0);
            }
            else if (catalog.playerModel != null)
            {
                TripoAssetCatalog.TryInstantiateNormalized(catalog.playerModel, visualRoot.transform, new Vector3(0.95f, 1.7f, 1.25f));
            }
            else
            {
                BuildBangbooPlaceholder(visualRoot.transform, matPlayerBody, matPlayerVisor, matPlayerTrim);
            }

            // 3D Dual-Pedestal Character Select Stage (shown during RunState.Ready)
            var selectStageGo = new GameObject("CharacterSelectStageRoot");
            var fillLightGo = new GameObject("SelectStageFillLight");
            fillLightGo.transform.SetParent(selectStageGo.transform, false);
            fillLightGo.transform.position = new Vector3(0f, 3.0f, -3.8f);
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(1f, 0.96f, 0.90f, 1f);
            fillLight.range = 12f;
            fillLight.intensity = 5.0f;

            BuildShowcasePedestal(
                "CenterPedestal_Eous",
                selectStageGo.transform,
                new Vector3(0f, 1.25f, -1.2f),
                matBuildingDark,
                matEdgeYellow,
                catalog.playerRiggedModel != null ? catalog.playerRiggedModel : catalog.playerModel,
                animCtrl,
                new Vector3(1.55f, 2.05f, 1.55f),
                catalog.playerYawOffset + 180f,
                out Transform leftModelPivot,
                out Renderer leftRingRenderer);

            Transform rightModelPivot = null;
            Renderer rightRingRenderer = null;

            // Stylized uGUI HUD & Overlays
            BuildHUDAndEventSystem(
                systemsGo,
                parrySys,
                audioCtrl,
                playerController,
                whiteSprite,
                selectStageGo,
                leftModelPivot,
                rightModelPivot,
                leftRingRenderer,
                rightRingRenderer,
                matEdgeYellow,
                matLaneCyan);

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

        private static Material CreateOrUpdateShaderMaterial(string matName, string shaderName, System.Action<Material> configure)
        {
            string path = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null && GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultMaterial != null)
            {
                shader = GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            }

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateToonMaterial(
            string matName,
            Color baseColor,
            Color shadowColor,
            float outlineWidth,
            Color emissionColor)
        {
            return CreateOrUpdateShaderMaterial(matName, "ZenlessRunner/ToonOutline", m =>
            {
                m.SetColor("_BaseColor", baseColor);
                m.SetColor("_ShadowColor", shadowColor);
                m.SetFloat("_ShadowThreshold", 0.08f);
                m.SetFloat("_ShadowFeather", 0.055f);
                m.SetColor("_RimColor", new Color(0.88f, 0.95f, 1f, 1f));
                m.SetFloat("_RimIntensity", 0.36f);
                m.SetColor("_OutlineColor", new Color(0.07f, 0.08f, 0.11f, 1f));
                m.SetFloat("_OutlineWidth", outlineWidth);
                m.SetColor("_EmissionColor", emissionColor);
            });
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

            // Keep the authored color grade when rebuilding the scene.
            profile.components.RemoveAll(component => component == null);
            T Effect<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T existing))
                    return existing;

                T effect = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }

            if (!profile.TryGet<Tonemapping>(out _))
                Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<ColorAdjustments>(out _))
            {
                var grade = Effect<ColorAdjustments>();
                grade.postExposure.Override(0.15f);
                grade.contrast.Override(6f);
                grade.saturation.Override(-7f);
            }

            if (!profile.TryGet<SplitToning>(out _))
            {
                var split = Effect<SplitToning>();
                split.shadows.Override(new Color(0.47f, 0.50f, 0.54f));
                split.highlights.Override(new Color(0.53f, 0.50f, 0.46f));
                split.balance.Override(5f);
            }

            if (!profile.TryGet<Bloom>(out _))
            {
                var bloom = Effect<Bloom>();
                bloom.threshold.Override(1.12f);
                bloom.intensity.Override(0.26f);
                bloom.scatter.Override(0.56f);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildBangbooPlaceholder(Transform visualRoot, Material bodyMat, Material visorMat, Material trimMat)
        {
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

        private static void BuildShowcasePedestal(
            string name,
            Transform parent,
            Vector3 position,
            Material baseMat,
            Material ringMat,
            GameObject prefab,
            RuntimeAnimatorController animCtrl,
            Vector3 targetSize,
            float showcaseYaw,
            out Transform modelPivot,
            out Renderer ringRenderer)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            CreatePart("PedestalBase", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(1.85f, 0.10f, 1.85f), Quaternion.identity, baseMat);

            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringGo.name = "PedestalRing";
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.11f, 0f);
            ringGo.transform.localScale = new Vector3(1.98f, 0.03f, 1.98f);
            var col = ringGo.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            ringRenderer = ringGo.GetComponent<Renderer>();
            if (ringMat != null) ringRenderer.sharedMaterial = ringMat;

            var pivotGo = new GameObject("ModelPivot");
            pivotGo.transform.SetParent(root.transform, false);
            pivotGo.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            modelPivot = pivotGo.transform;

            if (prefab != null)
            {
                var inst = TripoAssetCatalog.TryInstantiateNormalized(prefab, modelPivot, targetSize, showcaseYaw);
                if (inst != null && animCtrl != null)
                {
                    GameObject animTarget = inst.transform.childCount > 0 ? inst.transform.GetChild(0).gameObject : inst;
                    var anim = animTarget.GetComponent<Animator>();
                    if (anim == null) anim = animTarget.AddComponent<Animator>();
                    anim.runtimeAnimatorController = animCtrl;
                    anim.applyRootMotion = false;
                    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
            }
        }

        private static void BuildHUDAndEventSystem(
            GameObject systemsGo,
            ParryDodgeSystem parrySys,
            RunnerAudioController audioCtrl,
            PlayerRunnerController playerCtrl,
            Sprite whiteSprite,
            GameObject selectStageRoot,
            Transform leftModelPivot,
            Transform rightModelPivot,
            Renderer leftRingRenderer,
            Renderer rightRingRenderer,
            Material selectedRingMat,
            Material unselectedRingMat)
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

            Font uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SmileySans-Oblique.ttf");
            if (uiFont == null) uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/ZZZDisplay.ttf");
            if (uiFont == null) uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf");
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            s_displayFont = uiFont;
            s_bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/NotoSansSC-Bold.otf")
                ?? AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/SimHei.ttf")
                ?? uiFont;

            Sprite zzzCardNormal = EnsureZzzUiSprite("ZZZ_CardNormal", 512, 160, ZzzSpriteKind.CardNormal);
            Sprite zzzCardActive = EnsureZzzUiSprite("ZZZ_CardActive", 512, 160, ZzzSpriteKind.CardActive);
            Sprite zzzSkewCta = EnsureZzzUiSprite("ZZZ_SkewCTA", 360, 96, ZzzSpriteKind.SkewCta);
            Sprite zzzHazard = EnsureZzzUiSprite("ZZZ_HazardStripe", 256, 24, ZzzSpriteKind.HazardStripe);

            Color zzzYellow = new Color(0.843f, 1f, 0f, 1f);
            Color zzzOrange = new Color(1f, 0.36f, 0f, 1f);
            Color zzzCyan = new Color(0.15f, 0.94f, 1f, 1f);
            Color darkPlate = new Color(0.08f, 0.09f, 0.12f, 0.64f);

            var flashGo = CreatePanel("FlashOverlay", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1f, 1f, 0f, 0f));
            var flashOverlay = flashGo.GetComponent<Image>();
            flashOverlay.raycastTarget = false;

            // Gameplay-only HUD root (hidden during Character Select so 3D pedestals breathe)
            var gameplayHudGo = new GameObject("GameplayHudRoot");
            gameplayHudGo.transform.SetParent(canvasGo.transform, false);
            var ghRt = gameplayHudGo.AddComponent<RectTransform>();
            ghRt.anchorMin = Vector2.zero;
            ghRt.anchorMax = Vector2.one;
            ghRt.offsetMin = Vector2.zero;
            ghRt.offsetMax = Vector2.zero;

            // Top-left plate: Compact ZZZ Agent Vitals (Badge + HP Blocks + Parry Energy)
            var topLeft = CreatePanel("TopLeftPlate", gameplayHudGo.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(390f, 132f), Color.white);
            if (zzzCardNormal != null) topLeft.GetComponent<Image>().sprite = zzzCardNormal;
            else topLeft.GetComponent<Image>().color = darkPlate;
            CreatePanel("TopLeftAccent", topLeft.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(10f, -12f), zzzYellow);

            Text agentBadgeText = CreateText("AgentBadgeText", topLeft.transform, uiFont, "伊欧斯  ·  <color=#D7FF00>C</color> 换邦布", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, new Vector2(24f, -14f), new Vector2(340f, 28f), new Vector2(0f, 1f));

            var hpBars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var hpGo = CreatePanel($"HP_Block_{i}", topLeft.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f + i * 114f, 48f), new Vector2(106f, 20f), zzzYellow);
                hpBars[i] = hpGo.GetComponent<Image>();
            }

            CreateText("EnergyLabel", topLeft.transform, uiFont, "弹反能量", 14, FontStyle.Normal, zzzCyan, TextAnchor.MiddleLeft, new Vector2(24f, 26f), new Vector2(120f, 20f), new Vector2(0f, 0f));
            var energyBg = CreatePanel("ParryEnergyBg", topLeft.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 14f), new Vector2(334f, 10f), new Color(0.18f, 0.2f, 0.26f, 0.85f));
            var energyFillGo = CreatePanel("ParryEnergyFill", energyBg.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, zzzCyan);
            var energyFillImg = energyFillGo.GetComponent<Image>();
            energyFillImg.sprite = whiteSprite;
            energyFillImg.type = Image.Type.Filled;
            energyFillImg.fillMethod = Image.FillMethod.Horizontal;
            energyFillImg.fillAmount = 0f;

            // Top-right plate: Prominent ZZZ Score Display (Acid Lime border + Hazard Stripe + 58pt Score)
            var topRight = CreatePanel("TopRightPlate", gameplayHudGo.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -28f), new Vector2(420f, 148f), Color.white);
            if (zzzCardActive != null) topRight.GetComponent<Image>().sprite = zzzCardActive;
            else topRight.GetComponent<Image>().color = darkPlate;
            CreatePanel("TopRightAccent", topRight.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(10f, -12f), zzzYellow);
            var scoreHazard = CreatePanel("ScoreHazard", topRight.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -6f), new Vector2(180f, 12f), Color.white);
            if (zzzHazard != null) scoreHazard.GetComponent<Image>().sprite = zzzHazard;
            else scoreHazard.GetComponent<Image>().color = zzzOrange;

            CreateText("ScoreMicro", topRight.transform, uiFont, "SCORE // 得分", 15, FontStyle.Normal, zzzCyan, TextAnchor.MiddleRight, new Vector2(-24f, -14f), new Vector2(220f, 22f), new Vector2(1f, 1f));
            Text scoreText = CreateText("ScoreText", topRight.transform, uiFont, "0", 58, FontStyle.Normal, zzzYellow, TextAnchor.MiddleRight, new Vector2(-24f, -34f), new Vector2(370f, 68f), new Vector2(1f, 1f));
            Text distText = CreateText("DistanceText", topRight.transform, uiFont, "0 米", 22, FontStyle.Normal, zzzCyan, TextAnchor.MiddleLeft, new Vector2(24f, 16f), new Vector2(180f, 28f), new Vector2(0f, 0f));
            Text speedText = CreateText("SpeedText", topRight.transform, uiFont, "16.0 米/秒", 20, FontStyle.Normal, new Color(0.84f, 0.88f, 0.96f), TextAnchor.MiddleRight, new Vector2(-24f, 16f), new Vector2(180f, 28f), new Vector2(1f, 0f));

            // Floating Combo Over Eous (no border box — tracks Eous in screen space)
            Text comboText = CreateText("FloatingComboText", gameplayHudGo.transform, uiFont, "连击 ×2", 44, FontStyle.Normal, zzzYellow, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(320f, 64f), new Vector2(0.5f, 0.5f));
            comboText.gameObject.SetActive(false);

            // Bottom Controls Hint Strip (Gameplay)
            CreatePanel("ControlsHintBg", gameplayHudGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1180f, 40f), darkPlate);
            CreateText("ControlsHint", gameplayHudGo.transform, uiFont, "<color=#D7FF00>空格</color> 跳跃    <color=#D7FF00>S</color> 滑铲    <color=#D7FF00>A / D</color> 变道    <color=#D7FF00>Shift</color> 弹反    <color=#D7FF00>C</color> 换邦布", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 20f), new Vector2(1180f, 36f), new Vector2(0.5f, 0f));

            // Center Parry Window Alert Banner
            var parryAlert = CreatePanel("ParryAlertBanner", canvasGo.transform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 68f), zzzYellow);
            CreateText("ParryAlertLabel", parryAlert.transform, uiFont, "弹反时机！  Shift / 右键", 32, FontStyle.Normal, new Color(0.05f, 0.06f, 0.1f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(440f, 60f), new Vector2(0.5f, 0.5f));
            parryAlert.SetActive(false);

            // Center Perfect Parry Slam Banner
            Text perfectSlam = CreateText("PerfectParrySlam", canvasGo.transform, uiFont, "完美弹反！  +500", 56, FontStyle.Normal, zzzYellow, TextAnchor.MiddleCenter, new Vector2(0f, 110f), new Vector2(920f, 96f), new Vector2(0.5f, 0.5f));
            perfectSlam.gameObject.SetActive(false);

            // Ready Overlay Panel (Translucent ZZZ Character Select matching concept art)
            var readyPanel = CreatePanel("ReadyPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));

            var topBanner = CreatePanel("SelectHeader", readyPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -28f), new Vector2(540f, 124f), Color.white);
            if (zzzCardNormal != null) topBanner.GetComponent<Image>().sprite = zzzCardNormal;
            else topBanner.GetComponent<Image>().color = darkPlate;
            CreatePanel("SelectHeaderBar", topBanner.transform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(10f, -16f), zzzYellow);
            var hazardGo = CreatePanel("SelectHazard", topBanner.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -6f), new Vector2(210f, 14f), Color.white);
            if (zzzHazard != null) hazardGo.GetComponent<Image>().sprite = zzzHazard;
            else hazardGo.GetComponent<Image>().color = zzzOrange;
            CreateText("SelectMicro", topBanner.transform, uiFont, "SIXTH STREET  ·  RUN 01", 14, FontStyle.Normal, zzzCyan, TextAnchor.MiddleLeft, new Vector2(28f, -10f), new Vector2(400f, 20f), new Vector2(0f, 1f));
            CreateText("SelectTitle", topBanner.transform, uiFont, "六分街 // 出战整备", 42, FontStyle.Normal, zzzYellow, TextAnchor.MiddleLeft, new Vector2(28f, -30f), new Vector2(490f, 52f), new Vector2(0f, 1f));
            CreateText("SelectSub", topBanner.transform, uiFont, "邦布 伊欧斯 已就位 · 准备冲刺", 20, FontStyle.Normal, new Color(0.92f, 0.94f, 0.98f), TextAnchor.MiddleLeft, new Vector2(28f, -82f), new Vector2(490f, 32f), new Vector2(0f, 1f));

            var leftCard = CreatePanel("CenterAgentCard", readyPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 82f), new Vector2(330f, 108f), Color.white);
            var leftCardImg = leftCard.GetComponent<Image>();
            if (zzzCardActive != null) leftCardImg.sprite = zzzCardActive;
            else leftCardImg.color = darkPlate;
            var leftCardBar = CreatePanel("LeftCardBar", leftCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(-24f, 6f), zzzYellow);
            var leftBadgeGo = CreatePanel("LeftSelectedBadge", leftCard.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, 10f), new Vector2(96f, 28f), zzzYellow);
            CreateText("LeftBadgeText", leftBadgeGo.transform, uiFont, "出战中", 16, FontStyle.Normal, new Color(0.06f, 0.07f, 0.09f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(90f, 24f), new Vector2(0.5f, 0.5f));
            var leftBtn = leftCard.AddComponent<Button>();
            CreateText("LeftName", leftCard.transform, uiFont, "伊欧斯", 34, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -34f), new Vector2(300f, 44f), new Vector2(0.5f, 1f));
            CreateText("LeftTag", leftCard.transform, uiFont, "EOUS · 邦布特工  |  跑酷 · 弹反", 16, FontStyle.Normal, zzzCyan, TextAnchor.MiddleCenter, new Vector2(0f, -76f), new Vector2(300f, 28f), new Vector2(0f, 1f));

            Button startBtn = CreateButton("StartButton", readyPanel.transform, uiFont, "出击！ <size=18>[空格]</size>", new Vector2(190f, 96f), new Vector2(270f, 76f), Color.white, new Color(0.05f, 0.06f, 0.1f));
            if (zzzSkewCta != null) startBtn.GetComponent<Image>().sprite = zzzSkewCta;
            else startBtn.GetComponent<Image>().color = zzzYellow;

            CreatePanel("SelectControlsBg", readyPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(980f, 36f), new Color(0.08f, 0.09f, 0.12f, 0.60f));
            CreateText("SelectControlsHint", readyPanel.transform, uiFont, "<color=#D7FF00>空格</color> 跳跃    <color=#D7FF00>S</color> 滑铲    <color=#D7FF00>A / D</color> 变道    <color=#D7FF00>Shift</color> 弹反    <color=#D7FF00>C</color> 换邦布", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 18f), new Vector2(960f, 34f), new Vector2(0.5f, 0f));

            var selectStage = systemsGo.AddComponent<CharacterSelectStage>();
            selectStage.ConfigureReferences(
                selectStageRoot,
                leftModelPivot,
                rightModelPivot,
                leftRingRenderer,
                rightRingRenderer,
                selectedRingMat,
                unselectedRingMat,
                leftBtn,
                null,
                leftCardBar.GetComponent<Image>(),
                null,
                playerCtrl,
                audioCtrl,
                leftCardImg,
                null,
                zzzCardActive,
                zzzCardNormal,
                leftBadgeGo,
                null);

            // Game Over Overlay Panel
            var lostPanel = CreatePanel("LostPanel", canvasGo.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.08f, 0.02f, 0.05f, 0.72f));
            var lostCard = CreatePanel("LostCard", lostPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 400f), Color.white);
            if (zzzCardNormal != null) lostCard.GetComponent<Image>().sprite = zzzCardNormal;
            else lostCard.GetComponent<Image>().color = darkPlate;
            CreatePanel("LostCardBar", lostCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 12f), new Color(1f, 0.165f, 0.427f));
            CreateText("LostTitle", lostCard.transform, uiFont, "信号丢失", 52, FontStyle.Normal, new Color(1f, 0.22f, 0.46f), TextAnchor.MiddleCenter, new Vector2(0f, -62f), new Vector2(680f, 68f), new Vector2(0.5f, 1f));
            Text lostSummary = CreateText("LostSummary", lostCard.transform, uiFont, "本局得分  0", 24, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, -172f), new Vector2(680f, 130f), new Vector2(0.5f, 1f));
            Button restartBtn = CreateButton("RestartButton", lostCard.transform, uiFont, "再来一局 <size=18>[R / 空格]</size>", new Vector2(0f, 48f), new Vector2(360f, 72f), zzzYellow, new Color(0.05f, 0.06f, 0.1f));
            lostPanel.SetActive(false);

            // Top-right Audio Mute Toggle Pill (always accessible)
            var muteGo = CreatePanel("MuteButton", canvasGo.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 16f), new Vector2(160f, 38f), Color.white);
            if (zzzCardNormal != null) muteGo.GetComponent<Image>().sprite = zzzCardNormal;
            else muteGo.GetComponent<Image>().color = darkPlate;
            var muteBtn = muteGo.AddComponent<Button>();
            var muteLabel = CreateText("MuteLabel", muteGo.transform, uiFont, "<color=#D7FF00>M</color>  音效 · 开", 18, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(170f, 36f), new Vector2(0.5f, 0.5f));

            var hud = systemsGo.AddComponent<RunnerHUDController>();
            hud.ConfigureReferences(
                parrySys,
                audioCtrl,
                playerCtrl,
                scoreText,
                distText,
                speedText,
                agentBadgeText,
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
                muteLabel,
                gameplayHudGo);
        }

        private enum ZzzSpriteKind { CardNormal, CardActive, SkewCta, HazardStripe }

        private static Sprite EnsureZzzUiSprite(string name, int w, int h, ZzzSpriteKind kind)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures"))
            {
                AssetDatabase.CreateFolder("Assets", "Textures");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Textures/UI"))
            {
                AssetDatabase.CreateFolder("Assets/Textures", "UI");
            }

            string path = $"Assets/Textures/UI/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color32[w * h];

            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 fillNormal = new Color32(20, 23, 30, 158);
            Color32 fillActive = new Color32(20, 23, 30, 174);
            Color32 borderNormal = new Color32(140, 153, 173, 145);
            Color32 borderLime = new Color32(215, 255, 0, 255);
            Color32 orange = new Color32(255, 92, 0, 255);
            Color32 darkOutline = new Color32(15, 18, 24, 245);

            int chamfer = 18;
            int skewPx = 28;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = clear;
                    if (kind == ZzzSpriteKind.CardNormal || kind == ZzzSpriteKind.CardActive)
                    {
                        bool cutTopRight = (w - 1 - x) + (h - 1 - y) < chamfer;
                        bool cutBottomLeft = x + y < chamfer;
                        if (!cutTopRight && !cutBottomLeft)
                        {
                            int borderW = kind == ZzzSpriteKind.CardActive ? 4 : 2;
                            bool onEdge = x < borderW || x >= w - borderW || y < borderW || y >= h - borderW
                                || (w - 1 - x) + (h - 1 - y) < chamfer + borderW + 1
                                || x + y < chamfer + borderW + 1;
                            if (onEdge)
                            {
                                c = kind == ZzzSpriteKind.CardActive ? borderLime : borderNormal;
                            }
                            else
                            {
                                c = kind == ZzzSpriteKind.CardActive ? fillActive : fillNormal;
                            }
                        }
                    }
                    else if (kind == ZzzSpriteKind.SkewCta)
                    {
                        float tY = y / (float)Mathf.Max(1, h - 1);
                        float leftX = (1f - tY) * skewPx;
                        float rightX = w - 1 - tY * skewPx;
                        if (x >= leftX && x <= rightX)
                        {
                            bool onEdge = y < 3 || y >= h - 3 || x < leftX + 4 || x > rightX - 4;
                            if (onEdge)
                            {
                                c = darkOutline;
                            }
                            else if (x > rightX - 42 && x < rightX - 20)
                            {
                                c = orange;
                            }
                            else
                            {
                                c = borderLime;
                            }
                        }
                    }
                    else if (kind == ZzzSpriteKind.HazardStripe)
                    {
                        int stripe = (x + y) % 24;
                        c = stripe < 12 ? orange : new Color32(20, 23, 30, 140);
                    }

                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

        private static Font s_displayFont;
        private static Font s_bodyFont;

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
            txt.font = (fontSize >= 28 && s_displayFont != null)
                ? s_displayFont
                : (s_bodyFont != null ? s_bodyFont : font);
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Normal;
            txt.supportRichText = true;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            if (color.r + color.g + color.b >= 0.6f)
            {
                var ol = go.AddComponent<Outline>();
                ol.effectColor = new Color(0.03f, 0.04f, 0.06f, 0.85f);
                ol.effectDistance = new Vector2(1.6f, -1.6f);
            }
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
            txt.font = s_displayFont != null ? s_displayFont : font;
            txt.text = label;
            txt.fontSize = 32;
            txt.fontStyle = FontStyle.Normal;
            txt.supportRichText = true;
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
