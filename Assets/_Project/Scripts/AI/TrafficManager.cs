using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.AI
{
    public sealed class TrafficManager : MonoBehaviour
    {
        [SerializeField] private GameObject[] trafficCarPrefabs;

        private readonly TrafficSignalController _signalController = new TrafficSignalController(11f, 2.5f, 1.0f);
        private readonly List<PooledCar> _pool = new List<PooledCar>();
        private readonly List<List<Vec2>> _routes = new List<List<Vec2>>();
        private int _activeCount = 8;

        public int ActiveVehicleCount { get; private set; }
        public SignalColor NorthSouthSignal => _signalController.GetSignal(TrafficSignalAxis.NorthSouth);
        public SignalColor EastWestSignal => _signalController.GetSignal(TrafficSignalAxis.EastWest);

        private sealed class PooledCar
        {
            public GameObject Go;
            public WaypointLoopAgent Agent;
            public int RouteIndex;
        }

        public void SetCarPrefabs(GameObject[] prefabs) => trafficCarPrefabs = prefabs;

        public void Initialize(IReadOnlyList<Vector2> loopCenterline, int maxActive, Dictionary<Material, Material> materialCache = null)
        {
            var single = new List<List<Vector2>>();
            if (loopCenterline != null && loopCenterline.Count >= 4)
            {
                var copy = new List<Vector2>(loopCenterline.Count);
                for (int i = 0; i < loopCenterline.Count; i++) copy.Add(loopCenterline[i]);
                single.Add(copy);
            }
            Initialize(single, maxActive, materialCache);
        }

        public void Initialize(IReadOnlyList<List<Vector2>> trafficRoutes, int maxActive, Dictionary<Material, Material> materialCache = null)
        {
            ClearPool();
            _routes.Clear();
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();

            if (trafficRoutes != null)
            {
                for (int r = 0; r < trafficRoutes.Count; r++)
                {
                    var src = trafficRoutes[r];
                    if (src == null || src.Count < 4) continue;
                    var lanePts = new List<Vec2>(src.Count);
                    float laneOffset = r == 1 ? 3.2f : 2.35f; // Wider outer ring highway lane
                    int n = src.Count;
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 p = src[i];
                        Vector2 next = src[(i + 1) % n];
                        Vector2 delta = next - p;
                        if (delta.sqrMagnitude < 0.0001f) continue;
                        Vector2 dir = delta.normalized;
                        Vector2 right = new Vector2(dir.y, -dir.x);
                        Vector2 lane = p + right * laneOffset;
                        lanePts.Add(new Vec2(lane.x, lane.y));
                    }
                    if (lanePts.Count >= 4)
                        _routes.Add(lanePts);
                }
            }

            if (_routes.Count == 0)
            {
                var fallback = new List<Vec2>(CityLayoutData.BuildRoundedLoopControlPoints(145f, 145f, 26f, 6));
                _routes.Add(fallback);
            }

            // Pre-allocate object pool of 16 lightweight vehicles distributed across all city loops
            const int poolSize = 16;
            Color[] colors =
            {
                new Color(0.90f, 0.92f, 0.94f), // Pearl white
                new Color(0.16f, 0.22f, 0.34f), // Midnight navy
                new Color(0.96f, 0.78f, 0.16f), // Novara taxi gold
                new Color(0.64f, 0.16f, 0.18f), // Crimson metallic
                new Color(0.72f, 0.75f, 0.78f), // Silver
                new Color(0.18f, 0.42f, 0.36f), // Emerald
                new Color(0.24f, 0.26f, 0.30f), // Graphite
                new Color(0.84f, 0.50f, 0.20f)  // Sunset copper
            };

            for (int i = 0; i < poolSize; i++)
            {
                int routeIdx = i % _routes.Count;
                var route = _routes[routeIdx];
                int carsOnRoute = Mathf.Max(1, (poolSize + _routes.Count - 1) / _routes.Count);
                int slotOnRoute = i / _routes.Count;
                int startWp = (slotOnRoute * Mathf.Max(1, route.Count / carsOnRoute)) % route.Count;

                // Faster highway cruise on outer ring (route 1), smoother urban pace inside city
                float baseSpeed = routeIdx == 1
                    ? 14.5f + (i % 4) * 1.4f
                    : 8.6f + (i % 4) * 0.95f;

                Color tint = colors[i % colors.Length];
                GameObject go;
                if (trafficCarPrefabs != null && trafficCarPrefabs.Length > 0 && trafficCarPrefabs[i % trafficCarPrefabs.Length] != null)
                {
                    go = Instantiate(trafficCarPrefabs[i % trafficCarPrefabs.Length], transform);
                    AssetGroundingUtility.FitHeightAndGround(go, 1.56f, 0.02f);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, tint, 0f, true, sharedCache);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(1.88f, 1.38f, 4.35f);
                    go.GetComponent<Renderer>().sharedMaterial = AssetGroundingUtility.CreateUrpLitMaterial(
                        $"Mat_TrafficCar_{i}", tint, 0.72f, 0.45f);
                }

                go.name = $"TrafficCar_{i:00}_R{routeIdx}";
                go.tag = "TrafficVehicle";

                var agent = new WaypointLoopAgent(route, startWp, baseSpeed);
                go.transform.position = new Vector3(agent.Position.X, 0.02f, agent.Position.Y);
                if (agent.Forward.LengthSquared > 0.01f)
                    go.transform.rotation = Quaternion.LookRotation(new Vector3(agent.Forward.X, 0f, agent.Forward.Y), Vector3.up);

                _pool.Add(new PooledCar { Go = go, Agent = agent, RouteIndex = routeIdx });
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

                // Stop at major urban intersections when signal is Red/Yellow (skip outer highway express loop)
                if (car.RouteIndex != 1)
                {
                    if (TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(0f, 145f), EastWestSignal, 8f)
                        || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(0f, -145f), EastWestSignal, 8f)
                        || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(145f, 0f), NorthSouthSignal, 8f)
                        || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(-145f, 0f), NorthSouthSignal, 8f)
                        || TrafficRules.ShouldStopAtSignal(car.Agent.Position, car.Agent.Forward, new Vec2(0f, 0f), NorthSouthSignal, 9f))
                    {
                        yield = true;
                    }
                }

                // Headway collision avoidance against other active vehicles
                if (!yield)
                {
                    float minHeadway = car.RouteIndex == 1 ? 11.5f : 8.8f;
                    for (int j = 0; j < _activeCount; j++)
                    {
                        if (i == j) continue;
                        if (TrafficRules.ShouldYieldForObstacle(car.Agent.Position, car.Agent.Forward, _pool[j].Agent.Position, minHeadway))
                        {
                            yield = true;
                            break;
                        }
                    }
                }

                car.Agent.Step(dt, yield);
                car.Go.transform.position = new Vector3(car.Agent.Position.X, 0.02f, car.Agent.Position.Y);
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
