using System;

namespace Novara.Simulation
{
    public readonly struct QualityProfileSpec
    {
        public readonly QualityTier Tier;
        public readonly string DisplayNameAr;
        public readonly float RenderScale;
        public readonly float ShadowDistance;
        public readonly int ShadowResolution;
        public readonly int ShadowCascades;
        public readonly int MaxRealtimePointLights;
        public readonly int MaxTrafficCars;
        public readonly int MaxPedestrians;
        public readonly float LodBias;
        public readonly bool EnableBloom;
        public readonly int TargetFps;
        public readonly float SectorActiveRadius;

        public QualityProfileSpec(QualityTier tier, string displayNameAr, float renderScale,
            float shadowDistance, int shadowResolution, int shadowCascades,
            int maxRealtimePointLights, int maxTrafficCars, int maxPedestrians,
            float lodBias, bool enableBloom, int targetFps, float sectorActiveRadius = 340f)
        {
            Tier = tier;
            DisplayNameAr = displayNameAr;
            RenderScale = renderScale;
            ShadowDistance = shadowDistance;
            ShadowResolution = shadowResolution;
            ShadowCascades = shadowCascades;
            MaxRealtimePointLights = maxRealtimePointLights;
            MaxTrafficCars = maxTrafficCars;
            MaxPedestrians = maxPedestrians;
            LodBias = lodBias;
            EnableBloom = enableBloom;
            TargetFps = targetFps;
            SectorActiveRadius = sectorActiveRadius;
        }
    }

    public readonly struct LightingState
    {
        public readonly float HourOfDay;
        public readonly float SunPitchDeg;
        public readonly float SunYawDeg;
        public readonly ColorRGB SunColor;
        public readonly float SunIntensity;
        public readonly ColorRGB AmbientSky;
        public readonly ColorRGB AmbientEquator;
        public readonly ColorRGB AmbientGround;
        public readonly ColorRGB FogColor;
        public readonly float FogDensity;
        public readonly float WindowEmissionFactor;
        public readonly float StreetLampFactor;
        public readonly float NightFactor;

        public LightingState(float hourOfDay, float sunPitchDeg, float sunYawDeg,
            ColorRGB sunColor, float sunIntensity,
            ColorRGB ambientSky, ColorRGB ambientEquator, ColorRGB ambientGround,
            ColorRGB fogColor, float fogDensity,
            float windowEmissionFactor, float streetLampFactor, float nightFactor)
        {
            HourOfDay = hourOfDay;
            SunPitchDeg = sunPitchDeg;
            SunYawDeg = sunYawDeg;
            SunColor = sunColor;
            SunIntensity = sunIntensity;
            AmbientSky = ambientSky;
            AmbientEquator = ambientEquator;
            AmbientGround = ambientGround;
            FogColor = fogColor;
            FogDensity = fogDensity;
            WindowEmissionFactor = windowEmissionFactor;
            StreetLampFactor = streetLampFactor;
            NightFactor = nightFactor;
        }
    }

    public static class LightingAndQualityProfiles
    {
        public static QualityProfileSpec GetQualityProfile(QualityTier tier) => tier switch
        {
            QualityTier.Performance => new QualityProfileSpec(
                QualityTier.Performance, "أداء (Performance)",
                renderScale: 0.78f,
                shadowDistance: 54f,
                shadowResolution: 1024,
                shadowCascades: 1,
                maxRealtimePointLights: 2,
                maxTrafficCars: 8,
                maxPedestrians: 12,
                lodBias: 0.78f,
                enableBloom: false,
                targetFps: 30,
                sectorActiveRadius: 310f),

            QualityTier.Balanced => new QualityProfileSpec(
                QualityTier.Balanced, "متوازن (Balanced)",
                renderScale: 0.88f,
                shadowDistance: 78f,
                shadowResolution: 1024,
                shadowCascades: 2,
                maxRealtimePointLights: 4,
                maxTrafficCars: 12,
                maxPedestrians: 18,
                lodBias: 1.05f,
                enableBloom: true,
                targetFps: 30,
                sectorActiveRadius: 420f),

            _ => new QualityProfileSpec(
                QualityTier.Quality, "جودة عالية (Quality)",
                renderScale: 1.0f,
                shadowDistance: 112f,
                shadowResolution: 2048,
                shadowCascades: 2,
                maxRealtimePointLights: 6,
                maxTrafficCars: 16,
                maxPedestrians: 24,
                lodBias: 1.35f,
                enableBloom: true,
                targetFps: 30,
                sectorActiveRadius: 540f)
        };

