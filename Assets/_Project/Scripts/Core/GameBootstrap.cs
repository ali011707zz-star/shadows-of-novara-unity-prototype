using System.Collections.Generic;
using UnityEngine;
using Novara.AI;
using Novara.Audio;
using Novara.City;
using Novara.Lighting;
using Novara.Performance;
using Novara.Player;
using Novara.Simulation;
using Novara.UI;
using Novara.Vehicles;

namespace Novara.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private NovaraConfigAsset config;
        [SerializeField] private Font arabicFont;

        [Header("City Subsystems (auto-created if unassigned)")]
        [SerializeField] private RoadGenerator roadGenerator;
        [SerializeField] private BuildingGenerator buildingGenerator;
        [SerializeField] private CityDistrictManager districtManager;
        [SerializeField] private CitySectorStreamer sectorStreamer;

        [Header("Actors & Cameras (auto-created if unassigned)")]
        [SerializeField] private PlayerController player;
        [SerializeField] private VehicleController heroVehicle;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light sunLight;

        [Header("Optional Prefab Overrides (assigned by NovaraEditorSceneBuilder)")]
        [SerializeField] private GameObject playerCharacterPrefab;
        [SerializeField] private GameObject heroVehiclePrefab;

        private readonly Dictionary<Material, Material> _materialCache = new Dictionary<Material, Material>();

        private InputController _input;
        private AudioController _audio;
        private ThirdPersonCameraController _footCam;
        private VehicleCamera _vehicleCam;
        private TrafficManager _traffic;
        private PedestrianManager _peds;
        private LightingManager _lighting;
        private QualitySettingsManager _quality;
        private PerformanceMonitor _perf;
        private MobileHUD _hud;
        private CityLayoutData _layout;

        public CityLayoutData Layout => _layout;
        public PlayerController Player => player;
        public VehicleController HeroVehicle => heroVehicle;

        private void Awake()
        {
            _layout = new CityLayoutData();
            QualityTier startTier = Application.platform == RuntimePlatform.Android
                ? (config != null ? config.defaultAndroidQuality : QualityTier.Performance)
                : (config != null ? config.defaultEditorQuality : QualityTier.Balanced);

            if (config != null)
            {
                GameState.SetCash(config.startingCash);
                GameState.SetWantedStars(config.demoWantedStars);
                AudioListener.volume = config.muteAudioOnStart ? 0f : config.masterVolume;
            }

            EnsureCoreObjects();
            WireSystems(startTier);
        }

        private void Update()
        {
            if (_input == null || !_input.InteractPressed || player == null || heroVehicle == null)
                return;

            if (player.IsInVehicle)
            {
                heroVehicle.PulseDoorAnimation();
                heroVehicle.SetPlayerInside(false);
                player.ExitVehicleTo(heroVehicle.ExitWorldPosition, heroVehicle.transform.eulerAngles.y);
                _vehicleCam.SetActive(false);
                _footCam.SetActive(true);
                sectorStreamer?.SetFocus(player.transform);
            }
            else
            {
                float dist = Vector3.Distance(player.transform.position, heroVehicle.transform.position);
                if (dist <= 5.2f)
                {
                    heroVehicle.PulseDoorAnimation();
                    player.EnterVehicleSeat(heroVehicle.DriverSeatAnchor);
                    heroVehicle.SetPlayerInside(true);
                    _footCam.SetActive(false);
                    _vehicleCam.SetActive(true);
                    sectorStreamer?.SetFocus(heroVehicle.transform);
                }
            }
        }

        private void EnsureCoreObjects()
        {
            _input = GetOrAdd<InputController>("System_Input");
            _audio = GetOrAdd<AudioController>("System_Audio");
            _traffic = GetOrAdd<TrafficManager>("System_Traffic");
            _peds = GetOrAdd<PedestrianManager>("System_Pedestrians");
            _lighting = GetOrAdd<LightingManager>("System_Lighting");
            _quality = GetOrAdd<QualitySettingsManager>("System_Quality");
            _perf = GetOrAdd<PerformanceMonitor>("System_PerformanceMonitor");
            _hud = GetOrAdd<MobileHUD>("System_MobileHUD");

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null)
            {
                var cGo = new GameObject("Main Camera") { tag = "MainCamera" };
                mainCamera = cGo.AddComponent<Camera>();
                cGo.AddComponent<AudioListener>();
            }
            mainCamera.nearClipPlane = 0.25f;
            mainCamera.farClipPlane = 580f;

            _footCam = mainCamera.GetComponent<ThirdPersonCameraController>() ?? mainCamera.gameObject.AddComponent<ThirdPersonCameraController>();
            _vehicleCam = mainCamera.GetComponent<VehicleCamera>() ?? mainCamera.gameObject.AddComponent<VehicleCamera>();

            if (sunLight == null)
            {
                var lights = FindObjectsByType<Light>();
                for (int i = 0; i < lights.Length; i++)
                    if (lights[i].type == LightType.Directional) { sunLight = lights[i]; break; }
            }
            if (sunLight == null)
            {
                var lGo = new GameObject("Directional Light");
                sunLight = lGo.AddComponent<Light>();
                sunLight.type = LightType.Directional;
                sunLight.shadows = LightShadows.Soft;
            }

            if (roadGenerator == null) roadGenerator = GetOrAdd<RoadGenerator>("City_Roads");
            if (buildingGenerator == null) buildingGenerator = GetOrAdd<BuildingGenerator>("City_Buildings");
            if (districtManager == null) districtManager = GetOrAdd<CityDistrictManager>("City_Districts");
            if (sectorStreamer == null) sectorStreamer = GetOrAdd<CitySectorStreamer>("City_SectorStreamer");

            // Generate city if not pre-baked by Editor script; otherwise ensure URP/Lit instancing & emissives
            if (roadGenerator.transform.childCount == 0) roadGenerator.Generate(_layout);
            if (buildingGenerator.transform.childCount == 0) buildingGenerator.Generate(_layout, _materialCache);
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(buildingGenerator.gameObject, null, Color.white, 0f, false, _materialCache);
            if (districtManager.transform.childCount == 0) districtManager.Generate(_layout, _materialCache);
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(districtManager.gameObject, null, Color.white, 0f, false, _materialCache);

            if (player == null) player = FindAnyObjectByType<PlayerController>() ?? SpawnPlayer();
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(player.gameObject, null, Color.white, 0f, false, _materialCache);

            if (heroVehicle == null) heroVehicle = FindAnyObjectByType<VehicleController>() ?? SpawnHeroVehicle();
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(heroVehicle.gameObject, null, Color.white, 0f, false, _materialCache);
        }

        private void WireSystems(QualityTier startTier)
        {
            player.Initialize(_input, mainCamera.transform, _audio, config);
            heroVehicle.Initialize(_input, _audio, config);
            _footCam.Initialize(player.transform, _input);
            _vehicleCam.Initialize(heroVehicle, _input, mainCamera);
            _footCam.SetActive(true);
            _vehicleCam.SetActive(false);

            QualityProfileSpec spec = LightingAndQualityProfiles.GetQualityProfile(startTier);
            sectorStreamer.Initialize(player.transform, spec.SectorActiveRadius, buildingGenerator, districtManager);

            // When roads are pre-baked in scene YAML, rebuild pure-math traffic routes in <1ms so AI drives all 3 loops
            IReadOnlyList<List<Vector2>> trafficRoutes = roadGenerator.SampledTrafficRoutes;
            if (trafficRoutes == null || trafficRoutes.Count == 0)
            {
                var built = RoadMeshDataBuilder.Build(_layout);
                var converted = new List<List<Vector2>>(built.SampledTrafficRoutes.Count);
                for (int r = 0; r < built.SampledTrafficRoutes.Count; r++)
                {
                    var src = built.SampledTrafficRoutes[r];
                    var dst = new List<Vector2>(src.Count);
                    for (int i = 0; i < src.Count; i++) dst.Add(new Vector2(src[i].X, src[i].Y));
                    converted.Add(dst);
                }
                trafficRoutes = converted;
            }

            _traffic.Initialize(trafficRoutes, spec.MaxTrafficCars, _materialCache);
            _peds.Initialize(spec.MaxPedestrians, _materialCache, _layout.PedestrianSidewalkRoutes);
            _lighting.Initialize(
                sunLight, mainCamera.transform,
                districtManager.StreetLampPositions,
                buildingGenerator.NightWindowMaterials,
                districtManager.LampBulbMaterials,
                heroVehicle, config);
            _quality.Initialize(_lighting, _traffic, _peds, startTier, sectorStreamer);
            _perf.Initialize(_lighting, _traffic, _peds);
            _hud.Initialize(_input, player, heroVehicle, _vehicleCam, _lighting, _quality, _perf, arabicFont, _layout);
        }

        private PlayerController SpawnPlayer()
        {
            var go = new GameObject("Player_Novara") { tag = "Player" };
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;
            go.transform.position = new Vector3(_layout.PlayerSpawn.X, _layout.PlayerSpawn.Y, _layout.PlayerSpawn.Z);
            go.transform.rotation = Quaternion.Euler(0f, _layout.PlayerSpawnYawDeg, 0f);
            var pc = go.AddComponent<PlayerController>();

            if (playerCharacterPrefab != null)
            {
                var vis = Instantiate(playerCharacterPrefab, go.transform);
                vis.name = "CharacterModel";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.80f, go.transform.position.y);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, false, _materialCache);
                AssetGroundingUtility.ApplyStyledPlayerOutfit(vis);
                pc.BindVisual(vis.transform, vis.GetComponentInChildren<Animator>());
            }
            else
            {
                Debug.LogError("[GameBootstrap] playerCharacterPrefab is null — rebuild scene via NovaraEditorSceneBuilder.BuildCompleteVerticalSlice().");
            }
            return pc;
        }

        private VehicleController SpawnHeroVehicle()
        {
            var go = new GameObject("HeroVehicle_Roadster") { tag = "Vehicle" };
            int vLayer = LayerMask.NameToLayer("Vehicle");
            if (vLayer >= 0) go.layer = vLayer;
            go.transform.position = new Vector3(_layout.HeroVehicleSpawn.X, _layout.HeroVehicleSpawn.Y, _layout.HeroVehicleSpawn.Z);
            go.transform.rotation = Quaternion.Euler(0f, _layout.HeroVehicleYawDeg, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 0f);
            col.size = new Vector3(1.88f, 1.12f, 4.30f);

            if (heroVehiclePrefab != null)
            {
                var vis = Instantiate(heroVehiclePrefab, go.transform);
                vis.name = "RoadsterVisual";
                AssetGroundingUtility.FitHeightAndGround(vis, 1.48f, go.transform.position.y - 0.02f);
                AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(vis, null, Color.white, 0f, true, _materialCache);
                AssetGroundingUtility.EnhanceHeroVehicleMaterials(vis);
            }
            else
            {
                Debug.LogError("[GameBootstrap] heroVehiclePrefab is null — using fallback chassis.");
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                body.transform.localScale = new Vector3(1.88f, 0.85f, 4.25f);
                body.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_HeroCar", new Color(0.10f, 0.24f, 0.44f), 0.86f, 0.75f);
                Destroy(body.GetComponent<Collider>());
            }

            return go.AddComponent<VehicleController>();
        }

        private T GetOrAdd<T>(string childName) where T : Component
        {
            T existing = GetComponentInChildren<T>();
            if (existing != null) return existing;
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
