using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;
using Novara.Vehicles;

namespace Novara.Lighting
{
    public sealed class LightingManager : MonoBehaviour
    {
        [SerializeField] private Light sunLight;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private bool autoCycle;
        [SerializeField] private float hoursPerRealMinute = 0.25f;

        private readonly List<Transform> _lampAnchors = new List<Transform>();
        private readonly List<Material> _windowMaterials = new List<Material>();
        private readonly List<Material> _bulbMaterials = new List<Material>();
        private readonly List<Light> _pooledPointLights = new List<Light>();
        private VehicleController _heroVehicle;
        private float _hourOfDay = 12.5f;
        private int _maxActivePointLights = 2;
        private float _poolRefreshTimer;

        public float HourOfDay => _hourOfDay;
        public int ActiveRealtimePointLights { get; private set; }

        public void Initialize(Light mainSun, Transform cam, IReadOnlyList<Transform> lampAnchors,
            IReadOnlyList<Material> windowMats, IReadOnlyList<Material> bulbMats,
            VehicleController heroVehicle, NovaraConfigAsset cfg)
        {
            sunLight = mainSun;
            cameraTransform = cam;
            _heroVehicle = heroVehicle;
            _lampAnchors.Clear();
            if (lampAnchors != null) _lampAnchors.AddRange(lampAnchors);
            _windowMaterials.Clear();
            if (windowMats != null) _windowMaterials.AddRange(windowMats);
            _bulbMaterials.Clear();
            if (bulbMats != null) _bulbMaterials.AddRange(bulbMats);

            if (cfg != null)
            {
                autoCycle = cfg.autoCycleTimeOfDay;
                hoursPerRealMinute = cfg.hoursPerRealMinute;
                _hourOfDay = LightingAndQualityProfiles.PresetToHour(cfg.initialTimeOfDay);
            }

            CreatePointLightPool(6); // Hard ceiling matching Quality tier
            ApplyLightingImmediate();
        }

        public void SetMaxRealtimeLights(int count)
        {
            _maxActivePointLights = Mathf.Clamp(count, 0, _pooledPointLights.Count);
            UpdateStreetLightPool();
        }

        public void SetTimePreset(TimeOfDayPreset preset)
        {
            _hourOfDay = LightingAndQualityProfiles.PresetToHour(preset);
            GameState.SetTimePreset(preset);
            ApplyLightingImmediate();
        }

        public void SetHour(float hour)
        {
            _hourOfDay = ((hour % 24f) + 24f) % 24f;
            ApplyLightingImmediate();
        }

        private void CreatePointLightPool(int size)
        {
            for (int i = 0; i < _pooledPointLights.Count; i++)
            {
                if (_pooledPointLights[i] != null)
                {
                    if (Application.isPlaying) Destroy(_pooledPointLights[i].gameObject);
                    else DestroyImmediate(_pooledPointLights[i].gameObject);
                }
            }
            _pooledPointLights.Clear();

            for (int i = 0; i < size; i++)
            {
                var go = new GameObject($"PooledStreetLight_{i}");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.85f, 0.62f);
                l.range = 19f;
                l.intensity = 2.8f;
                l.shadows = LightShadows.None; // Shadowless for Mali-G57 MC2
                l.enabled = false;
                _pooledPointLights.Add(l);
            }
        }

        private void Update()
        {
            if (autoCycle)
            {
                _hourOfDay = (_hourOfDay + (Time.deltaTime / 60f) * hoursPerRealMinute) % 24f;
                ApplyLightingImmediate();
            }

            _poolRefreshTimer -= Time.deltaTime;
            if (_poolRefreshTimer <= 0f)
            {
                _poolRefreshTimer = 0.25f; // Update closest lamps 4x/sec instead of every frame
                UpdateStreetLightPool();
            }
        }

