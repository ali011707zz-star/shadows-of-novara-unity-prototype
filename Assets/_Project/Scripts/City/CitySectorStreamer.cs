using System.Collections.Generic;
using UnityEngine;
using Novara.Simulation;

namespace Novara.City
{
    /// <summary>
    /// Lightweight 200m x 200m sector visibility streamer for Android open-world performance.
    /// Keeps Hero Landmark Skyscrapers visible across the whole 1.2km skyline while streaming
    /// mid/low buildings and street props by distance from the active camera.
    /// </summary>
    public sealed class CitySectorStreamer : MonoBehaviour
    {
        private readonly List<SectorBucket> _buckets = new List<SectorBucket>();
        private Transform _focusTransform;
        private float _activeRadius = 340f;
        private float _tickTimer;

        public int ActiveSectorCount { get; private set; }
        public int TotalSectorCount => _buckets.Count;

        private sealed class SectorBucket
        {
            public GameObject Root;
            public Vector2 CenterXZ;
            public bool IsActive;
        }

        public void Initialize(Transform focus, float activeRadius, BuildingGenerator buildings, CityDistrictManager districts)
        {
            _focusTransform = focus;
            _activeRadius = Mathf.Max(180f, activeRadius);
            _buckets.Clear();

            RegisterSectorChildren(buildings != null ? buildings.transform : null, "Sector_");
            RegisterSectorChildren(districts != null ? districts.transform : null, "PropSector_");

            EvaluateVisibilityImmediate();
        }

        public void SetFocus(Transform focus)
        {
            _focusTransform = focus;
        }

        public void SetActiveRadius(float radius)
        {
            _activeRadius = Mathf.Max(180f, radius);
            EvaluateVisibilityImmediate();
        }

        private void RegisterSectorChildren(Transform parent, string prefix)
        {
            if (parent == null) return;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.name.StartsWith(prefix)) continue;

                string[] parts = child.name.Substring(prefix.Length).Split('_');
                if (parts.Length == 2 && int.TryParse(parts[0], out int sx) && int.TryParse(parts[1], out int sz))
                {
                    float cx = (sx + 0.5f) * CityLayoutData.SectorSize;
                    float cz = (sz + 0.5f) * CityLayoutData.SectorSize;
                    _buckets.Add(new SectorBucket
                    {
                        Root = child.gameObject,
                        CenterXZ = new Vector2(cx, cz),
                        IsActive = child.gameObject.activeSelf
                    });
                }
            }
        }

        private void Update()
        {
            _tickTimer -= Time.unscaledDeltaTime;
            if (_tickTimer > 0f) return;
            _tickTimer = 0.30f;
            EvaluateVisibilityImmediate();
        }

        public void EvaluateVisibilityImmediate()
        {
            if (_buckets.Count == 0) return;
            Vector3 refPos = _focusTransform != null ? _focusTransform.position : Vector3.zero;
            float r2 = _activeRadius * _activeRadius;
            // Hysteresis margin (+35m) prevents edge flicker when driving along sector borders
            float offR2 = (_activeRadius + 35f) * (_activeRadius + 35f);
            int activeCount = 0;

            for (int i = 0; i < _buckets.Count; i++)
            {
                var b = _buckets[i];
                if (b.Root == null) continue;
                float dx = b.CenterXZ.x - refPos.x;
                float dz = b.CenterXZ.y - refPos.z;
                float d2 = dx * dx + dz * dz;

                bool shouldBeActive = b.IsActive ? d2 <= offR2 : d2 <= r2;
                if (shouldBeActive != b.IsActive)
                {
                    b.IsActive = shouldBeActive;
                    b.Root.SetActive(shouldBeActive);
                }
                if (b.IsActive) activeCount++;
            }

            ActiveSectorCount = activeCount;
        }
    }
}
