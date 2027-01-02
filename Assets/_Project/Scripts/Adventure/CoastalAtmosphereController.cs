using UnityEngine;
using UnityEngine.Rendering;
using Novara.Core;
using Novara.Simulation;

namespace Novara.Adventure
{
    public enum CoastalAtmospherePreset
    {
        Dawn = 0,
        Day = 1,
        Sunset = 2,
        Night = 3
    }

    /// <summary>
    /// Upgraded BotW-inspired atmosphere controller adapted from postadelmaga/laspeza BotWAtmosphere.cs
    /// (with author permission). Drives CoastalSky, CoastalWater, StylizedArchitecture._NightGlow,
    /// Directional Sun/Moon light, Trilight ambient, fog, and rotating Lighthouse beacon beam.
    /// Night remains rich readable cobalt — never pitch black!
    /// </summary>
    public sealed class CoastalAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Light sunLight;
        [SerializeField] private Material skyMaterial;
        [SerializeField] private Material waterMaterial;
        [SerializeField] private Material archMaterial;
        [SerializeField] private Transform lighthouseBeacon;
        [SerializeField] private bool autoCycle;
        [SerializeField] private float cycleMinutesPerDay = 8f;

        private float _hourOfDay = 13.5f;
        private float _beaconAngle;

        public float HourOfDay => _hourOfDay;
        public CoastalAtmospherePreset ActivePreset { get; private set; } = CoastalAtmospherePreset.Day;

        private struct AtmoFrame
        {
            public float SunPitch, SunYaw;
            public Color SunColor;
            public float SunIntensity;
            public Color Zenith, MidSky, Horizon, Ground;
            public Color CloudLit, CloudShadow;
            public float CloudDensity;
            public float NightFactor;
            public Color AmbSky, AmbEquator, AmbGround;
            public Color FogColor;
            public float FogDensity;
            public Color WaterShallow, WaterMid, WaterDeep, WaterShadow;
            public float NightGlow;
        }

        public void Initialize(Light mainSun, Material skyMat, Material waterMat, Material archMat, Transform beacon)
        {
            if (mainSun != null) sunLight = mainSun;
            if (skyMat != null) skyMaterial = skyMat;
            if (waterMat != null) waterMaterial = waterMat;
            if (archMat != null) archMaterial = archMat;
            if (beacon != null) lighthouseBeacon = beacon;
            SetPreset(CoastalAtmospherePreset.Day);
        }

        public void SetPreset(CoastalAtmospherePreset preset)
        {
            ActivePreset = preset;
            _hourOfDay = preset switch
            {
                CoastalAtmospherePreset.Dawn => 6.25f,
                CoastalAtmospherePreset.Day => 13.5f,
                CoastalAtmospherePreset.Sunset => 18.2f,
                _ => 22.5f
            };
            TimeOfDayPreset core = preset == CoastalAtmospherePreset.Night ? TimeOfDayPreset.Night
                : (preset == CoastalAtmospherePreset.Sunset || preset == CoastalAtmospherePreset.Dawn ? TimeOfDayPreset.Sunset : TimeOfDayPreset.Day);
            GameState.SetTimePreset(core);
            ApplyImmediate();
        }

        public void SetTimePreset(TimeOfDayPreset preset)
        {
            switch (preset)
            {
                case TimeOfDayPreset.Day: SetPreset(CoastalAtmospherePreset.Day); break;
                case TimeOfDayPreset.Sunset: SetPreset(CoastalAtmospherePreset.Sunset); break;
                default: SetPreset(CoastalAtmospherePreset.Night); break;
            }
        }

        private void Update()
        {
            if (autoCycle && cycleMinutesPerDay > 0.1f)
            {
                _hourOfDay = (_hourOfDay + (Time.deltaTime / (cycleMinutesPerDay * 60f)) * 24f) % 24f;
                ApplyImmediate();
            }

            if (lighthouseBeacon != null)
            {
                _beaconAngle = (_beaconAngle + Time.deltaTime * 42f) % 360f;
                lighthouseBeacon.localRotation = Quaternion.Euler(0f, _beaconAngle, 0f);
            }
        }