        private void ApplyLightingImmediate()
        {
            LightingState s = LightingAndQualityProfiles.EvaluateLighting(_hourOfDay);

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(s.SunPitchDeg, s.SunYawDeg, 0f);
                sunLight.color = new Color(s.SunColor.R, s.SunColor.G, s.SunColor.B);
                sunLight.intensity = s.SunIntensity;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(s.AmbientSky.R, s.AmbientSky.G, s.AmbientSky.B);
            RenderSettings.ambientEquatorColor = new Color(s.AmbientEquator.R, s.AmbientEquator.G, s.AmbientEquator.B);
            RenderSettings.ambientGroundColor = new Color(s.AmbientGround.R, s.AmbientGround.G, s.AmbientGround.B);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(s.FogColor.R, s.FogColor.G, s.FogColor.B);
            RenderSettings.fogDensity = s.FogDensity;

            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(1.05f, 0.28f, s.NightFactor));

            for (int i = 0; i < _windowMaterials.Count; i++)
            {
                var m = _windowMaterials[i];
                if (m != null && m.HasProperty("_EmissionColor"))
                {
                    if (s.WindowEmissionFactor > 0.01f) m.EnableKeyword("_EMISSION");
                    else m.DisableKeyword("_EMISSION");
                    bool hasEmMap = m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null;
                    Color winEmit = hasEmMap
                        ? new Color(1.0f, 0.96f, 0.90f) * (s.WindowEmissionFactor * 2.1f)
                        : new Color(0.96f, 0.84f, 0.62f) * s.WindowEmissionFactor;
                    m.SetColor("_EmissionColor", winEmit);
                }
            }

            Color bulbEmit = new Color(1.0f, 0.90f, 0.65f) * (s.StreetLampFactor * 1.45f);
            for (int i = 0; i < _bulbMaterials.Count; i++)
            {
                var m = _bulbMaterials[i];
                if (m != null && m.HasProperty("_EmissionColor"))
                {
                    if (s.StreetLampFactor > 0.05f) m.EnableKeyword("_EMISSION");
                    else m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", bulbEmit);
                }
            }

            if (_heroVehicle != null)
                _heroVehicle.SetHeadlightsEnabled(s.StreetLampFactor > 0.3f);

            UpdateStreetLightPool();
        }

        private void UpdateStreetLightPool()
        {
            LightingState s = LightingAndQualityProfiles.EvaluateLighting(_hourOfDay);
            bool lampsOn = s.StreetLampFactor > 0.1f && _maxActivePointLights > 0 && _lampAnchors.Count > 0;
            if (!lampsOn || cameraTransform == null)
            {
                for (int i = 0; i < _pooledPointLights.Count; i++)
                    _pooledPointLights[i].enabled = false;
                ActiveRealtimePointLights = 0;
                return;
            }

            Vector3 refPos = cameraTransform.position;
            // Selection sort top K closest anchors with zero heap allocations
            int active = Mathf.Min(_maxActivePointLights, _lampAnchors.Count);
            var used = new int[active];
            for (int slot = 0; slot < active; slot++)
            {
                int bestIdx = -1;
                float bestD2 = float.MaxValue;
                for (int i = 0; i < _lampAnchors.Count; i++)
                {
                    bool skip = false;
                    for (int u = 0; u < slot; u++)
                        if (used[u] == i) { skip = true; break; }
                    if (skip || _lampAnchors[i] == null) continue;

                    float d2 = (_lampAnchors[i].position - refPos).sqrMagnitude;
                    if (d2 < bestD2) { bestD2 = d2; bestIdx = i; }
                }
                used[slot] = bestIdx;
                if (bestIdx >= 0)
                {
                    var pl = _pooledPointLights[slot];
                    pl.transform.position = _lampAnchors[bestIdx].position;
                    pl.intensity = 3.2f * s.StreetLampFactor;
                    pl.enabled = true;
                }
            }
            for (int slot = active; slot < _pooledPointLights.Count; slot++)
                _pooledPointLights[slot].enabled = false;
            ActiveRealtimePointLights = active;
        }
    }
}
