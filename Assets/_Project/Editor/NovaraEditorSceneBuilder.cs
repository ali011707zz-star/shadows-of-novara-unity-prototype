using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Novara.AI;
using Novara.Audio;
using Novara.City;
using Novara.Core;
using Novara.Simulation;

namespace Novara.EditorTools
{
    public static class NovaraEditorSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/NovaraVerticalSlice.unity";
        private const string UrpDir = "Assets/_Project/Settings/URP";
        private const string GenMatDir = "Assets/_Project/Materials/Generated";
        private const string ConfigPath = "Assets/_Project/Settings/ScriptableObjects/NovaraConfig.asset";
        private const string AnimControllerPath = "Assets/_Project/Models/Characters/PlayerAnimator.controller";

        [MenuItem("Novara/1. Setup URP & Build Vertical Slice (150x150m)")]
        public static void BuildCompleteVerticalSlice()
        {
            // Force Unity & glTFast / TrueTypeFontImporter / AudioImporter to finish importing all assets before loading
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Directory.CreateDirectory(UrpDir);
            Directory.CreateDirectory(GenMatDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();

            EnsureAlwaysIncludedShaders();
            SetupUrpAssets();
            NovaraConfigAsset cfg = CreateOrLoadConfig();
            const string playerModelPath = "Assets/_Project/Models/Characters/casual-man.glb";
            AnimatorController animCtrl = CreatePlayerAnimatorController(playerModelPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Custom/CoastalSky skybox is created by CoastalAdventureWorldBuilder and assigned/persisted by CoastalAtmosphereController

            // Main Camera framed on sunlit Harbor Quay looking across main boat pier, Hero Sailboat, turquoise bay, town terraces & Lighthouse
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.36f, 0.68f, 0.96f, 1f);
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 1350f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-47.5f, 5.2f, -6.2f);
            camGo.transform.LookAt(new Vector3(-16.0f, 3.0f, -18.0f));

            // Main Directional Sun Light (driven at runtime & Edit-mode by CoastalAtmosphereController)
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.05f;
            sun.color = new Color(1.0f, 0.96f, 0.80f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(46f, -36f, 0f);

            // Port Novara Coastal Adventure Root
            var bootGo = new GameObject("PortNovaraAdventure");
            var adventureBoot = bootGo.AddComponent<Novara.Adventure.AdventureBootstrap>();

            var worldGo = new GameObject("CoastalWorld");
            worldGo.transform.SetParent(bootGo.transform, false);
            var worldBuilder = worldGo.AddComponent<Novara.Adventure.CoastalAdventureWorldBuilder>();
            worldBuilder.SetVisualAssets(
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Procedural/desert_sand_albedo.png")
                    ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/beige_wall_001/beige_wall_001_color_1k.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/leafy_grass/leafy_grass_color_1k.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/beige_wall_001/beige_wall_001_color_1k.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/floor_tiles_06/floor_tiles_06_color_1k.jpg")
                    ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving/hexagonal_concrete_paving_color_1k.jpg"),
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/PBR/painted_plaster_wall/painted_plaster_wall_color_1k.jpg"),
                RequireModel("Assets/_Project/Models/Trees/date_palm.glb"),
                RequireModel("Assets/_Project/Models/Trees/elm_tree.glb"),
                RequireModel("Assets/_Project/Models/Trees/oak_tree.glb"),
                RequireModel("Assets/_Project/Models/Props/lamp_classic.glb"),
                RequireModel("Assets/_Project/Models/Props/bench_park.glb"),
                RequireModel("Assets/_Project/Models/Props/fountain.glb"),
                RequireModel("Assets/_Project/Models/Props/planter_round.glb"));
            worldBuilder.GenerateWorld();
            EditorUtility.SetDirty(worldBuilder);

            var atmoGo = new GameObject("System_Atmosphere");
            atmoGo.transform.SetParent(bootGo.transform, false);
            var atmosphere = atmoGo.AddComponent<Novara.Adventure.CoastalAtmosphereController>();
            atmosphere.Initialize(sun, worldBuilder.SkyMaterial, worldBuilder.WaterMaterial,
                worldBuilder.ArchMaterial, worldBuilder.LighthouseBeacon);
            EditorUtility.SetDirty(atmosphere);

            // Load textured casual-man.glb player character (9 PBR textures, Idle/Walk/Run clips)
            var playerPrefab = RequireModel(playerModelPath);
            if (playerPrefab == null)
                playerPrefab = RequireModel("Assets/_Project/Models/Characters/player_ual1.glb");
            var sharedMatCache = new Dictionary<Material, Material>();
            var playerCtrl = CreatePreBakedPlayerAt(worldBuilder.PlayerSpawnWorld, worldBuilder.PlayerSpawnYawDeg, playerPrefab, animCtrl, sharedMatCache);

            var audioGo = new GameObject("System_Audio");
            audioGo.transform.SetParent(bootGo.transform, false);
            var audioCtrl = audioGo.AddComponent<AudioController>();
            var steps = LoadAudioClips("Assets/_Project/Audio/Footsteps/boot_", ".ogg", 6);
            audioCtrl.SetClips(null, null, null, steps);
            SetObjectArrayProperty(audioCtrl, "footstepClips", steps);

            var arabicFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf");
            if (arabicFont == null)
                Debug.LogError("[NovaraBuilder] Missing Arabic font asset: Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf");

            // Persist all generated materials AND procedural meshes as real .mat / .asset files BEFORE saving scene YAML!
            PersistAllSceneMaterials();
            PersistAllSceneMeshes();

            // Wire serialized refs on AdventureBootstrap & re-dirty worldBuilder/atmosphere so asset GUIDs persist cleanly
            var atmoSo = new SerializedObject(atmosphere);
            atmoSo.FindProperty("sunLight").objectReferenceValue = sun;
            atmoSo.FindProperty("skyMaterial").objectReferenceValue = worldBuilder.SkyMaterial;
            atmoSo.FindProperty("waterMaterial").objectReferenceValue = worldBuilder.WaterMaterial;
            atmoSo.FindProperty("archMaterial").objectReferenceValue = worldBuilder.ArchMaterial;
            atmoSo.FindProperty("lighthouseBeacon").objectReferenceValue = worldBuilder.LighthouseBeacon;
            atmoSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(atmosphere);
            EditorUtility.SetDirty(worldBuilder);

            var so = new SerializedObject(adventureBoot);
            so.FindProperty("worldBuilder").objectReferenceValue = worldBuilder;
            so.FindProperty("atmosphere").objectReferenceValue = atmosphere;
            so.FindProperty("player").objectReferenceValue = playerCtrl;
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("sunLight").objectReferenceValue = sun;
            so.FindProperty("arabicFont").objectReferenceValue = arabicFont;
            so.FindProperty("config").objectReferenceValue = cfg;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(adventureBoot);

            if (animCtrl != null)
                Debug.Log($"[NovaraBuilder] PlayerAnimator ready at {AnimControllerPath}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NovaraBuilder] Port Novara Coastal Adventure scene built and saved successfully.");
        }

        private static void PersistAllSceneMeshes()
        {
            const string meshDir = "Assets/_Project/Meshes/Generated";
            Directory.CreateDirectory(meshDir);
            var saved = new HashSet<Mesh>();
            int count = 0;

            var filters = Object.FindObjectsByType<MeshFilter>();
            for (int i = 0; i < filters.Length; i++)
            {
                var mesh = filters[i].sharedMesh;
                if (mesh == null || saved.Contains(mesh)) continue;
                string existingPath = AssetDatabase.GetAssetPath(mesh);
                if (!string.IsNullOrEmpty(existingPath))
                {
                    saved.Add(mesh);
                    continue;
                }
                string safeName = SanitizeFileName(string.IsNullOrEmpty(mesh.name) ? $"Mesh_{count}" : mesh.name);
                string path = AssetDatabase.GenerateUniqueAssetPath($"{meshDir}/{safeName}.asset");
                AssetDatabase.CreateAsset(mesh, path);
                saved.Add(mesh);
                count++;
            }
            if (count > 0)
                Debug.Log($"[NovaraBuilder] Persisted {count} generated coastal mesh asset(s) into {meshDir}.");
        }

        public static void EnsureAlwaysIncludedShaders()
        {
            var graphicsSettingsObj = GraphicsSettings.GetGraphicsSettings();
            if (graphicsSettingsObj == null) return;

            var so = new SerializedObject(graphicsSettingsObj);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null || !arr.isArray) return;

            string[] requiredShaders =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "UI/Default",
                "Sprites/Default",
                "Skybox/Panoramic",
                "Custom/CoastalSky",
                "Custom/CoastalWater",
                "Custom/CoastalTerrain",
                "Custom/StylizedArchitecture",
                "Custom/CoastalVegetation"
            };

