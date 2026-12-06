using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZenlessRunner.Editor
{
    /// <summary>
    /// Prepares imported Tripo FBX materials/textures per model for URP, sets Generic rig + looping animation
    /// for rigged characters, populates TripoAssetCatalog, and rebuilds the scene.
    /// </summary>
    public static class TripoModelSyncTool
    {
        public const string TripoFolder = "Assets/Models/Tripo";
        private const string StreetFolder = "Assets/Models/Street";
        public const string MaterialsFolder = "Assets/Models/Tripo/Materials";
        public const string HumanoidFolder = "Assets/Models/Humanoid";
        public const string HumanoidAnimatorControllerPath = "Assets/Models/Humanoid/SunbringerAnimator.controller";
        public const string CatalogPath = "Assets/Settings/TripoAssetCatalog.asset";
        public const string AnimatorControllerPath = "Assets/Models/Tripo/BangbooAnimator.controller";

        [MenuItem("ZenlessRunner/Sync Tripo Models & Rebuild Scene")]
        public static void SyncFromMenu()
        {
            string result = SyncCatalogAndRebuild();
            Debug.Log(result);
        }

        public static TripoAssetCatalog LoadOrCreateCatalog()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }

            var catalog = AssetDatabase.LoadAssetAtPath<TripoAssetCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TripoAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                AssetDatabase.SaveAssets();
            }

            return catalog;
        }

        public static string SyncCatalogAndRebuild()
        {
            string result = SyncCatalog();
            return result + " " + GreyboxSceneBuilder.BuildAndSaveScene();
        }

        [MenuItem("ZenlessRunner/Sync Tripo Models")]
        private static void SyncCatalogFromMenu()
        {
            Debug.Log(SyncCatalog());
        }

        private static string SyncCatalog()
        {
            AssetDatabase.Refresh();
            EnsureSubfolders();
            PrepareImportedFbxAssets();

            var catalog = LoadOrCreateCatalog();
            int matched = 0;

            GameObject gulliver = null;
            GameObject robin = null;
            GameObject tactical = null;
            GameObject plugboo = null;

            if (AssetDatabase.IsValidFolder(TripoFolder))
            {
                string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { TripoFolder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab == null)
                    {
                        continue;
                    }

                    string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
                    if (name.Contains("runclip"))
                    {
                        continue;
                    }
                    if (name.Contains("rigged"))
                    {
                        catalog.playerRiggedModel = prefab;
                        catalog.useRiggedPlayer = true;
                        matched++;
                        continue;
                    }

                    if (MatchesAny(name, "robin"))
                    {
                        robin = prefab;
                        matched++;
                    }
                    else if (MatchesAny(name, "tactical"))
                    {
                        tactical = prefab;
                        matched++;
                    }
                    else if (MatchesAny(name, "plugboo"))
                    {
                        plugboo = prefab;
                        matched++;
                    }
                    else if (MatchesAny(name, "player", "bangboo", "gulliver", "hero", "character"))
                    {
                        gulliver = prefab;
                        catalog.playerModel = prefab;
                        matched++;
                    }
                    else if (AssignEnvironmentOrObstacle(catalog, name, prefab))
                    {
                        matched++;
                    }
                }
            }

            catalog.buildingCafe = LoadStreetModel("Building_Cafe", catalog.buildingCafe);
            catalog.buildingVideoStore = LoadStreetModel("Building_VideoStore", catalog.buildingVideoStore);
            catalog.buildingIndustrialOffice = LoadStreetModel("Building_IndustrialOffice", catalog.buildingIndustrialOffice);
            catalog.obstacleLowBarrier = LoadStreetModel("Obstacle_LowBarrier", catalog.obstacleLowBarrier);
            catalog.obstacleHighGate = LoadStreetModel("Obstacle_HighGate", catalog.obstacleHighGate);

            catalog.humanoidPlayerModel = null;
            catalog.humanoidAnimatorController = null;

            var roster = new List<GameObject>();
            var names = new List<string>();
            if (catalog.useRiggedPlayer && catalog.playerRiggedModel != null) { roster.Add(catalog.playerRiggedModel); names.Add("EOUS"); }
            if (robin != null) { roster.Add(robin); names.Add("ROBIN"); }
            if (tactical != null) { roster.Add(tactical); names.Add("CUI"); }
            if (gulliver != null) { roster.Add(gulliver); names.Add("GULLIVER"); }
            if (plugboo != null) { roster.Add(plugboo); names.Add("PLUGBOO"); }

            catalog.playerRosterModels = roster.ToArray();
            catalog.playerRosterNames = names.ToArray();

            EnsureRiggedAnimatorController(catalog.playerRiggedModel);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            return $"Synced {matched} Tripo model(s) (roster={roster.Count}, rigged={(catalog.playerRiggedModel != null)}) into {CatalogPath}.";
        }

        private static GameObject LoadStreetModel(string name, GameObject fallback)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{StreetFolder}/{name}.fbx") ?? fallback;
        }

        private static void EnsureSubfolders()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder(TripoFolder, "Materials");
            }
        }

        private static void PrepareImportedFbxAssets()
        {
            if (!AssetDatabase.IsValidFolder(TripoFolder))
            {
                return;
            }

            var fbxFiles = new List<string>(Directory.GetFiles(TripoFolder, "*.fbx"));
            if (AssetDatabase.IsValidFolder(StreetFolder))
            {
                fbxFiles.AddRange(Directory.GetFiles(StreetFolder, "*.fbx"));
                if (!AssetDatabase.IsValidFolder($"{StreetFolder}/Materials"))
                {
                    AssetDatabase.CreateFolder(StreetFolder, "Materials");
                }
            }
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null && GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultMaterial != null)
            {
                urpLit = GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            }

            // Pass 1: Ensure Player_Bangboo_Rigged.fbx is imported as Generic first so its Avatar exists
            string riggedPath = $"{TripoFolder}/Player_Bangboo_Rigged.fbx";
            Avatar riggedAvatar = null;
            if (File.Exists(riggedPath))
            {
                var riggedImporter = AssetImporter.GetAtPath(riggedPath) as ModelImporter;
                if (riggedImporter != null)
                {
                    bool dirty = ConfigureRiggedImporter(riggedImporter, null);
                    dirty |= RemapDedicatedUrpMaterial(riggedImporter, riggedPath, urpLit);
                    if (dirty)
                    {
                        riggedImporter.SaveAndReimport();
                    }
                    riggedAvatar = LoadAvatarFromAsset(riggedPath);
                }
            }

            // Pass 2: Process all FBX files
            for (int i = 0; i < fbxFiles.Count; i++)
            {
                string assetPath = fbxFiles[i].Replace('\\', '/');
                if (string.Equals(assetPath, riggedPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                bool dirty = false;
                string lower = assetPath.ToLowerInvariant();
                if (lower.Contains("runclip"))
                {
                    dirty |= ConfigureRiggedImporter(importer, riggedAvatar);
                }
                else
                {
                    if (importer.animationType != ModelImporterAnimationType.None)
                    {
                        importer.animationType = ModelImporterAnimationType.None;
                        dirty = true;
                    }
                    dirty |= RemapDedicatedUrpMaterial(importer, assetPath, urpLit);
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static bool ConfigureRiggedImporter(ModelImporter importer, Avatar sourceAvatar)
        {
            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                dirty = true;
            }

            if (sourceAvatar == null)
            {
                if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    dirty = true;
                }
            }
            else
            {
                if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    dirty = true;
                }
                if (importer.sourceAvatar != sourceAvatar)
                {
                    importer.sourceAvatar = sourceAvatar;
                    dirty = true;
                }
            }

            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                bool clipChanged = false;
                var existing = importer.clipAnimations;
                if (existing == null || existing.Length != clips.Length)
                {
                    clipChanged = true;
                }
                for (int c = 0; c < clips.Length; c++)
                {
                    string lc = clips[c].name.ToLowerInvariant();
                    bool shouldLoop = lc.Contains("idle") || lc.Contains("run");
                    clips[c].loopTime = shouldLoop;
                    clips[c].lockRootRotation = true;
                    clips[c].lockRootPositionXZ = true;

                    if (existing != null && c < existing.Length)
                    {
                        if (existing[c].loopTime != shouldLoop || !existing[c].lockRootRotation || !existing[c].lockRootPositionXZ)
                        {
                            clipChanged = true;
                        }
                    }
                }
                if (clipChanged)
                {
                    importer.clipAnimations = clips;
                    dirty = true;
                }
            }

            return dirty;
        }

        private static bool RemapDedicatedUrpMaterial(ModelImporter importer, string fbxAssetPath, Shader urpLit)
        {
            bool dirty = false;
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                dirty = true;
            }

            string stem = Path.GetFileNameWithoutExtension(fbxAssetPath);
            string modelFolder = fbxAssetPath.Substring(0, fbxAssetPath.LastIndexOf('/'));
            string fbmDir = $"{modelFolder}/{stem}.fbm";
            bool isCharacter = modelFolder == TripoFolder && !stem.StartsWith("Building", StringComparison.OrdinalIgnoreCase);

            if (!AssetDatabase.IsValidFolder(fbmDir))
            {
                try
                {
                    importer.ExtractTextures(fbmDir);
                    AssetDatabase.Refresh();
                }
                catch
                {
                    // Ignore if FBX has no embedded textures
                }
            }

            Texture2D colorTex = FindFirstTexture(fbmDir, "Color");
            if (colorTex == null && AssetDatabase.IsValidFolder(fbmDir))
            {
                string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { fbmDir });
                Texture2D fallbackNonNormal = null;
                for (int t = 0; t < texGuids.Length; t++)
                {
                    string texPath = AssetDatabase.GUIDToAssetPath(texGuids[t]);
                    string texName = Path.GetFileNameWithoutExtension(texPath).ToLowerInvariant();
                    if (texName.Contains("color") || texName.Contains("albedo") || texName.Contains("base"))
                    {
                        colorTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                        break;
                    }
                    if (fallbackNonNormal == null && !texName.Contains("normal"))
                    {
                        fallbackNonNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    }
                }
                if (colorTex == null)
                {
                    colorTex = fallbackNonNormal;
                }
            }
            Texture2D normalTex = FindFirstTexture(fbmDir, "Normal");
            if (normalTex != null)
            {
                string normPath = AssetDatabase.GetAssetPath(normalTex);
                var normImp = AssetImporter.GetAtPath(normPath) as TextureImporter;
                if (normImp != null && normImp.textureType != TextureImporterType.NormalMap)
                {
                    normImp.textureType = TextureImporterType.NormalMap;
                    normImp.SaveAndReimport();
                }
            }

            Shader toonShader = Shader.Find("ZenlessRunner/ToonOutline");
            Shader targetShader = (isCharacter && toonShader != null) ? toonShader : urpLit;

            string matPath = $"{modelFolder}/Materials/Mat_{stem}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(targetShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (targetShader != null && mat.shader != targetShader)
            {
                mat.shader = targetShader;
            }

            mat.SetColor("_BaseColor", Color.white);
            if (colorTex != null) mat.SetTexture("_BaseMap", colorTex);
            if (normalTex != null) mat.SetTexture("_BumpMap", normalTex);

            if (isCharacter && toonShader != null && targetShader == toonShader)
            {
                mat.SetColor("_ShadowColor", new Color(0.46f, 0.52f, 0.64f, 1f));
                mat.SetFloat("_ShadowThreshold", 0.08f);
                mat.SetFloat("_ShadowFeather", 0.055f);
                mat.SetColor("_RimColor", new Color(0.85f, 0.94f, 1f, 1f));
                mat.SetFloat("_RimIntensity", 0.35f);
                mat.SetColor("_OutlineColor", new Color(0.07f, 0.08f, 0.11f, 1f));
                mat.SetFloat("_OutlineWidth", 0.015f);
            }
            else
            {
                mat.SetFloat("_Metallic", 0.06f);
                mat.SetFloat("_Smoothness", 0.36f);
            }
            EditorUtility.SetDirty(mat);

            var externalMap = importer.GetExternalObjectMap();
            var embeddedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath);
            for (int s = 0; s < subAssets.Length; s++)
            {
                if (subAssets[s] is Material embeddedMat)
                {
                    embeddedNames.Add(embeddedMat.name);
                }
            }
            GameObject fbxRoot = AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
            if (fbxRoot != null)
            {
                var renderers = fbxRoot.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    var mats = renderers[r].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] != null && !string.IsNullOrEmpty(mats[m].name))
                        {
                            embeddedNames.Add(mats[m].name);
                        }
                    }
                }
            }
            if (embeddedNames.Count == 0)
            {
                embeddedNames.Add("Color");
                embeddedNames.Add("default");
            }

            foreach (string matName in embeddedNames)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), matName);
                if (!externalMap.TryGetValue(id, out UnityEngine.Object existing) || existing != mat)
                {
                    importer.AddRemap(id, mat);
                    dirty = true;
                }
            }

            return dirty;
        }

        private static Texture2D FindFirstTexture(string folder, string stem)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return null;
            }

            string[] exts = { ".jpg", ".png", ".tga", ".jpeg" };
            for (int i = 0; i < exts.Length; i++)
            {
                string path = $"{folder}/{stem}{exts[i]}";
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null)
                {
                    return tex;
                }
            }
            return null;
        }

        private static Avatar LoadAvatarFromAsset(string fbxAssetPath)
        {
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxAssetPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is Avatar av)
                {
                    return av;
                }
            }
            return null;
        }

        private static void EnsureRiggedAnimatorController(GameObject riggedFbx)
        {
            if (riggedFbx == null)
            {
                return;
            }

            string fbxPath = AssetDatabase.GetAssetPath(riggedFbx);
            if (string.IsNullOrEmpty(fbxPath) || !File.Exists(fbxPath))
            {
                return;
            }

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            AnimationClip idleClip = null;
            AnimationClip runClip = null;
            AnimationClip jumpClip = null;
            AnimationClip slideClip = null;
            AnimationClip hitClip = null;
            AnimationClip firstClip = null;

            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    if (firstClip == null) firstClip = clip;
                    string lc = clip.name.ToLowerInvariant();
                    if (idleClip == null && lc.Contains("idle")) idleClip = clip;
                    else if (runClip == null && lc.Contains("run")) runClip = clip;
                    else if (jumpClip == null && lc.Contains("jump")) jumpClip = clip;
                    else if (slideClip == null && lc.Contains("slide")) slideClip = clip;
                    else if (hitClip == null && lc.Contains("hit")) hitClip = clip;
                }
            }

            if (firstClip == null)
            {
                return;
            }

            runClip = runClip ?? firstClip;
            idleClip = idleClip ?? runClip;
            jumpClip = jumpClip ?? runClip;
            slideClip = slideClip ?? runClip;
            hitClip = hitClip ?? runClip;

            if (File.Exists(AnimatorControllerPath))
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            ctrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

            var rootSm = ctrl.layers[0].stateMachine;
            var idleState = rootSm.AddState("Idle");
            idleState.motion = idleClip;
            rootSm.defaultState = idleState;

            var runState = rootSm.AddState("Run");
            runState.motion = runClip;

            var jumpState = rootSm.AddState("Jump");
            jumpState.motion = jumpClip;

            var slideState = rootSm.AddState("Slide");
            slideState.motion = slideClip;

            var hitState = rootSm.AddState("Hit");
            hitState.motion = hitClip;

            var idleToRun = idleState.AddTransition(runState);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0.08f;
            idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var runToIdle = runState.AddTransition(idleState);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0.08f;
            runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var anyToJump = rootSm.AddAnyStateTransition(jumpState);
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.05f;
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            var jumpToSlide = jumpState.AddTransition(slideState);
            jumpToSlide.hasExitTime = false;
            jumpToSlide.duration = 0.06f;
            jumpToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding");

            var jumpToRun = jumpState.AddTransition(runState);
            jumpToRun.hasExitTime = false;
            jumpToRun.duration = 0.08f;
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");
            jumpToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");

            var jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.hasExitTime = false;
            jumpToIdle.duration = 0.08f;
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var runToSlide = runState.AddTransition(slideState);
            runToSlide.hasExitTime = false;
            runToSlide.duration = 0.06f;
            runToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding");

            var slideToRun = slideState.AddTransition(runState);
            slideToRun.hasExitTime = false;
            slideToRun.duration = 0.08f;
            slideToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");
            slideToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var slideToIdle = slideState.AddTransition(idleState);
            slideToIdle.hasExitTime = false;
            slideToIdle.duration = 0.08f;
            slideToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");
            slideToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var anyToHit = rootSm.AddAnyStateTransition(hitState);
            anyToHit.hasExitTime = false;
            anyToHit.duration = 0.05f;
            anyToHit.canTransitionToSelf = false;
            anyToHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");

            var hitToRun = hitState.AddTransition(runState);
            hitToRun.hasExitTime = true;
            hitToRun.exitTime = 0.85f;
            hitToRun.duration = 0.1f;
            hitToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var hitToIdle = hitState.AddTransition(idleState);
            hitToIdle.hasExitTime = true;
            hitToIdle.exitTime = 0.85f;
            hitToIdle.duration = 0.1f;
            hitToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
        }

        private static void PrepareHumanoidAssets(TripoAssetCatalog catalog)
        {
            if (!AssetDatabase.IsValidFolder(HumanoidFolder))
            {
                return;
            }

            string fbxPath = $"{HumanoidFolder}/Eldreda_Sunbringer.fbx";
            if (!File.Exists(fbxPath))
            {
                return;
            }

            if (!AssetDatabase.IsValidFolder($"{HumanoidFolder}/Materials"))
            {
                AssetDatabase.CreateFolder(HumanoidFolder, "Materials");
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null && GraphicsSettings.currentRenderPipeline != null && GraphicsSettings.currentRenderPipeline.defaultMaterial != null)
            {
                urpLit = GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            }
            Shader toonShader = Shader.Find("ZenlessRunner/ToonOutline");
            Shader targetShader = toonShader != null ? toonShader : urpLit;

            var modelImp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (modelImp != null)
            {
                bool dirty = false;
                if (modelImp.animationType != ModelImporterAnimationType.Human)
                {
                    modelImp.animationType = ModelImporterAnimationType.Human;
                    dirty = true;
                }
                if (modelImp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    modelImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    dirty = true;
                }
                if (modelImp.materialLocation != ModelImporterMaterialLocation.InPrefab)
                {
                    modelImp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    dirty = true;
                }

                var texMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "MAT_Sunbringer_Body_1", $"{HumanoidFolder}/Textures/body1.png" },
                    { "skin", $"{HumanoidFolder}/Textures/body1.png" },
                    { "MAT_Sunbringer_Body_2", $"{HumanoidFolder}/Textures/body2.png" },
                    { "MAT_Sunbringer_Body_3", $"{HumanoidFolder}/Textures/body3.png" },
                    { "MAT_Sunbringer_Hair", $"{HumanoidFolder}/Textures/body3.png" },
                    { "MAT_Sunbringer_Face", $"{HumanoidFolder}/Textures/face.png" }
                };

                var externalMap = modelImp.GetExternalObjectMap();
                foreach (var kv in texMap)
                {
                    string matName = kv.Key;
                    string texPath = kv.Value;
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                    string matPath = $"{HumanoidFolder}/Materials/Mat_{matName}.mat";
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(targetShader);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    else if (targetShader != null && mat.shader != targetShader)
                    {
                        mat.shader = targetShader;
                    }

                    mat.SetColor("_BaseColor", Color.white);
                    if (tex != null) mat.SetTexture("_BaseMap", tex);
                    if (toonShader != null && targetShader == toonShader)
                    {
                        mat.SetColor("_ShadowColor", new Color(0.60f, 0.63f, 0.72f, 1f));
                        mat.SetFloat("_ShadowThreshold", 0.05f);
                        mat.SetFloat("_ShadowFeather", 0.06f);
                        mat.SetColor("_RimColor", new Color(0.92f, 0.96f, 1f, 1f));
                        mat.SetFloat("_RimIntensity", 0.25f);
                        mat.SetColor("_OutlineColor", new Color(0.08f, 0.09f, 0.12f, 1f));
                        mat.SetFloat("_OutlineWidth", 0.004f);
                    }
                    EditorUtility.SetDirty(mat);

                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), matName);
                    if (!externalMap.TryGetValue(id, out UnityEngine.Object existing) || existing != mat)
                    {
                        modelImp.AddRemap(id, mat);
                        dirty = true;
                    }
                }

                if (dirty)
                {
                    modelImp.SaveAndReimport();
                }
            }

            catalog.humanoidPlayerModel = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);

            string animFolder = $"{HumanoidFolder}/Animations";
            if (AssetDatabase.IsValidFolder(animFolder))
            {
                string[] animFiles = Directory.GetFiles(animFolder, "*.fbx");
                for (int i = 0; i < animFiles.Length; i++)
                {
                    string animPath = animFiles[i].Replace('\\', '/');
                    var animImp = AssetImporter.GetAtPath(animPath) as ModelImporter;
                    if (animImp == null) continue;

                    bool dirty = false;
                    if (animImp.animationType != ModelImporterAnimationType.Human)
                    {
                        animImp.animationType = ModelImporterAnimationType.Human;
                        dirty = true;
                    }
                    if (animImp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                    {
                        animImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                        dirty = true;
                    }

                    string fileLower = Path.GetFileNameWithoutExtension(animPath).ToLowerInvariant();
                    bool shouldLoop = fileLower.Contains("run") && !fileLower.Contains("jump") && !fileLower.Contains("slide")
                        || fileLower.Contains("sprint")
                        || fileLower.Contains("idle");

                    var clips = animImp.defaultClipAnimations;
                    if (clips != null && clips.Length > 0)
                    {
                        var existing = animImp.clipAnimations;
                        bool clipDirty = existing == null || existing.Length != clips.Length;
                        for (int c = 0; c < clips.Length; c++)
                        {
                            clips[c].loopTime = shouldLoop;
                            clips[c].lockRootRotation = true;
                            clips[c].lockRootPositionXZ = true;
                            clips[c].lockRootHeightY = true;
                            clips[c].keepOriginalOrientation = true;
                            clips[c].keepOriginalPositionY = true;
                            clips[c].keepOriginalPositionXZ = true;
                            if (existing != null && c < existing.Length)
                            {
                                if (existing[c].loopTime != shouldLoop || !existing[c].lockRootRotation || !existing[c].lockRootPositionXZ || !existing[c].lockRootHeightY)
                                {
                                    clipDirty = true;
                                }
                            }
                        }
                        if (clipDirty)
                        {
                            animImp.clipAnimations = clips;
                            dirty = true;
                        }
                    }

                    if (dirty)
                    {
                        animImp.SaveAndReimport();
                    }
                }
            }

            AnimationClip fastRunClip = FindFirstClipInAsset($"{animFolder}/FastRun.fbx");
            AnimationClip sprintClip = FindFirstClipInAsset($"{animFolder}/Sprint.fbx");
            AnimationClip jumpClip = FindFirstClipInAsset($"{animFolder}/RunningJump.fbx");
            AnimationClip slideClip = FindFirstClipInAsset($"{animFolder}/RunningSlide.fbx");

            AnimationClip runClip = fastRunClip ?? sprintClip;
            if (runClip == null)
            {
                return;
            }
            jumpClip = jumpClip ?? runClip;
            slideClip = slideClip ?? runClip;

            if (File.Exists(HumanoidAnimatorControllerPath))
            {
                AssetDatabase.DeleteAsset(HumanoidAnimatorControllerPath);
            }

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(HumanoidAnimatorControllerPath);
            ctrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsSliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

            var rootSm = ctrl.layers[0].stateMachine;
            var idleState = rootSm.AddState("Idle");
            idleState.motion = runClip;
            idleState.speed = 0.45f;
            rootSm.defaultState = idleState;

            var runState = rootSm.AddState("Run");
            runState.motion = runClip;
            runState.speed = 1.15f;

            var jumpState = rootSm.AddState("Jump");
            jumpState.motion = jumpClip;
            jumpState.speed = 1.1f;

            var slideState = rootSm.AddState("Slide");
            slideState.motion = slideClip;
            slideState.speed = 1.15f;

            var hitState = rootSm.AddState("Hit");
            hitState.motion = slideClip;
            hitState.speed = 1.0f;

            var idleToRun = idleState.AddTransition(runState);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0.08f;
            idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var runToIdle = runState.AddTransition(idleState);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0.08f;
            runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var anyToJump = rootSm.AddAnyStateTransition(jumpState);
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.05f;
            anyToJump.canTransitionToSelf = false;
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");

            var jumpToSlide = jumpState.AddTransition(slideState);
            jumpToSlide.hasExitTime = false;
            jumpToSlide.duration = 0.06f;
            jumpToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding");

            var jumpToRun = jumpState.AddTransition(runState);
            jumpToRun.hasExitTime = false;
            jumpToRun.duration = 0.08f;
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");
            jumpToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");

            var jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.hasExitTime = false;
            jumpToIdle.duration = 0.08f;
            jumpToIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var runToSlide = runState.AddTransition(slideState);
            runToSlide.hasExitTime = false;
            runToSlide.duration = 0.06f;
            runToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsSliding");

            var slideToRun = slideState.AddTransition(runState);
            slideToRun.hasExitTime = false;
            slideToRun.duration = 0.08f;
            slideToRun.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");
            slideToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var slideToIdle = slideState.AddTransition(idleState);
            slideToIdle.hasExitTime = false;
            slideToIdle.duration = 0.08f;
            slideToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSliding");
            slideToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            var anyToHit = rootSm.AddAnyStateTransition(hitState);
            anyToHit.hasExitTime = false;
            anyToHit.duration = 0.05f;
            anyToHit.canTransitionToSelf = false;
            anyToHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");

            var hitToRun = hitState.AddTransition(runState);
            hitToRun.hasExitTime = true;
            hitToRun.exitTime = 0.85f;
            hitToRun.duration = 0.1f;
            hitToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");

            var hitToIdle = hitState.AddTransition(idleState);
            hitToIdle.hasExitTime = true;
            hitToIdle.exitTime = 0.85f;
            hitToIdle.duration = 0.1f;
            hitToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            catalog.humanoidAnimatorController = ctrl;
        }

        private static AnimationClip FindFirstClipInAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath))
            {
                return null;
            }

            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        private static bool AssignEnvironmentOrObstacle(TripoAssetCatalog catalog, string lowerName, GameObject prefab)
        {
            if (MatchesAny(lowerName, "videostore", "video", "building_a", "shop_a"))
            {
                catalog.buildingVideoStore = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "container", "ramen", "building_b", "shop_b"))
            {
                catalog.buildingContainerShop = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "lamp", "streetlamp", "sign", "prop"))
            {
                catalog.propStreetLamp = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "lowbarrier", "barrier", "low"))
            {
                catalog.obstacleLowBarrier = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "highgate", "gate", "laser", "arch"))
            {
                catalog.obstacleHighGate = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "van", "blocker", "truck", "full"))
            {
                catalog.obstacleFullBlocker = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "parry", "sentinel", "mech", "drone", "enemy"))
            {
                catalog.obstacleParrySentinel = prefab;
                return true;
            }
            if (MatchesAny(lowerName, "tape", "vhs", "pickup", "coin", "gear"))
            {
                catalog.pickupRetroTape = prefab;
                return true;
            }

            return false;
        }

        private static bool MatchesAny(string input, params string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (input.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
