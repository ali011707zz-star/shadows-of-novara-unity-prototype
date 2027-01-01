using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Novara.AI;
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

        public QualityProfileSpec ActiveProfile { get; private set; }

        public void Initialize(LightingManager lighting, TrafficManager traffic, PedestrianManager peds, QualityTier initialTier)
        {
            _lighting = lighting;
            _traffic = traffic;
            _peds = peds;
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
                urp.mainLightShadowmapResolution = spec.ShadowResolution;
                urp.supportsSoftShadows = spec.Tier != QualityTier.Performance;
                urp.supportsHDR = spec.Tier != QualityTier.Performance;
                urp.msaaSampleCount = spec.Tier == QualityTier.Performance ? 1
                    : (spec.Tier == QualityTier.Balanced ? 2 : 4);
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.allowHDR = spec.Tier != QualityTier.Performance;
                camera.allowMSAA = spec.Tier != QualityTier.Performance;
                camera.allowDynamicResolution = spec.Tier != QualityTier.Quality;
            }

            if (_lighting != null) _lighting.SetMaxRealtimeLights(spec.MaxRealtimePointLights);
            if (_traffic != null) _traffic.ApplyActiveCap(spec.MaxTrafficCars);
            if (_peds != null) _peds.ApplyActiveCap(spec.MaxPedestrians);

            GameState.SetQuality(tier);
        }
    }
}
