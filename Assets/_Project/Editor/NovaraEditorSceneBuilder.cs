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
        private const string ConfigPath = "Assets/_Project/Settings/ScriptableObjects/NovaraConfig.asset";
        private const string AnimControllerPath = "Assets/_Project/Models/Characters/PlayerAnimator.controller";

        [MenuItem("Novara/1. Setup URP & Build Vertical Slice (150x150m)")]
        public static void BuildCompleteVerticalSlice()
        {
            Directory.CreateDirectory(UrpDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            SetupUrpAssets();
            NovaraConfigAsset cfg = CreateOrLoadConfig();
            AnimatorController animCtrl = CreatePlayerAnimatorController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skybox material from Poly Haven CC0 HDR
            var hdr = AssetDatabase.LoadAssetAtPath<Texture>("Assets/_Project/Art/Skybox/sky_1k.hdr");
            if (hdr != null)
            {
                Shader skyShader = Shader.Find("Skybox/Panoramic");
                if (skyShader != null)
                {
                    var skyMat = new Material(skyShader) { name = "Mat_Novara_Sky" };
                    skyMat.SetTexture("_MainTex", hdr);
                    string skyPath = "Assets/_Project/Materials/Mat_Novara_Sky.mat";
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                    RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                }
            }

            // Main Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 240f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-22f, 3.2f, 4.5f);
            camGo.transform.LookAt(new Vector3(12f, 5f, 12f));

            // Main Directional Light
            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.1f;
            sun.color = new Color(1.0f, 0.96f, 0.89f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(54f, -38f, 0f);

            // Bootstrap root + City generators
            var bootGo = new GameObject("NovaraBootstrap");
            var bootstrap = bootGo.AddComponent<GameBootstrap>();

            var layout = new CityLayoutData();

            var roadGo = new GameObject("City_Roads");
            roadGo.transform.SetParent(bootGo.transform, false);
            var roadGen = roadGo.AddComponent<RoadGenerator>();
            AssignRoadTextures(roadGen);
            roadGen.Generate(layout);

            var bldgGo = new GameObject("City_Buildings");
            bldgGo.transform.SetParent(bootGo.transform, false);
            var bldgGen = bldgGo.AddComponent<BuildingGenerator>();
            bldgGen.SetPrefabEntries(LoadBuildingEntries());
            bldgGen.Generate(layout);

            var distGo = new GameObject("City_Districts");
            distGo.transform.SetParent(bootGo.transform, false);
            var distMgr = distGo.AddComponent<CityDistrictManager>();
            AssignDistrictTextures(distMgr);
            distMgr.SetPropEntries(LoadPropEntries());
            distMgr.Generate(layout);

            // Wire Traffic, Pedestrians, Audio
            var trafficGo = new GameObject("System_Traffic");
            trafficGo.transform.SetParent(bootGo.transform, false);
            var traffic = trafficGo.AddComponent<TrafficManager>();
            traffic.SetCarPrefabs(LoadModels(new[]
            {
                "Assets/_Project/Models/Vehicles/sedan-01.glb",
                "Assets/_Project/Models/Vehicles/suv-01.glb",
                "Assets/_Project/Models/Vehicles/taxi-01.glb",
                "Assets/_Project/Models/Vehicles/hatchback-01.glb",
                "Assets/_Project/Models/Vehicles/sports-car-01.glb"
            }));

            var pedsGo = new GameObject("System_Pedestrians");
            pedsGo.transform.SetParent(bootGo.transform, false);
            var peds = pedsGo.AddComponent<PedestrianManager>();
            peds.SetPedestrianPrefabs(LoadModels(new[]
            {
                "Assets/_Project/Models/Characters/casual-man.glb",
                "Assets/_Project/Models/Characters/casual-woman.glb",
                "Assets/_Project/Models/Characters/business-man.glb",
                "Assets/_Project/Models/Characters/business-woman.glb",
                "Assets/_Project/Models/Characters/runner-woman.glb"
            }));

            var audioGo = new GameObject("System_Audio");
            audioGo.transform.SetParent(bootGo.transform, false);
            var audioCtrl = audioGo.AddComponent<AudioController>();
            audioCtrl.SetClips(
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine/engine_start.wav"),
                LoadAudioClips("Assets/_Project/Audio/Engine/loop_", ".wav", 6),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Engine/tire_squeal.wav"),
                LoadAudioClips("Assets/_Project/Audio/Footsteps/boot_", ".ogg", 6));

            // Wire serialized refs on GameBootstrap
            var so = new SerializedObject(bootstrap);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("arabicFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/IBMPlexSansArabic-SemiBold.ttf");
            so.FindProperty("roadGenerator").objectReferenceValue = roadGen;
            so.FindProperty("buildingGenerator").objectReferenceValue = bldgGen;
            so.FindProperty("districtManager").objectReferenceValue = distMgr;
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("sunLight").objectReferenceValue = sun;
            so.FindProperty("playerCharacterPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Characters/player_ual1.glb");
            so.FindProperty("heroVehiclePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Vehicles/hero_roadster.glb");
            so.ApplyModifiedPropertiesWithoutUndo();

            if (animCtrl != null)
                Debug.Log($"[NovaraBuilder] PlayerAnimator ready at {AnimControllerPath}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NovaraBuilder] Vertical Slice 150x150m scene built and saved successfully.");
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
            so.FindProperty("asphaltAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "diff");
            so.FindProperty("asphaltNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/asphalt_02", "nor");
            so.FindProperty("pavingAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "diff");
            so.FindProperty("pavingNormal").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "nor");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignDistrictTextures(CityDistrictManager mgr)
        {
            var so = new SerializedObject(mgr);
            so.FindProperty("groundAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/beige_wall_001", "diff");
            so.FindProperty("plazaAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/hexagonal_concrete_paving", "diff");
            so.FindProperty("grassAlbedo").objectReferenceValue = FindFirstTex("Assets/_Project/Art/Textures/PBR/leafy_grass", "diff");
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
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/Buildings/{fn}");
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
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Models/{dir}/{fn}");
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
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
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