            bool changed = false;
            foreach (string shaderName in requiredShaders)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogError($"[NovaraBuilder] Required shader not found: {shaderName}");
                    continue;
                }

                bool exists = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                    changed = true;
                }
            }

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(graphicsSettingsObj);
                AssetDatabase.SaveAssets();
                Debug.Log("[NovaraBuilder] Updated m_AlwaysIncludedShaders with URP/UI/Skybox/Coastal shaders.");
            }
        }

        private static Novara.Player.PlayerController CreatePreBakedPlayer(
            CityLayoutData layout, GameObject playerPrefab, AnimatorController animCtrl, Dictionary<Material, Material> matCache)
            => CreatePreBakedPlayerAt(new Vector3(layout.PlayerSpawn.X, layout.PlayerSpawn.Y, layout.PlayerSpawn.Z), layout.PlayerSpawnYawDeg, playerPrefab, animCtrl, matCache);

        private static Novara.Player.PlayerController CreatePreBakedPlayerAt(
            Vector3 worldPos, float yawDeg, GameObject playerPrefab, AnimatorController animCtrl, Dictionary<Material, Material> matCache, Texture2D contactShadow = null)
        {
            var go = new GameObject("Player_Novara") { tag = "Player" };
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var pc = go.AddComponent<Novara.Player.PlayerController>();

            if (playerPrefab != null)
            {
                var vis = Object.Instantiate(playerPrefab, go.transform);
                vis.name = "CharacterModel";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.80f, go.transform.position.y);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, false, matCache);
                if (playerPrefab.name.ToLowerInvariant().Contains("ual1"))
                {
                    // Crisp modern slate-navy athletic outfit tint only for fallback untextured mannequin
                    foreach (var r in vis.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            if (mats[m] == null) continue;
                            string mn = mats[m].name.ToLowerInvariant();
                            if (mn.Contains("m_main") && mats[m].HasProperty("_BaseColor"))
                                mats[m].SetColor("_BaseColor", new Color(0.14f, 0.22f, 0.34f, 1f));
                            else if (mn.Contains("m_joint") && mats[m].HasProperty("_BaseColor"))
                                mats[m].SetColor("_BaseColor", new Color(0.08f, 0.10f, 0.14f, 1f));
                            if (mats[m].HasProperty("_Smoothness"))
                                mats[m].SetFloat("_Smoothness", 0.20f);
                        }
                    }
                }
                var anim = vis.GetComponentInChildren<Animator>();
                if (anim != null && animCtrl != null)
                    anim.runtimeAnimatorController = animCtrl;
                var pcSo = new SerializedObject(pc);
                pcSo.FindProperty("visualRoot").objectReferenceValue = vis.transform;
                pcSo.FindProperty("animator").objectReferenceValue = anim;
                pcSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pc);
            }
            return pc;
        }

        private static Novara.Vehicles.VehicleController CreatePreBakedHeroVehicle(
            CityLayoutData layout, GameObject heroCarPrefab, Dictionary<Material, Material> matCache)
            => CreatePreBakedHeroVehicleAt(new Vector3(layout.HeroVehicleSpawn.X, layout.HeroVehicleSpawn.Y, layout.HeroVehicleSpawn.Z), layout.HeroVehicleYawDeg, heroCarPrefab, matCache);

        private static Novara.Vehicles.VehicleController CreatePreBakedHeroVehicleAt(
            Vector3 worldPos, float yawDeg, GameObject heroCarPrefab, Dictionary<Material, Material> matCache, Texture2D contactShadow = null)
        {
            var go = new GameObject("HeroVehicle_Roadster") { tag = "Vehicle" };
            int vLayer = LayerMask.NameToLayer("Vehicle");
            if (vLayer >= 0) go.layer = vLayer;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.88f, 1.12f, 4.30f);

            if (heroCarPrefab != null)
            {
                var vis = Object.Instantiate(heroCarPrefab, go.transform);
                vis.name = "RoadsterVisual";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.48f, go.transform.position.y - 0.02f);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, true, matCache);
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                body.transform.localScale = new Vector3(1.88f, 0.85f, 4.25f);
                body.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_HeroCar", new Color(0.10f, 0.24f, 0.44f), 0.82f, 0.72f);
                Object.DestroyImmediate(body.GetComponent<Collider>());
            }

            var vc = go.AddComponent<Novara.Vehicles.VehicleController>();
            EditorUtility.SetDirty(vc);
            return vc;
        }

        private static void PersistAllSceneMaterials()
        {
            Directory.CreateDirectory(GenMatDir);
            var saved = new HashSet<Material>();
            int count = 0;

            void SaveMat(Material mat)
            {
                if (mat == null || saved.Contains(mat)) return;
                string existingPath = AssetDatabase.GetAssetPath(mat);
                if (!string.IsNullOrEmpty(existingPath))
                {
                    saved.Add(mat);
                    return;
                }
                string safeName = SanitizeFileName(string.IsNullOrEmpty(mat.name) ? $"Mat_{count}" : mat.name);
                string path = AssetDatabase.GenerateUniqueAssetPath($"{GenMatDir}/{safeName}.mat");
                AssetDatabase.CreateAsset(mat, path);
                saved.Add(mat);
                count++;
            }

            SaveMat(RenderSettings.skybox);
            var renderers = Object.FindObjectsByType<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                    SaveMat(mats[m]);
            }
            if (count > 0)
                Debug.Log($"[NovaraBuilder] Persisted {count} generated material asset(s) into {GenMatDir}.");
        }

        private static string SanitizeFileName(string raw)
        {
            var chars = raw.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
                    chars[i] = '_';
            }
            return new string(chars);
        }

        private static void SetObjectArrayProperty(Object target, string propertyName, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propertyName);
            if (prop != null && prop.isArray && values != null)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(target);
        }

        private static GameObject RequireModel(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null) return go;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is GameObject subGo) return subGo;
            }
            Debug.LogError($"[NovaraBuilder] Failed to load GLB as GameObject: {path}");
            return null;
        }

        private static void SetupUrpAssets()
        {
            string rendererPath = $"{UrpDir}/URP_MobileRenderer.asset";
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            UniversalRenderPipelineAsset perf = CreateOrUpdateUrpAsset("URP_Performance", rendererData, QualityTier.Performance);
            UniversalRenderPipelineAsset bal = CreateOrUpdateUrpAsset("URP_Balanced", rendererData, QualityTier.Balanced);
            UniversalRenderPipelineAsset qual = CreateOrUpdateUrpAsset("URP_Quality", rendererData, QualityTier.Quality);

            GraphicsSettings.defaultRenderPipeline = perf;
            QualitySettings.SetQualityLevel(0, false); QualitySettings.renderPipeline = perf;
            QualitySettings.SetQualityLevel(1, false); QualitySettings.renderPipeline = bal;
            QualitySettings.SetQualityLevel(2, false); QualitySettings.renderPipeline = qual;
            QualitySettings.SetQualityLevel(0, true);
        }

        private static UniversalRenderPipelineAsset CreateOrUpdateUrpAsset(string name, ScriptableRendererData renderer, QualityTier tier)
        {
            string path = $"{UrpDir}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = UniversalRenderPipelineAsset.Create(renderer);
                asset.name = name;
                AssetDatabase.CreateAsset(asset, path);
            }

            QualityProfileSpec spec = LightingAndQualityProfiles.GetQualityProfile(tier);
            asset.renderScale = spec.RenderScale;
            asset.shadowDistance = spec.ShadowDistance;
            asset.shadowCascadeCount = spec.ShadowCascades;
            asset.maxAdditionalLightsCount = spec.MaxRealtimePointLights;
            asset.supportsHDR = tier != QualityTier.Performance;
            asset.msaaSampleCount = tier == QualityTier.Performance ? 1 : (tier == QualityTier.Balanced ? 2 : 4);
            asset.useSRPBatcher = true;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static NovaraConfigAsset CreateOrLoadConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<NovaraConfigAsset>(ConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<NovaraConfigAsset>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
            }
            return cfg;
        }

        private static AnimatorController CreatePlayerAnimatorController(string playerGlbPath = "Assets/_Project/Models/Characters/casual-man.glb")
        {
            var clips = new Dictionary<string, AnimationClip>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(playerGlbPath);
            foreach (var obj in all)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips[clip.name] = clip;
            }
            if (clips.Count == 0 && !playerGlbPath.EndsWith("player_ual1.glb"))
            {
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Models/Characters/player_ual1.glb"))
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                        clips[clip.name] = clip;
                }
            }
            if (clips.Count == 0) return null;

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsDriving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var loco = sm.AddState("Locomotion");
            var tree = new BlendTree { name = "LocomotionBlend", blendParameter = "Speed", blendType = BlendTreeType.Simple1D };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            if (clips.ContainsKey("Idle") || clips.ContainsKey("Walk") || clips.ContainsKey("Run"))
            {
                AddClipMotion(tree, clips, "Idle", 0.0f);
                AddClipMotion(tree, clips, "Walk", 0.35f);
                AddClipMotion(tree, clips, "Run", 0.72f);
                AddClipMotion(tree, clips, "Run", 1.0f);
            }
            else
            {
                AddClipMotion(tree, clips, "Idle_Loop", 0.0f);
                AddClipMotion(tree, clips, "Walk_Loop", 0.30f);
                AddClipMotion(tree, clips, "Jog_Fwd_Loop", 0.65f);
                AddClipMotion(tree, clips, "Sprint_Loop", 1.0f);
            }
            loco.motion = tree;
            sm.defaultState = loco;

            var jumpStart = sm.AddState("JumpStart");
            if (clips.TryGetValue("Jump_Start", out var js)) jumpStart.motion = js;
            else if (clips.TryGetValue("Run", out var jr)) jumpStart.motion = jr;
            var fallLoop = sm.AddState("Fall");
            if (clips.TryGetValue("Jump_Start", out var jl)) fallLoop.motion = jl;
            else if (clips.TryGetValue("Idle", out var fi)) fallLoop.motion = fi;
            var land = sm.AddState("Land");
            if (clips.TryGetValue("Jump_Land", out var jd)) land.motion = jd;
            else if (clips.TryGetValue("Idle", out var li)) land.motion = li;
            var driving = sm.AddState("Driving");
            if (clips.TryGetValue("Driving_Loop", out var dr)) driving.motion = dr;
            else if (clips.TryGetValue("Idle", out var di)) driving.motion = di;

            var tJump = sm.AddAnyStateTransition(jumpStart);
            tJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            tJump.duration = 0.08f;

            var tFall = jumpStart.AddTransition(fallLoop);
            tFall.hasExitTime = true; tFall.exitTime = 0.90f; tFall.duration = 0.12f;

            var tLand = fallLoop.AddTransition(land);
            tLand.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
            tLand.duration = 0.06f;

            var tRecover = land.AddTransition(loco);
            tRecover.hasExitTime = true; tRecover.exitTime = 0.7f; tRecover.duration = 0.12f;

            var tEnterDrive = loco.AddTransition(driving);
            tEnterDrive.AddCondition(AnimatorConditionMode.If, 0, "IsDriving");
            tEnterDrive.duration = 0.15f;

            var tExitDrive = driving.AddTransition(loco);
            tExitDrive.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDriving");
            tExitDrive.duration = 0.15f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static RuntimeAnimatorController[] CreatePedestrianAnimatorControllers(string[] pedPaths)
        {
            var result = new RuntimeAnimatorController[pedPaths.Length];
            for (int i = 0; i < pedPaths.Length; i++)
            {
                var clips = new Dictionary<string, AnimationClip>();
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(pedPaths[i]))
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                        clips[clip.name] = clip;
                }
                if (clips.Count == 0) continue;

                string baseName = Path.GetFileNameWithoutExtension(pedPaths[i]);
                string ctrlPath = $"Assets/_Project/Models/Characters/PedAnim_{baseName}.controller";
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);

                var sm = ctrl.layers[0].stateMachine;
                var loco = sm.AddState("PedLocomotion");
                var tree = new BlendTree { name = "PedBlend", blendParameter = "Speed", blendType = BlendTreeType.Simple1D };
                AssetDatabase.AddObjectToAsset(tree, ctrl);
                AddClipMotion(tree, clips, "Idle", 0.0f);
                AddClipMotion(tree, clips, "Walk", 1.0f);
                AddClipMotion(tree, clips, "Run", 2.0f);
                loco.motion = tree;
                sm.defaultState = loco;
                EditorUtility.SetDirty(ctrl);
                result[i] = ctrl;
            }
            return result;
        }

        private static void AddClipMotion(BlendTree tree, Dictionary<string, AnimationClip> clips, string name, float threshold)
        {
            if (clips.TryGetValue(name, out var c))
                tree.AddChild(c, threshold);
        }

        private static void AssignRoadTextures(RoadGenerator gen)
        {
            var so = new SerializedObject(gen);
            so.FindProperty("asphaltAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "color") ?? FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "diff");
            so.FindProperty("asphaltNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "nor");
            so.FindProperty("pavingAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "color") ?? FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "diff");
            so.FindProperty("pavingNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "nor");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignDistrictTextures(CityDistrictManager mgr)
        {
            var so = new SerializedObject(mgr);
            so.FindProperty("groundAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/beige_wall_001", "color") ?? FindFirstTex("Assets/_Project/Art/Textures/PBR/beige_wall_001", "diff");
            so.FindProperty("plazaAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "color") ?? FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "diff");
            so.FindProperty("grassAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/leafy_grass", "color") ?? FindFirstTex("Assets/_Project/Art/Textures/PBR/leafy_grass", "diff");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Texture2D FindFirstTex(string folder, string token)
        {
            if (!Directory.Exists(folder)) return null;
            foreach (string file in Directory.GetFiles(folder))
            {
                if ((file.EndsWith(".jpg") || file.EndsWith(".png")) && Path.GetFileName(file).ToLowerInvariant().Contains(token))
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
            }
            return null;
        }

        private static List<NovaraCitySliceBuilder.KitPrefabEntry> LoadSliceKitEntries()
        {
            // Deliberately prefer low-primitive sleek Dubai towers & clean facades (5-10 prims each instead of 25-35!)
            var map = new (string kitId, string fn)[]
            {
                ("prefab_lm_novara_spire", "tower_supertall.glb"),
                ("kit_glass_tower_a", "tower_marina_glass.glb"),
                ("kit_glass_tower_b", "tower_twisting.glb"),
                ("kit_glass_tower_c", "tower_crescent_dubai.glb"),
                ("kit_office_modern_a", "tower_marina_glass.glb"),
                ("kit_office_modern_b", "tower_crescent_dubai.glb"),
                ("kit_hotel_luxury", "tower_twisting.glb"),
                ("kit_retail_podium", "bldg_boulevard_row.glb"),
                ("kit_retail_block_a", "bldg_pastel_coast.glb"),
                ("kit_retail_block_b", "bldg_boulevard_row.glb"),
                ("kit_commercial_hub", "bldg_glass_dome.glb"),
                ("kit_mall_annex", "bldg_glass_dome.glb"),
                ("kit_gulf_apt_a", "bldg_pastel_coast.glb"),
                ("kit_gulf_apt_b", "bldg_boulevard_row.glb"),
                ("kit_gulf_villa_a", "bldg_medina_house.glb"),
                ("kit_gulf_villa_b", "bldg_medina_house.glb"),
                ("kit_local_mosque", "bldg_glass_dome.glb"),
                ("kit_luxury_mall", "luxury_mall_building.glb"),
                ("kit_mall_entrance", "mall_front_entrance.glb")
            };
            var list = new List<NovaraCitySliceBuilder.KitPrefabEntry>();
            foreach (var (kitId, fn) in map)
            {
                var go = RequireModel($"Assets/_Project/Models/Buildings/{fn}");
                if (go != null)
                    list.Add(new NovaraCitySliceBuilder.KitPrefabEntry { kitId = kitId, prefab = go });
            }
            return list;
        }

        private static List<BuildingGenerator.ArchetypePrefabEntry> LoadBuildingEntries()
        {
            var map = new (BuildingArchetype, string)[]
            {
                (BuildingArchetype.SupertallSpire, "tower_supertall.glb"),
                (BuildingArchetype.TwistingTower, "tower_twisting.glb"),
                (BuildingArchetype.CrescentTower, "tower_crescent_dubai.glb"),
                (BuildingArchetype.MarinaGlassTower, "tower_marina_glass.glb"),
                (BuildingArchetype.GlassDomeAtrium, "bldg_glass_dome.glb"),
                (BuildingArchetype.CommercialOffice, "bldg_office.glb"),
                (BuildingArchetype.BoulevardRow, "bldg_boulevard_row.glb"),
                (BuildingArchetype.SoukColonnade, "bldg_souk_lane.glb"),
                (BuildingArchetype.RiadResidence, "bldg_riad_house.glb"),
                (BuildingArchetype.MedinaVilla, "bldg_medina_house.glb"),
                (BuildingArchetype.CourtyardApartment, "bldg_courtyard_apt.glb"),
                (BuildingArchetype.CoastalPastelBlock, "bldg_pastel_coast.glb")
            };
            var list = new List<BuildingGenerator.ArchetypePrefabEntry>();
            foreach (var (arch, fn) in map)
            {
                var go = RequireModel($"Assets/_Project/Models/Buildings/{fn}");
                if (go != null)
                    list.Add(new BuildingGenerator.ArchetypePrefabEntry { archetype = arch, prefab = go });
            }
            return list;
        }

        private static List<CityDistrictManager.PropPrefabEntry> LoadPropEntries()
        {
            var map = new (PropKind, string, string)[]
            {
                (PropKind.Fountain, "Props", "fountain.glb"),
                (PropKind.BenchModern, "Props", "bench_modern.glb"),
                (PropKind.BenchPark, "Props", "bench_park.glb"),
                (PropKind.LampStreet, "Props", "lamp_street.glb"),
                (PropKind.LampClassic, "Props", "lamp_classic.glb"),
                (PropKind.TrafficLight, "Props", "traffic_light.glb"),
                (PropKind.StopSign, "Props", "stop_sign.glb"),
                (PropKind.Bollard, "Props", "bollard.glb"),
                (PropKind.BusShelter, "Props", "bus_shelter.glb"),
                (PropKind.PlanterBox, "Props", "planter_box.glb"),
                (PropKind.PlanterRound, "Props", "planter_round.glb"),
                (PropKind.TrashBin, "Props", "trash_bin.glb"),
                (PropKind.Hydrant, "Props", "hydrant.glb"),
                (PropKind.DatePalm, "Trees", "date_palm.glb"),
                (PropKind.ElmTree, "Trees", "elm_tree.glb"),
                (PropKind.OakTree, "Trees", "oak_tree.glb")
            };
            var list = new List<CityDistrictManager.PropPrefabEntry>();
            foreach (var (kind, dir, fn) in map)
            {
                var go = RequireModel($"Assets/_Project/Models/{dir}/{fn}");
                if (go != null)
                    list.Add(new CityDistrictManager.PropPrefabEntry { kind = kind, prefab = go });
            }
            return list;
        }

        private static GameObject[] LoadModels(string[] paths)
        {
            var list = new List<GameObject>();
            foreach (string p in paths)
            {
                var go = RequireModel(p);
                if (go != null) list.Add(go);
            }
            return list.ToArray();
        }

        private static AudioClip[] LoadAudioClips(string prefix, string ext, int count)
        {
            var arr = new AudioClip[count];
            for (int i = 0; i < count; i++)
                arr[i] = AssetDatabase.LoadAssetAtPath<AudioClip>($"{prefix}{i}{ext}");
            return arr;
        }
    }
}
