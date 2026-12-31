using System.Collections;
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
        [SerializeField] private NovaraCitySliceBuilder citySlice500m;
        [SerializeField] private RoadGenerator roadGenerator;
        [SerializeField] private BuildingGenerator buildingGenerator;
        [SerializeField] private CityDistrictManager districtManager;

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
        private VehicleController _activeVehicle;
        private bool _isTransitioning;
        private bool _initialized;
        private float _streamTick;
        private readonly List<string> _startupErrors = new List<string>();

        public CityLayoutData Layout => _layout;
        public PlayerController Player => player;
        public VehicleController HeroVehicle => _activeVehicle != null ? _activeVehicle : heroVehicle;
        public bool IsSlice500mActive => citySlice500m != null;

        private void Start()
        {
            if (_initialized) return;
            _initialized = true;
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

            TryInit("CoreObjects", EnsureCoreObjects);
            WireSystems(startTier);
        }

        private void TryInit(string label, System.Action step)
        {
            try
            {
                step?.Invoke();
            }
            catch (System.Exception ex)
            {
                string msg = $"{label}: {ex.GetType().Name} - {ex.Message}";
                _startupErrors.Add(msg);
                Debug.LogError($"[GameBootstrap] Startup step failed ({msg})\n{ex}");
            }
        }

        private void Update()
        {
            if (citySlice500m != null && mainCamera != null)
            {
                _streamTick -= Time.unscaledDeltaTime;
                if (_streamTick <= 0f)
                {
                    _streamTick = 0.5f;
                    citySlice500m.UpdateChunkStreaming(mainCamera.transform.position, 620f);
                }
            }

            if (player == null || _isTransitioning) return;

            if (player.IsInVehicle)
            {
                _hud?.SetInteractPrompt(true, true);
                if (_input != null && _input.InteractPressed && _activeVehicle != null)
                    StartCoroutine(ExitVehicleRoutine(_activeVehicle));
            }
            else
            {
                VehicleController nearest = VehicleController.FindNearest(player.transform.position, 5.5f);
                _hud?.SetInteractPrompt(nearest != null, false);
                if (_input != null && _input.InteractPressed && nearest != null)
                    StartCoroutine(EnterVehicleRoutine(nearest));
            }
        }

        private IEnumerator EnterVehicleRoutine(VehicleController car)
        {
            _isTransitioning = true;
            _hud?.SetInteractPrompt(false, false);

            car.SetDormant(false);
            player.SetTransitionLock(true);

            // Phase 1 (~0.38s): swing driver door outward while walking smoothly to door entry spot
            car.SetDoorOpen(1f);
            Vector3 p0 = player.transform.position;
            Quaternion r0 = player.transform.rotation;
            Vector3 doorPos = car.DoorEntryWorldPosition;
            doorPos.y = p0.y;
            Quaternion doorRot = Quaternion.LookRotation(car.transform.right, Vector3.up);
            player.SetAnimLocomotion(0.32f, false);
            for (float t = 0f; t < 0.38f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.38f);
                k = k * k * (3f - 2f * k);
                player.transform.position = Vector3.Lerp(p0, doorPos, k);
                player.transform.rotation = Quaternion.Slerp(r0, doorRot, k);
                yield return null;
            }

            // Phase 2 (~0.32s): smoothly lower into driver seat & hand off camera to active car
            Vector3 seatTarget = car.DriverSeatAnchor != null
                ? car.DriverSeatAnchor.position + car.transform.up * -0.78f + car.transform.forward * -0.05f
                : car.transform.position + car.transform.up * -0.45f;
            Quaternion seatRot = car.transform.rotation;
            _activeVehicle = car;
            _hud?.SetActiveVehicle(car);
            _peds?.SetYieldVehicle(car.transform);
            if (_vehicleCam != null)
            {
                _vehicleCam.Initialize(car, _input, mainCamera);
                _footCam?.SetActive(false);
                _vehicleCam.SetActive(true);
            }
            player.SetAnimLocomotion(0f, true);
            for (float t = 0f; t < 0.32f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.32f);
                k = k * k * (3f - 2f * k);
                player.transform.position = Vector3.Lerp(doorPos, seatTarget, k);
                player.transform.rotation = Quaternion.Slerp(doorRot, seatRot, k);
                yield return null;
            }

            // Phase 3 (~0.25s): parent inside seat, start engine, close driver door cleanly
            player.EnterVehicleSeat(car.DriverSeatAnchor);
            car.SetPlayerInside(true);
            car.SetDoorOpen(0f);
            yield return new WaitForSeconds(0.25f);
            _isTransitioning = false;
        }

        private IEnumerator ExitVehicleRoutine(VehicleController car)
        {
            _isTransitioning = true;
            _hud?.SetInteractPrompt(false, true);

            // Phase 1 (~0.22s): stop engine, apply brake, swing driver door open
            car.SetPlayerInside(false);
            car.SetDoorOpen(1f);
            yield return new WaitForSeconds(0.22f);

            // Phase 2 (~0.35s): detach & step smoothly out to clear left curb spot + return foot camera
            Vector3 startPos = car.DriverSeatAnchor != null
                ? car.DriverSeatAnchor.position + car.transform.up * -0.78f + car.transform.forward * -0.05f
                : car.transform.position;
            Vector3 exitPos = car.ExitWorldPosition;
            player.ExitVehicleTo(startPos, car.transform.eulerAngles.y);
            player.SetTransitionLock(true);
            player.SetAnimLocomotion(0.28f, false);
            _vehicleCam?.SetActive(false);
            _footCam?.SetActive(true);
            Quaternion r0 = player.transform.rotation;
            Quaternion exitRot = Quaternion.LookRotation(-car.transform.right, Vector3.up);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.35f);
                k = k * k * (3f - 2f * k);
                player.transform.position = Vector3.Lerp(startPos, exitPos, k);
                player.transform.rotation = Quaternion.Slerp(r0, exitRot, k);
                yield return null;
            }
            player.transform.position = exitPos;

            // Phase 3 (~0.28s): close driver door & return full control on foot
            car.SetDoorOpen(0f);
            player.SetAnimLocomotion(0f, false);
            player.SetTransitionLock(false);
            yield return new WaitForSeconds(0.28f);
            _isTransitioning = false;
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
            mainCamera.nearClipPlane = 0.2f;
            mainCamera.farClipPlane = citySlice500m != null ? 1100f : 240f;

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

            if (citySlice500m == null)
                citySlice500m = GetComponentInChildren<NovaraCitySliceBuilder>();

            if (citySlice500m != null)
            {
                if (citySlice500m.transform.childCount == 0)
                    citySlice500m.GenerateSlice500m(_materialCache);
            }
            else
            {
                if (roadGenerator == null) roadGenerator = GetOrAdd<RoadGenerator>("City_Roads");
                if (buildingGenerator == null) buildingGenerator = GetOrAdd<BuildingGenerator>("City_Buildings");
                if (districtManager == null) districtManager = GetOrAdd<CityDistrictManager>("City_Districts");

                if (roadGenerator.transform.childCount == 0) roadGenerator.Generate(_layout);
                if (buildingGenerator.transform.childCount == 0) buildingGenerator.Generate(_layout, _materialCache);
                else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(buildingGenerator.gameObject, null, Color.white, 0f, false, _materialCache);
                if (districtManager.transform.childCount == 0) districtManager.Generate(_layout, _materialCache);
                else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(districtManager.gameObject, null, Color.white, 0f, false, _materialCache);
            }

            if (player == null) player = FindAnyObjectByType<PlayerController>() ?? SpawnPlayer();
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(player.gameObject, null, Color.white, 0f, false, _materialCache);

            if (heroVehicle == null) heroVehicle = FindAnyObjectByType<VehicleController>() ?? SpawnHeroVehicle();
            else AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(heroVehicle.gameObject, null, Color.white, 0f, false, _materialCache);
        }

        private void WireSystems(QualityTier startTier)
        {
            TryInit("Player", () => { if (player != null) player.Initialize(_input, mainCamera != null ? mainCamera.transform : null, _audio, config); });
            TryInit("Vehicles", () =>
            {
                _activeVehicle = heroVehicle;
                if (heroVehicle != null)
                {
                    heroVehicle.Initialize(_input, _audio, config);
                    heroVehicle.SetDormant(true);
                }
                for (int i = 0; i < VehicleController.AllDrivable.Count; i++)
                {
                    VehicleController vc = VehicleController.AllDrivable[i];
                    if (vc == null || vc == heroVehicle) continue;
                    vc.Initialize(_input, _audio, config);
                    vc.SetDormant(true);
                }
            });

            TryInit("FootCamera", () =>
            {
                if (_footCam != null && player != null)
                {
                    _footCam.Initialize(player.transform, _input);
                    _footCam.SetActive(true);
                }
            });
            TryInit("VehicleCamera", () =>
            {
                if (_vehicleCam != null && heroVehicle != null)
                {
                    _vehicleCam.Initialize(heroVehicle, _input, mainCamera);
                    _vehicleCam.SetActive(false);
                }
            });

            QualityProfileSpec spec = LightingAndQualityProfiles.GetQualityProfile(startTier);
            if (citySlice500m != null)
            {
                TryInit("Traffic500m", () =>
                {
                    if (_traffic != null)
                        _traffic.Initialize(citySlice500m.TrafficLoopWaypoints, spec.MaxTrafficCars, _materialCache,
                            roadSurfaceY: 2.52f, alreadyLaneOffset: true, singleSignalPos: new Vector2(18f, 100f));
                });
                TryInit("Pedestrians500m", () =>
                {
                    if (_peds != null)
                    {
                        Vec2[][] sliceRoutes =
                        {
                            new[] { new Vec2(-68f, 20f), new Vec2(-22f, 20f), new Vec2(-22f, 68f), new Vec2(-68f, 68f) },
                            new[] { new Vec2(-90f, -5f), new Vec2(4f, -5f), new Vec2(4f, -2f), new Vec2(-90f, -2f) },
                            new[] { new Vec2(332f, 134f), new Vec2(380f, 134f), new Vec2(380f, 210f), new Vec2(332f, 210f) }
                        };
                        _peds.Initialize(spec.MaxPedestrians, _materialCache, sidewalkSurfaceY: 2.65f, customRoutes: sliceRoutes);
                        if (heroVehicle != null) _peds.SetYieldVehicle(heroVehicle.transform);
                    }
                });
                TryInit("Lighting500m", () =>
                {
                    if (_lighting != null && mainCamera != null)
                        _lighting.Initialize(sunLight, mainCamera.transform,
                            citySlice500m.StreetLampPositions,
                            citySlice500m.NightWindowMaterials,
                            citySlice500m.LampBulbMaterials,
                            heroVehicle, config);
                });
            }
            else
            {
                TryInit("Traffic", () => { if (_traffic != null && roadGenerator != null) _traffic.Initialize(roadGenerator.SampledLoopCenterline, spec.MaxTrafficCars, _materialCache); });
                TryInit("Pedestrians", () => { if (_peds != null) _peds.Initialize(spec.MaxPedestrians, _materialCache); });
                TryInit("Lighting", () =>
                {
                    if (_lighting != null && mainCamera != null)
                        _lighting.Initialize(
                            sunLight, mainCamera.transform,
                            districtManager != null ? districtManager.StreetLampPositions : null,
                            buildingGenerator != null ? buildingGenerator.NightWindowMaterials : null,
                            districtManager != null ? districtManager.LampBulbMaterials : null,
                            heroVehicle, config);
                });
            }

            TryInit("Quality", () => { if (_quality != null) _quality.Initialize(_lighting, _traffic, _peds, startTier); });
            TryInit("PerfMonitor", () => { if (_perf != null) _perf.Initialize(_lighting, _traffic, _peds); });

            string errorSummary = _startupErrors.Count > 0 ? string.Join("\n", _startupErrors) : null;
            if (_hud != null)
            {
                _hud.ConfigureMinimapMode(citySlice500m != null);
                _hud.Initialize(_input, player, heroVehicle, _vehicleCam, _lighting, _quality, _perf, arabicFont, errorSummary);
            }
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
            }
            else
            {
                Debug.LogError("[GameBootstrap] heroVehiclePrefab is null — using fallback chassis.");
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
                body.transform.localScale = new Vector3(1.88f, 0.85f, 4.25f);
                body.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                    "Mat_HeroCar", new Color(0.10f, 0.24f, 0.44f), 0.82f, 0.72f);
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
