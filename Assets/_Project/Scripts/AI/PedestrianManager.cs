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
        private int _activeCount = 5;

        public int ActivePedestrianCount { get; private set; }

        private sealed class PooledPed
        {
            public GameObject Go;
            public Animator Anim;
            public WaypointLoopAgent Agent;
        }

        private float _sidewalkY = 0.15f;

        public void SetPedestrianPrefabs(GameObject[] prefabs) => pedestrianPrefabs = prefabs;

        public void Initialize(int maxActive, Dictionary<Material, Material> materialCache = null,
            float sidewalkSurfaceY = 0.15f, Vec2[][] customRoutes = null)
        {
            ClearPool();
            _sidewalkY = sidewalkSurfaceY;
            var sharedCache = materialCache ?? new Dictionary<Material, Material>();

            Vec2[][] routes = customRoutes ?? new[]
            {
                new[] { new Vec2(-36f, 14f), new Vec2(-13f, 14f), new Vec2(-13f, 32f), new Vec2(-36f, 32f) },
                new[] { new Vec2(12f, -8.5f), new Vec2(44f, -8.5f), new Vec2(44f, -11.5f), new Vec2(12f, -11.5f) },
                new[] { new Vec2(-44f, -8.5f), new Vec2(-12f, -8.5f), new Vec2(-12f, -20f), new Vec2(-44f, -20f) }
            };

            const int poolSize = 10;
            for (int i = 0; i < poolSize; i++)
            {
                Vec2[] route = routes[i % routes.Length];
                GameObject go;
                if (pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 && pedestrianPrefabs[i % pedestrianPrefabs.Length] != null)
                {
                    go = Instantiate(pedestrianPrefabs[i % pedestrianPrefabs.Length], transform);
                    AssetGroundingUtility.FitHeightAndGround(go, 1.72f, _sidewalkY);
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, Color.white, 0f, true, sharedCache);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
                }
                go.name = $"Pedestrian_{i}";
                go.tag = "Pedestrian";

                var anim = go.GetComponentInChildren<Animator>();
                var agent = new WaypointLoopAgent(route, i % route.Length, 1.25f + (i % 3) * 0.22f);
                go.transform.position = new Vector3(agent.Position.X, _sidewalkY, agent.Position.Y);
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
                p.Go.transform.position = new Vector3(p.Agent.Position.X, _sidewalkY, p.Agent.Position.Y);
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
