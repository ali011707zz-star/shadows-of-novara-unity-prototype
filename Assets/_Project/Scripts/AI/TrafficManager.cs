using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.AI
{
    public sealed class TrafficManager : MonoBehaviour
    {
        [SerializeField] private GameObject[] trafficCarPrefabs;

        private readonly TrafficSignalController _signalController = new TrafficSignalController(10f, 2.5f, 1.0f);
        private readonly List<PooledCar> _pool = new List<PooledCar>();
        private readonly List<Vec2> _loopWaypoints = new List<Vec2>();
        private int _activeCount = 4;

        public int ActiveVehicleCount { get; private set; }
        public SignalColor NorthSouthSignal => _signalController.GetSignal(TrafficSignalAxis.NorthSouth);
        public SignalColor EastWestSignal => _signalController.GetSignal(TrafficSignalAxis.EastWest);

        private sealed class PooledCar
        {
            public GameObject Go;
            public WaypointLoopAgent Agent;
        }

        private float _roadY = 0.02f;
        private Vec2 _signalCenter = new Vec2(0f, 0f);
        private bool _useSingleMainSignal;

        public void SetCarPrefabs(GameObject[] prefabs) => trafficCarPrefabs = prefabs;

        public void Initialize(
            IReadOnlyList<Vector2> loopCenterline,
            int maxActive,
            Dictionary<Material, Material> materialCache = null,
            float roadSurfaceY = 0.02f,
            bool alreadyLaneOffset = false,
            Vector2? singleSignalPos = null)
        {
            ClearPool();
            _loopWaypoints.Clear();
            _roadY = roadSurfaceY;
            _useSingleMainSignal = singleSignalPos.HasValue;
            if (singleSignalPos.HasValue)
                _signalCenter = new Vec2(singleSignalPos.Value.x, singleSignalPos.Value.y);
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();

            if (loopCenterline != null && loopCenterline.Count >= 4)
            {
                int n = loopCenterline.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = loopCenterline[i];
                    if (alreadyLaneOffset)
                    {
                        _loopWaypoints.Add(new Vec2(p.x, p.y));
                    }
                    else
                    {
                        Vector2 next = loopCenterline[(i + 1) % n];
                        Vector2 dir = (next - p).normalized;
                        Vector2 right = new Vector2(dir.y, -dir.x);
                        Vector2 lane = p + right * 2.2f;
                        _loopWaypoints.Add(new Vec2(lane.x, lane.y));
                    }
                }
            }
            else
            {
                var raw = CityLayoutData.BuildRoundedLoopControlPoints(54f, 50f, 18f, 4);
                _loopWaypoints.AddRange(raw);
            }

            // Pre-allocate object pool of 5 lightweight vehicles
            int poolSize = 5;
            int step = Mathf.Max(1, _loopWaypoints.Count / poolSize);
            Color[] colors = {
                new Color(0.88f, 0.90f, 0.92f),
                new Color(0.18f, 0.24f, 0.34f),
                new Color(0.95f, 0.78f, 0.18f), // Dubai taxi accent
                new Color(0.62f, 0.16f, 0.18f),
                new Color(0.75f, 0.78f, 0.80f)
            };

            for (int i = 0; i < poolSize; i++)
            {
                GameObject go;
                if (trafficCarPrefabs != null && trafficCarPrefabs.Length > 0 && trafficCarPrefabs[i % trafficCarPrefabs.Length] != null)
                {
                    go = Instantiate(trafficCarPrefabs[i % trafficCarPrefabs.Length], transform);
                    AssetGroundingUtility.FitHeightAndGround(go, 1.34f, _roadY);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, colors[i], 0f, true, sharedCache);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(1.85f, 1.35f, 4.3f);
                    go.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                        $"Mat_Traffic_{i}", colors[i], 0.65f, 0.45f);
                }
                go.name = $"TrafficCar_{i}";
                go.tag = "Traffic";
                var agent = new WaypointLoopAgent(_loopWaypoints, i * step, 7.2f + (i % 2) * 1.4f);
                go.transform.position = new Vector3(agent.Position.X, _roadY, agent.Position.Y);
                _pool.Add(new PooledCar { Go = go, Agent = agent });
            }

            ApplyActiveCap(maxActive);
        }

        public void ApplyActiveCap(int maxActive)
        {
            _activeCount = Mathf.Clamp(maxActive, 0, _pool.Count);
            ActiveVehicleCount = _activeCount;
            for (int i = 0; i < _pool.Count; i++)
                _pool[i].Go.SetActive(i < _activeCount);
        }

        private void ClearPool()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (_pool[i].Go != null)
                {
                    if (Application.isPlaying) Destroy(_pool[i].Go);
                    else DestroyImmediate(_pool[i].Go);
                }
            }
            _pool.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _signalController.Step(dt);

            for (int i = 0; i < _activeCount; i++)
            {
                var car = _pool[i];
                bool yield = false;

                if (_useSingleMainSignal)
                {
                    if (TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, _signalCenter, EastWestSignal, 16f))
                        yield = true;
                }
                else if (TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(0f, 50f), EastWestSignal, 7f)
                    || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(0f, -50f), EastWestSignal, 7f)
                    || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(54f, 0f), NorthSouthSignal, 7f)
                    || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(-54f, 0f), NorthSouthSignal, 7f))
                {
                    yield = true;
                }

                // Simple headway collision avoidance against other active traffic cars
                if (!yield)
                {
                    for (int j = 0; j < _activeCount; j++)
                    {
                        if (i == j) continue;
                        if (TrafficRules.ShouldYieldForObstacle(car.Agent.Position, car.Agent.Forward, _pool[j].Agent.Position, 8.2f))
                        {
                            yield = true;
                            break;
                        }
                    }
                }

                car.Agent.Step(dt, yield);
                car.Go.transform.position = new Vector3(car.Agent.Position.X, _roadY, car.Agent.Position.Y);
                if (car.Agent.Forward.LengthSquared > 0.01f)
                {
                    Vector3 fwd = new Vector3(car.Agent.Forward.X, 0f, car.Agent.Forward.Y);
                    car.Go.transform.rotation = Quaternion.Slerp(
                        car.Go.transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), dt * 6f);
                }
            }
        }
    }
}
