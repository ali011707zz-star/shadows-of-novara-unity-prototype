using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Novara.AI;
using Novara.City;
using Novara.Core;
using Novara.Lighting;
using Novara.Simulation;

namespace Novara.Performance
{
    public sealed class QualitySettingsManager : MonoBehaviour
    {
        private LightingManager _lighting;
        private TrafficManager _traffic;
        private PedestrianManager _peds;
        private CitySectorStreamer _sectorStreamer;

        public QualityProfileSpec ActiveProfile { get; private set; }

        public void Initialize(LightingManager lighting, TrafficManager traffic, PedestrianManager peds,
            QualityTier initialTier, CitySectorStreamer sectorStreamer = null)
        {
            _lighting = lighting;
            _traffic = traffic;
            _peds = peds;
            _sectorStreamer = sectorStreamer;
            ApplyTier(initialTier);
        }

        public void ApplyTier(QualityTier tier)
        {
            QualityProfileSpec spec = LightingAndQualityProfiles.GetQualityProfile(tier);
            ActiveProfile = spec;

            int qIdx = Mathf.Clamp((int)tier, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(qIdx, true);
            QualitySettings.lodBias = spec.LodBias;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = spec.TargetFps;

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = spec.RenderScale;
                urp.shadowDistance = spec.ShadowDistance;
                urp.shadowCascadeCount = spec.ShadowCascades;
                urp.maxAdditionalLightsCount = spec.MaxRealtimePointLights;
            }

            if (_lighting != null) _lighting.SetMaxRealtimeLights(spec.MaxRealtimePointLights);
            if (_traffic != null) _traffic.ApplyActiveCap(spec.MaxTrafficCars);
            if (_peds != null) _peds.ApplyActiveCap(spec.MaxPedestrians);
            if (_sectorStreamer != null) _sectorStreamer.SetActiveRadius(spec.SectorActiveRadius);
            GameState.SetQuality(tier);
        }
    }
}
