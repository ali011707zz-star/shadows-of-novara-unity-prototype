using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Novara.AI;
using Novara.Lighting;

namespace Novara.Performance
{
    public sealed class PerformanceMonitor : MonoBehaviour
    {
        private ProfilerRecorder _drawCallsRec;
        private ProfilerRecorder _batchesRec;
        private ProfilerRecorder _trisRec;

        private LightingManager _lighting;
        private TrafficManager _traffic;
        private PedestrianManager _peds;

        private float _accum;
        private int _frames;
        private float _sampleTimer;

        public float Fps { get; private set; }
        public float FrameTimeMs { get; private set; }
        public long DrawCalls { get; private set; }
        public long Batches { get; private set; }
        public long Triangles { get; private set; }
        public float MemoryMb { get; private set; }
        public int ActiveLights { get; private set; }
        public int ActiveTraffic { get; private set; }
        public int ActivePedestrians { get; private set; }

        public void Initialize(LightingManager lighting, TrafficManager traffic, PedestrianManager peds)
        {
            _lighting = lighting;
            _traffic = traffic;
            _peds = peds;
        }

        private void OnEnable()
        {
            _drawCallsRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batchesRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _trisRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        private void OnDisable()
        {
            _drawCallsRec.Dispose();
            _batchesRec.Dispose();
            _trisRec.Dispose();
        }

        private void Update()
        {
            _accum += Time.unscaledDeltaTime;
            _frames++;
            _sampleTimer += Time.unscaledDeltaTime;

            if (_sampleTimer >= 0.4f && _frames > 0)
            {
                float avgDt = _accum / _frames;
                FrameTimeMs = avgDt * 1000f;
                Fps = avgDt > 1e-5f ? 1f / avgDt : 0f;
                DrawCalls = _drawCallsRec.Valid ? _drawCallsRec.LastValue : 0;
                Batches = _batchesRec.Valid ? _batchesRec.LastValue : 0;
                Triangles = _trisRec.Valid ? _trisRec.LastValue : 0;
                MemoryMb = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                ActiveLights = _lighting != null ? _lighting.ActiveRealtimePointLights : 0;
                ActiveTraffic = _traffic != null ? _traffic.ActiveVehicleCount : 0;
                ActivePedestrians = _peds != null ? _peds.ActivePedestrianCount : 0;

                _accum = 0f;
                _frames = 0;
                _sampleTimer = 0f;
            }
        }
    }
}
