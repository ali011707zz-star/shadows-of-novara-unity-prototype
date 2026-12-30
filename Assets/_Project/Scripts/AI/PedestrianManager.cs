using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.AI
{
    public sealed class PedestrianManager : MonoBehaviour
    {
        [SerializeField] private GameObject[] pedestrianPrefabs;

        private readonly List<PooledPed> _pool = new List<PooledPed>();
        private int _activeCount = 12;

        public int ActivePedestrianCount { get; private set; }

        private sealed class PooledPed
        {
            public GameObject Go;
            public Animator Anim;
            public WaypointLoopAgent Agent;
        }

        public void SetPedestrianPrefabs(GameObject[] prefabs) => pedestrianPrefabs = prefabs;

        public void Initialize(int maxActive, Dictionary<Material, Material> materialCache = null, IReadOnlyList<Vec2[]> sidewalkRoutes = null)
        {
            ClearPool();
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();

            IReadOnlyList<Vec2[]> routes = sidewalkRoutes;
            if (routes == null || routes.Count == 0)
            {
                routes = new[]
                {
                    new[] { new Vec2(-86f, 22f), new Vec2(-22f, 22f), new Vec2(-22f, 84f), new Vec2(-86f, 84f) },
                    new[] { new Vec2(22f, -15f), new Vec2(126f, -15f), new Vec2(126f, -24f), new Vec2(22f, -24f) },
                    new[] { new Vec2(292f, -180f), new Vec2(292f, 180f), new Vec2(302f, 180f), new Vec2(302f, -180f) }
                };
            }

            const int poolSize = 24;
            for (int i = 0; i < poolSize; i++)
            {
                Vec2[] route = routes[i % routes.Count];
                GameObject go;
                if (pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 && pedestrianPrefabs[i % pedestrianPrefabs.Length] != null)
                {
                    go = Instantiate(pedestrianPrefabs[i % pedestrianPrefabs.Length], transform);
                    AssetGroundingUtility.FitHeightAndGround(go, 1.72f, 0.16f);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, Color.white, 0f, true, sharedCache);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
                }

                go.name = $"Pedestrian_{i:00}";
                go.tag = "Pedestrian";
                var anim = go.GetComponentInChildren<Animator>();
                int startWp = (i / routes.Count) % route.Length;
                float walkSpeed = 1.25f + (i % 4) * 0.22f;
                var agent = new WaypointLoopAgent(route, startWp, walkSpeed);
                go.transform.position = new Vector3(agent.Position.X, 0.16f, agent.Position.Y);
                _pool.Add(new PooledPed { Go = go, Anim = anim, Agent = agent });
            }

            ApplyActiveCap(maxActive);
        }

        public void ApplyActiveCap(int maxActive)
        {
            _activeCount = Mathf.Clamp(maxActive, 0, _pool.Count);
            ActivePedestrianCount = _activeCount;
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
            for (int i = 0; i < _activeCount; i++)
            {
                var p = _pool[i];
                p.Agent.Step(dt, false);
                p.Go.transform.position = new Vector3(p.Agent.Position.X, 0.16f, p.Agent.Position.Y);
                if (p.Agent.Forward.LengthSquared > 0.01f)
                {
                    Vector3 fwd = new Vector3(p.Agent.Forward.X, 0f, p.Agent.Forward.Y);
                    p.Go.transform.rotation = Quaternion.Slerp(
                        p.Go.transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), dt * 5f);
                }
            }
        }
    }
}
