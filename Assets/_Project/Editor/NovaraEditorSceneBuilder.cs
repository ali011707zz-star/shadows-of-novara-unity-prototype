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
        private const string PostProcessProfilePath = "Assets/_Project/Settings/URP/Novara_PostProcessProfile.asset";

        [MenuItem("Novara/1. Setup URP & Build Modular City (1.2x1.2 km)")]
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
            AnimatorController animCtrl = CreatePlayerAnimatorController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skybox material from Poly Haven CC0 HDR
            var hdr = AssetDatabase.LoadAssetAtPath<Texture>("Assets/_Project/Art/Skybox/sky_1k.hdr");
            if (hdr != null)
            {
                string skyPath = "Assets/_Project/Materials/Mat_Novara_Sky.mat";
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null)
                {
                    Shader skyShader = Shader.Find("Skybox/Panoramic");
                    if (skyShader != null)
                    {
                        skyMat = new Material(skyShader) { name = "Mat_Novara_Sky" };
                        AssetDatabase.CreateAsset(skyMat, skyPath);
                    }
                }
                if (skyMat != null)
                {
                    skyMat.SetTexture("_MainTex", hdr);
                    EditorUtility.SetDirty(skyMat);
                    RenderSettings.skybox = skyMat;
                }
            }
            else
            {
                Debug.LogError("[NovaraBuilder] Missing skybox HDR at Assets/_Project/Art/Skybox/sky_1k.hdr");
            }

            // Main Camera with URP Post-Processing enabled and 580m skyline clip plane
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 580f;
            cam.fieldOfView = 58f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.transform.position = new Vector3(-28f, 4.2f, 6f);
            camGo.transform.LookAt(new Vector3(45f, 18f, 45f));

            // Main Directional Light tuned to crisp Golden Afternoon (38° pitch, zero overexposure)
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.68f;
            sun.color = new Color(1.0f, 0.93f, 0.80f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(38f, -42f, 0f);

            // Global Skybox Reflection Probe + URP ACES Post-Processing Volume
            SetupGlobalReflectionProbe();
            SetupGlobalPostProcessing();

            // Bootstrap root + shared GLB->URP material cache
            var bootGo = new GameObject("NovaraBootstrap");
            var bootstrap = bootGo.AddComponent<GameBootstrap>();
            var layout = new CityLayoutData();
            var sharedMatCache = new Dictionary<Material, Material>();

            var roadGo = new GameObject("City_Roads");
            roadGo.transform.SetParent(bootGo.transform, false);
            var roadGen = roadGo.AddComponent<RoadGenerator>();
            AssignRoadTextures(roadGen);
            roadGen.Generate(layout);
            EditorUtility.SetDirty(roadGen);

            var bldgGo = new GameObject("City_Buildings");
            bldgGo.transform.SetParent(bootGo.transform, false);
            var bldgGen = bldgGo.AddComponent<BuildingGenerator>();
            bldgGen.SetPrefabEntries(LoadBuildingEntries());
            bldgGen.Generate(layout, sharedMatCache);
            EditorUtility.SetDirty(bldgGen);

            var distGo = new GameObject("City_Districts");
            distGo.transform.SetParent(bootGo.transform, false);
            var distMgr = distGo.AddComponent<CityDistrictManager>();
            AssignDistrictTextures(distMgr);
            distMgr.SetPropEntries(LoadPropEntries());
            distMgr.Generate(layout, sharedMatCache);
            EditorUtility.SetDirty(distMgr);

            var streamerGo = new GameObject("City_SectorStreamer");
            streamerGo.transform.SetParent(bootGo.transform, false);
            var sectorStreamer = streamerGo.AddComponent<CitySectorStreamer>();
            EditorUtility.SetDirty(sectorStreamer);

            // Load actor prefabs with explicit logging and 3D sports-car fallback
            var playerPrefab = RequireModel("Assets/_Project/Models/Characters/player_ual1.glb");
            var heroCarPrefab = RequireModel("Assets/_Project/Models/Vehicles/hero_roadster.glb");
            if (heroCarPrefab == null)
            {
                Debug.LogError("[NovaraBuilder] Falling back from hero_roadster.glb to sports-car-01.glb for HeroVehicle_Roadster.");
                heroCarPrefab = RequireModel("Assets/_Project/Models/Vehicles/sports-car-01.glb");
            }

            // Pre-instantiate Player & Hero Vehicle directly inside the scene with styled URP/Lit materials
            var playerCtrl = CreatePreBakedPlayer(layout, playerPrefab, animCtrl, sharedMatCache);
            var heroVehicleCtrl = CreatePreBakedHeroVehicle(layout, heroCarPrefab, sharedMatCache);

            // Wire Traffic, Pedestrians, Audio via SerializedObject so arrays persist reliably in scene YAML
            var trafficGo = new GameObject("System_Traffic");
            trafficGo.transform.SetParent(bootGo.transform, false);
            var traffic = trafficGo.AddComponent<TrafficManager>();
            var trafficCars = LoadModels(new[]
            {
                "Assets/_Project/Models/Vehicles/sedan-01.glb",
                "Assets/_Project/Models/Vehicles/suv-01.glb",
                "Assets/_Project/Models/Vehicles/taxi-01.glb",
                "Assets/_Project/Models/Vehicles/hatchback-01.glb",
                "Assets/_Project/Models/Vehicles/sports-car-01.glb"
            });
            traffic.SetCarPrefabs(trafficCars);
            SetObjectArrayProperty(traffic, "trafficCarPrefabs", trafficCars);

            var pedsGo = new GameObject("System_Pedestrians");
            pedsGo.transform.SetParent(bootGo.transform, false);
            var peds = pedsGo.AddComponent<PedestrianManager>();
            var pedModels = LoadModels(new[]
            {
                "Assets/_Project/Models/Characters/casual-man.glb",
                "Assets/_Project/Models/Characters/casual-woman.glb",
                "Assets/_Project/Models/Characters/business-man.glb",
                "Assets/_Project/Models/Characters/business-woman.glb",
                "Assets/_Project/Models/Characters/runner-woman.glb"
            });
            peds.SetPedestrianPrefabs(pedModels);
            SetObjectArrayProperty(peds, "pedestrianPrefabs", pedModels);

            var audioGo = new GameObject("System_Audio");
            audioGo.transform.SetParent(bootGo.transform, false);
            var audioCtrl = audioGo.AddComponent<AudioController>();
            var engStart = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine/engine_start.wav");
            var engLoops = LoadAudioClips("Assets/_Project/Audio/Engine/loop_", ".wav", 6);
            var squeal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine/tire_squeal.wav");
            var steps = LoadAudioClips("Assets/_Project/Audio/Footsteps/boot_", ".ogg", 6);
            audioCtrl.SetClips(engStart, engLoops, squeal, steps);
            var audioSo = new SerializedObject(audioCtrl);
            audioSo.FindProperty("engineStartClip").objectReferenceValue = engStart;
            audioSo.FindProperty("tireSquealClip").objectReferenceValue = squeal;
            audioSo.ApplyModifiedPropertiesWithoutUndo();
            SetObjectArrayProperty(audioCtrl, "engineLoopClips", engLoops);
            SetObjectArrayProperty(audioCtrl, "footstepClips", steps);

            var arabicFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf");
            if (arabicFont == null)
                Debug.LogError("[NovaraBuilder] Missing Arabic font asset: Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf");

            // Wire serialized refs on GameBootstrap
            var so = new SerializedObject(bootstrap);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("arabicFont").objectReferenceValue = arabicFont;
            so.FindProperty("roadGenerator").objectReferenceValue = roadGen;
            so.FindProperty("buildingGenerator").objectReferenceValue = bldgGen;
            so.FindProperty("districtManager").objectReferenceValue = distMgr;
            so.FindProperty("sectorStreamer").objectReferenceValue = sectorStreamer;
            so.FindProperty("player").objectReferenceValue = playerCtrl;
            so.FindProperty("heroVehicle").objectReferenceValue = heroVehicleCtrl;
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("sunLight").objectReferenceValue = sun;
            so.FindProperty("playerCharacterPrefab").objectReferenceValue = playerPrefab;
            so.FindProperty("heroVehiclePrefab").objectReferenceValue = heroCarPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);

            // Persist all generated/converted URP/Lit materials as real .mat assets so Android bundles shaders & textures
            PersistAllSceneMaterials();

            if (animCtrl != null)
                Debug.Log($"[NovaraBuilder] PlayerAnimator ready at {AnimControllerPath}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[NovaraBuilder] Modular City 1.2x1.2 km ({layout.Buildings.Count} buildings, {layout.Roads.Count} roads) built and saved successfully.");
        }

        private static void SetupGlobalReflectionProbe()
        {
            var probeGo = new GameObject("NovaraReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 48f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(1600f, 420f, 1600f);
            probe.intensity = 0.88f;
            probe.resolution = 256;
            probe.boxProjection = false;
        }

        private static void SetupGlobalPostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProcessProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tone))
            {
                tone = profile.Add<Tonemapping>(true);
                AssetDatabase.AddObjectToAsset(tone, profile);
            }
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet(out ColorAdjustments colorAdj))
            {
                colorAdj = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(colorAdj, profile);
            }
            colorAdj.active = true;
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.06f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 10f;

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.15f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.28f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.62f;

            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("GlobalPostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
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
                "Skybox/Panoramic"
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
                Debug.Log("[NovaraBuilder] Updated m_AlwaysIncludedShaders with URP/UI/Skybox shaders.");
            }
        }

        private static Novara.Player.PlayerController CreatePreBakedPlayer(
            CityLayoutData layout, GameObject playerPrefab, AnimatorController animCtrl, Dictionary<Material, Material> matCache)
        {
            var go = new GameObject("Player_Novara") { tag = "Player" };
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;
            go.transform.position = new Vector3(layout.PlayerSpawn.X, layout.PlayerSpawn.Y, layout.PlayerSpawn.Z);
            go.transform.rotation = Quaternion.Euler(0f, layout.PlayerSpawnYawDeg, 0f);
            var pc = go.AddComponent<Novara.Player.PlayerController>();

            if (playerPrefab != null)
            {
                var vis = Object.Instantiate(playerPrefab, go.transform);
                vis.name = "CharacterModel";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.80f, go.transform.position.y);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, false, matCache);
                AssetGroundingUtility.ApplyStyledPlayerOutfit(vis);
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
        {
            var go = new GameObject("HeroVehicle_Roadster") { tag = "Vehicle" };
            int vLayer = LayerMask.NameToLayer("Vehicle");
            if (vLayer >= 0) go.layer = vLayer;
            go.transform.position = new Vector3(layout.HeroVehicleSpawn.X, layout.HeroVehicleSpawn.Y, layout.HeroVehicleSpawn.Z);
            go.transform.rotation = Quaternion.Euler(0f, layout.HeroVehicleYawDeg, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.88f, 1.12f, 4.30f);

            if (heroCarPrefab != null)
            {
                var vis = Object.Instantiate(heroCarPrefab, go.transform);
                vis.name = "RoadsterVisual";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.48f, go.transform.position.y - 0.02f);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, true, matCache);
                AssetGroundingUtility.EnhanceHeroVehicleMaterials(vis);
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                body.transform.localScale = new Vector3(1.88f, 0.85f, 4.25f);
                body.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_HeroCar", new Color(0.10f, 0.24f, 0.44f), 0.86f, 0.75f);
                Object.DestroyImmediate(body.GetComponent<Collider>());
            }

            var vc = go.AddComponent<Novara.Vehicles.VehicleController>();
            EditorUtility.SetDirty(vc);
            return vc;
        }

        private static void PersistAllSceneMaterials()
        {
            var saved = new HashSet<Material>();
            var renderers = Object.FindObjectsByType<Renderer>();
            int count = 0;
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] mats = renderers[r].sharedMaterials;
                if (mats == null) continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    if (mat == null || saved.Contains(mat)) continue;
                    string existingPath = AssetDatabase.GetAssetPath(mat);
                    if (!string.IsNullOrEmpty(existingPath))
                    {
                        saved.Add(mat);
                        continue;
                    }
                    string safeName = SanitizeFileName(string.IsNullOrEmpty(mat.name) ? $"Mat_{count}" : mat.name);
                    string path = AssetDatabase.GenerateUniqueAssetPath($"{GenMatDir}/{safeName}.mat");
                    AssetDatabase.CreateAsset(mat, path);
                    saved.Add(mat);
                    count++;
                }
            }
            if (count > 0)
                Debug.Log($"[NovaraBuilder] Persisted {count} generated URP/Lit material asset(s) into {GenMatDir}.");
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
            asset.supportsHDR = true;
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
            else if (cfg.maxMotorTorqueNm < 1200f)
            {
                cfg.vehicleMassKg = 1440f;
                cfg.maxMotorTorqueNm = 2100f;
                cfg.maxBrakeTorqueNm = 3600f;
                cfg.maxSpeedKmh = 165f;
                cfg.antiRollStiffness = 6200f;
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        private static AnimatorController CreatePlayerAnimatorController()
        {
            var clips = new Dictionary<string, AnimationClip>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Models/Characters/player_ual1.glb");
            foreach (var obj in all)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips[clip.name] = clip;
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
            AddClipMotion(tree, clips, "Idle_Loop", 0.0f);
            AddClipMotion(tree, clips, "Walk_Loop", 0.30f);
            AddClipMotion(tree, clips, "Jog_Fwd_Loop", 0.65f);
            AddClipMotion(tree, clips, "Sprint_Loop", 1.0f);
            loco.motion = tree;
            sm.defaultState = loco;

            var jumpStart = sm.AddState("JumpStart");
            if (clips.TryGetValue("Jump_Start", out var js)) jumpStart.motion = js;
            var fallLoop = sm.AddState("Fall");
            if (clips.TryGetValue("Jump_Loop", out var jl)) fallLoop.motion = jl;
            var land = sm.AddState("Land");
            if (clips.TryGetValue("Jump_Land", out var jd)) land.motion = jd;
            var driving = sm.AddState("Driving");
            if (clips.TryGetValue("Driving_Loop", out var dr)) driving.motion = dr;

            var tJump = sm.AddAnyStateTransition(jumpStart);
            tJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            tJump.duration = 0.08f;

            var tFall = jumpStart.AddTransition(fallLoop);
            tFall.hasExitTime = true; tFall.exitTime = 0.8f; tFall.duration = 0.1f;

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

        private static void AddClipMotion(BlendTree tree, Dictionary<string, AnimationClip> clips, string name, float threshold)
        {
            if (clips.TryGetValue(name, out var c))
                tree.AddChild(c, threshold);
        }

        private static void AssignRoadTextures(RoadGenerator gen)
        {
            var so = new SerializedObject(gen);
            so.FindProperty("asphaltAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "color", "diff", "albedo");
            so.FindProperty("asphaltNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "normal", "nor");
            so.FindProperty("pavingAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "color", "diff", "albedo");
            so.FindProperty("pavingNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "normal", "nor");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignDistrictTextures(CityDistrictManager mgr)
        {
            var so = new SerializedObject(mgr);
            so.FindProperty("groundAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/beige_wall_001", "color", "diff", "albedo");
            so.FindProperty("groundNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/beige_wall_001", "normal", "nor");
            so.FindProperty("plazaAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "color", "diff", "albedo");
            so.FindProperty("plazaNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "normal", "nor");
            so.FindProperty("grassAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/leafy_grass", "color", "diff", "albedo");
            so.FindProperty("grassNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/leafy_grass", "normal", "nor");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Texture2D FindFirstTex(string folder, params string[] tokens)
        {
            if (!Directory.Exists(folder)) return null;
            string[] files = Directory.GetFiles(folder);
            for (int t = 0; t < tokens.Length; t++)
            {
                string tok = tokens[t];
                for (int i = 0; i < files.Length; i++)
                {
                    string file = files[i];
                    if ((file.EndsWith(".jpg") || file.EndsWith(".png")) && Path.GetFileName(file).ToLowerInvariant().Contains(tok))
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
                }
            }
            Debug.LogWarning($"[NovaraBuilder] Texture not found in {folder} matching [{string.Join(",", tokens)}]");
            return null;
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