        public static float PresetToHour(TimeOfDayPreset preset) => preset switch
        {
            TimeOfDayPreset.Day => 15.5f,     // Crisp golden afternoon (sculpted shadows, zero overexposure)
            TimeOfDayPreset.Sunset => 18.25f,
            _ => 22.5f
        };

        public static LightingState EvaluateLighting(float hourOfDay)
        {
            float h = ((hourOfDay % 24f) + 24f) % 24f;

            // Golden afternoon daylight: rich architectural shadows & balanced ground contrast (never blown-out yellow)
            if (h >= 10f && h <= 16f)
            {
                return new LightingState(
                    h, 38f, -44f,
                    new ColorRGB(1.0f, 0.93f, 0.83f), 1.68f,
                    new ColorRGB(0.42f, 0.62f, 0.88f),
                    new ColorRGB(0.68f, 0.66f, 0.62f),
                    new ColorRGB(0.32f, 0.29f, 0.25f),
                    new ColorRGB(0.68f, 0.77f, 0.87f), 0.00135f,
                    windowEmissionFactor: 0.0f,
                    streetLampFactor: 0.0f,
                    nightFactor: 0.0f);
            }

            if (h > 16f && h <= 19.5f)
            {
                float t = (h - 16f) / 3.5f;
                return BlendStates(
                    EvaluateLighting(15.9f),
                    CreateNightState(22.5f),
                    CreateSunsetState(18.25f),
                    t);
            }

            if (h >= 5f && h < 10f)
            {
                float t = (h - 5f) / 5f;
                return BlendStates(
                    CreateNightState(4.9f),
                    EvaluateLighting(10.1f),
                    CreateSunsetState(6.8f),
                    t);
            }

            return CreateNightState(h);
        }

        private static LightingState CreateSunsetState(float h) => new LightingState(
            h, 14f, -82f,
            new ColorRGB(1.0f, 0.60f, 0.32f), 1.38f,
            new ColorRGB(0.42f, 0.34f, 0.54f),
            new ColorRGB(0.82f, 0.52f, 0.38f),
            new ColorRGB(0.24f, 0.19f, 0.20f),
            new ColorRGB(0.76f, 0.54f, 0.44f), 0.0022f,
            windowEmissionFactor: 0.36f,
            streetLampFactor: 0.68f,
            nightFactor: 0.45f);

        private static LightingState CreateNightState(float h) => new LightingState(
            h, 38f, 135f,
            new ColorRGB(0.56f, 0.68f, 0.92f), 0.58f,
            new ColorRGB(0.14f, 0.21f, 0.38f),
            new ColorRGB(0.11f, 0.15f, 0.25f),
            new ColorRGB(0.07f, 0.08f, 0.13f),
            new ColorRGB(0.06f, 0.10f, 0.19f), 0.0026f,
            windowEmissionFactor: 0.44f,
            streetLampFactor: 1.0f,
            nightFactor: 1.0f);

        private static LightingState BlendStates(LightingState a, LightingState b, LightingState mid, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            if (t < 0.5f)
                return Lerp(a, mid, t * 2f);
            return Lerp(mid, b, (t - 0.5f) * 2f);
        }

        private static LightingState Lerp(LightingState a, LightingState b, float t) => new LightingState(
            a.HourOfDay + (b.HourOfDay - a.HourOfDay) * t,
            a.SunPitchDeg + (b.SunPitchDeg - a.SunPitchDeg) * t,
            a.SunYawDeg + (b.SunYawDeg - a.SunYawDeg) * t,
            ColorRGB.Lerp(a.SunColor, b.SunColor, t),
            a.SunIntensity + (b.SunIntensity - a.SunIntensity) * t,
            ColorRGB.Lerp(a.AmbientSky, b.AmbientSky, t),
            ColorRGB.Lerp(a.AmbientEquator, b.AmbientEquator, t),
            ColorRGB.Lerp(a.AmbientGround, b.AmbientGround, t),
            ColorRGB.Lerp(a.FogColor, b.FogColor, t),
            a.FogDensity + (b.FogDensity - a.FogDensity) * t,
            a.WindowEmissionFactor + (b.WindowEmissionFactor - a.WindowEmissionFactor) * t,
            a.StreetLampFactor + (b.StreetLampFactor - a.StreetLampFactor) * t,
            a.NightFactor + (b.NightFactor - a.NightFactor) * t);
    }
}