        public void ApplyImmediate()
        {
            AtmoFrame f = Evaluate(_hourOfDay);

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(f.SunPitch, f.SunYaw, 0f);
                sunLight.color = f.SunColor;
                sunLight.intensity = f.SunIntensity;
            }

            Vector3 sunDir = sunLight != null ? -(sunLight.transform.forward) : new Vector3(0.45f, 0.62f, 0.64f);
            Vector3 moonDir = new Vector3(-sunDir.x, Mathf.Max(0.42f, Mathf.Abs(sunDir.y) * 0.85f), -sunDir.z);

            if (skyMaterial != null && skyMaterial.shader != null && skyMaterial.shader.name != "Hidden/InternalErrorShader")
            {
                RenderSettings.skybox = skyMaterial;
                SetCol(skyMaterial, "_ZenithColor", f.Zenith);
                SetCol(skyMaterial, "_MidColor", f.MidSky);
                SetCol(skyMaterial, "_HorizonColor", f.Horizon);
                SetCol(skyMaterial, "_GroundColor", f.Ground);
                SetCol(skyMaterial, "_SunColor", f.SunColor);
                SetVec(skyMaterial, "_SunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
                SetVec(skyMaterial, "_MoonDir", new Vector4(moonDir.x, moonDir.y, moonDir.z, 0f));
                SetCol(skyMaterial, "_CloudColor", f.CloudLit);
                SetCol(skyMaterial, "_CloudShadow", f.CloudShadow);
                SetFlt(skyMaterial, "_CloudDensity", f.CloudDensity);
                SetFlt(skyMaterial, "_NightFactor", f.NightFactor);
            }

            if (waterMaterial != null)
            {
                SetCol(waterMaterial, "_ShallowColor", f.WaterShallow);
                SetCol(waterMaterial, "_MidColor", f.WaterMid);
                SetCol(waterMaterial, "_DeepColor", f.WaterDeep);
                SetCol(waterMaterial, "_HorizonColor", f.Horizon);
                SetCol(waterMaterial, "_ShadowTint", f.WaterShadow);
            }

            if (archMaterial != null)
            {
                SetFlt(archMaterial, "_NightGlow", f.NightGlow);
                SetCol(archMaterial, "_SkyReflect", f.MidSky);
            }

            if (lighthouseBeacon != null)
            {
                bool beamOn = f.NightFactor > 0.25f;
                if (lighthouseBeacon.gameObject.activeSelf != beamOn)
                    lighthouseBeacon.gameObject.SetActive(beamOn);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = f.AmbSky;
            RenderSettings.ambientEquatorColor = f.AmbEquator;
            RenderSettings.ambientGroundColor = f.AmbGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = f.FogColor;
            RenderSettings.fogDensity = f.FogDensity;
        }

        private static AtmoFrame DawnFrame() => new AtmoFrame
        {
            SunPitch = 16f, SunYaw = 68f,
            SunColor = new Color(1.0f, 0.72f, 0.54f), SunIntensity = 1.05f,
            Zenith = new Color(0.22f, 0.34f, 0.66f),
            MidSky = new Color(0.62f, 0.54f, 0.74f),
            Horizon = new Color(0.95f, 0.72f, 0.60f),
            Ground = new Color(0.32f, 0.34f, 0.48f),
            CloudLit = new Color(0.98f, 0.86f, 0.76f),
            CloudShadow = new Color(0.52f, 0.46f, 0.64f),
            CloudDensity = 0.54f, NightFactor = 0.18f,
            AmbSky = new Color(0.54f, 0.52f, 0.76f),
            AmbEquator = new Color(0.76f, 0.60f, 0.56f),
            AmbGround = new Color(0.32f, 0.30f, 0.36f),
            FogColor = new Color(0.86f, 0.70f, 0.66f), FogDensity = 0.0013f,
            WaterShallow = new Color(0.18f, 0.68f, 0.72f),
            WaterMid = new Color(0.10f, 0.40f, 0.64f),
            WaterDeep = new Color(0.05f, 0.14f, 0.38f),
            WaterShadow = new Color(0.20f, 0.22f, 0.44f),
            NightGlow = 0.55f
        };

        private static AtmoFrame DayFrame() => new AtmoFrame
        {
            // Balanced Linear-safe sunlit Mediterranean BotW palette (no blown-out neon white!)
            SunPitch = 44f, SunYaw = -36f,
            SunColor = new Color(1.0f, 0.94f, 0.82f), SunIntensity = 1.22f,
            Zenith = new Color(0.14f, 0.40f, 0.82f),
            MidSky = new Color(0.34f, 0.64f, 0.92f),
            Horizon = new Color(0.72f, 0.86f, 0.96f),
            Ground = new Color(0.24f, 0.44f, 0.66f),
            CloudLit = new Color(0.96f, 0.94f, 0.90f),
            CloudShadow = new Color(0.52f, 0.63f, 0.80f),
            CloudDensity = 0.52f, NightFactor = 0.0f,
            AmbSky = new Color(0.42f, 0.62f, 0.88f),
            AmbEquator = new Color(0.48f, 0.62f, 0.56f),
            AmbGround = new Color(0.26f, 0.36f, 0.22f),
            FogColor = new Color(0.64f, 0.80f, 0.94f), FogDensity = 0.00085f,
            WaterShallow = new Color(0.12f, 0.74f, 0.74f),
            WaterMid = new Color(0.04f, 0.44f, 0.68f),
            WaterDeep = new Color(0.02f, 0.14f, 0.42f),
            WaterShadow = new Color(0.10f, 0.18f, 0.38f),
            NightGlow = 0.0f
        };

        private static AtmoFrame SunsetFrame() => new AtmoFrame
        {
            SunPitch = 14f, SunYaw = -82f,
            SunColor = new Color(1.0f, 0.54f, 0.26f), SunIntensity = 1.25f,
            Zenith = new Color(0.26f, 0.20f, 0.52f),
            MidSky = new Color(0.86f, 0.34f, 0.26f),
            Horizon = new Color(0.98f, 0.60f, 0.32f),
            Ground = new Color(0.32f, 0.22f, 0.34f),
            CloudLit = new Color(0.98f, 0.74f, 0.46f),
            CloudShadow = new Color(0.52f, 0.28f, 0.44f),
            CloudDensity = 0.58f, NightFactor = 0.38f,
            AmbSky = new Color(0.66f, 0.38f, 0.48f),
            AmbEquator = new Color(0.82f, 0.48f, 0.32f),
            AmbGround = new Color(0.28f, 0.20f, 0.22f),
            FogColor = new Color(0.90f, 0.50f, 0.30f), FogDensity = 0.00140f,
            WaterShallow = new Color(0.16f, 0.50f, 0.58f),
            WaterMid = new Color(0.10f, 0.24f, 0.48f),
            WaterDeep = new Color(0.04f, 0.08f, 0.26f),
            WaterShadow = new Color(0.22f, 0.12f, 0.30f),
            NightGlow = 1.25f
        };

        private static AtmoFrame NightFrame() => new AtmoFrame
        {
            // Readable cobalt coastal moonlight — player, harbor, sails & town silhouette always clear!
            SunPitch = 40f, SunYaw = 132f,
            SunColor = new Color(0.60f, 0.74f, 1.0f), SunIntensity = 0.78f,
            Zenith = new Color(0.03f, 0.06f, 0.20f),
            MidSky = new Color(0.06f, 0.12f, 0.32f),
            Horizon = new Color(0.12f, 0.22f, 0.44f),
            Ground = new Color(0.05f, 0.08f, 0.18f),
            CloudLit = new Color(0.26f, 0.36f, 0.58f),
            CloudShadow = new Color(0.08f, 0.12f, 0.26f),
            CloudDensity = 0.42f, NightFactor = 1.0f,
            AmbSky = new Color(0.22f, 0.30f, 0.50f),
            AmbEquator = new Color(0.18f, 0.24f, 0.38f),
            AmbGround = new Color(0.12f, 0.16f, 0.26f),
            FogColor = new Color(0.09f, 0.15f, 0.30f), FogDensity = 0.00165f,
            WaterShallow = new Color(0.06f, 0.34f, 0.46f),
            WaterMid = new Color(0.03f, 0.16f, 0.34f),
            WaterDeep = new Color(0.01f, 0.06f, 0.18f),
            WaterShadow = new Color(0.04f, 0.08f, 0.22f),
            NightGlow = 1.85f
        };

        private static AtmoFrame Evaluate(float h)
        {
            if (h >= 8.5f && h <= 16.0f) return DayFrame();
            if (h > 16.0f && h <= 18.2f) return LerpFrame(DayFrame(), SunsetFrame(), (h - 16.0f) / 2.2f);
            if (h > 18.2f && h <= 20.5f) return LerpFrame(SunsetFrame(), NightFrame(), (h - 18.2f) / 2.3f);
            if (h >= 4.5f && h < 6.25f) return LerpFrame(NightFrame(), DawnFrame(), (h - 4.5f) / 1.75f);
            if (h >= 6.25f && h < 8.5f) return LerpFrame(DawnFrame(), DayFrame(), (h - 6.25f) / 2.25f);
            return NightFrame();
        }

        private static AtmoFrame LerpFrame(AtmoFrame a, AtmoFrame b, float t)
        {
            t = Mathf.Clamp01(t);
            return new AtmoFrame
            {
                SunPitch = Mathf.Lerp(a.SunPitch, b.SunPitch, t),
                SunYaw = Mathf.Lerp(a.SunYaw, b.SunYaw, t),
                SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
                SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                Zenith = Color.Lerp(a.Zenith, b.Zenith, t),
                MidSky = Color.Lerp(a.MidSky, b.MidSky, t),
                Horizon = Color.Lerp(a.Horizon, b.Horizon, t),
                Ground = Color.Lerp(a.Ground, b.Ground, t),
                CloudLit = Color.Lerp(a.CloudLit, b.CloudLit, t),
                CloudShadow = Color.Lerp(a.CloudShadow, b.CloudShadow, t),
                CloudDensity = Mathf.Lerp(a.CloudDensity, b.CloudDensity, t),
                NightFactor = Mathf.Lerp(a.NightFactor, b.NightFactor, t),
                AmbSky = Color.Lerp(a.AmbSky, b.AmbSky, t),
                AmbEquator = Color.Lerp(a.AmbEquator, b.AmbEquator, t),
                AmbGround = Color.Lerp(a.AmbGround, b.AmbGround, t),
                FogColor = Color.Lerp(a.FogColor, b.FogColor, t),
                FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
                WaterShallow = Color.Lerp(a.WaterShallow, b.WaterShallow, t),
                WaterMid = Color.Lerp(a.WaterMid, b.WaterMid, t),
                WaterDeep = Color.Lerp(a.WaterDeep, b.WaterDeep, t),
                WaterShadow = Color.Lerp(a.WaterShadow, b.WaterShadow, t),
                NightGlow = Mathf.Lerp(a.NightGlow, b.NightGlow, t)
            };
        }

        private static void SetCol(Material m, string prop, Color c) { if (m.HasProperty(prop)) m.SetColor(prop, c); }
        private static void SetVec(Material m, string prop, Vector4 v) { if (m.HasProperty(prop)) m.SetVector(prop, v); }
        private static void SetFlt(Material m, string prop, float f) { if (m.HasProperty(prop)) m.SetFloat(prop, f); }
    }
}
