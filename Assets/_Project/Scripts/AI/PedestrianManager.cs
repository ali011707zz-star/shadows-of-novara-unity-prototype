using System.Collections.Generic;
using UnityEngine;
using Novara.Core;
using Novara.Simulation;

namespace Novara.AI
{
    public sealed class PedestrianManager : MonoBehaviour
    {
        [SerializeField] private GameObject[] pedestrianPrefabs;
        [SerializeField] private RuntimeAnimatorController[] pedestrianControllers;

        private readonly List<PooledPed> _pool = new List<PooledPed>();
        private int _activeCount = 5;
        private Transform _heroVehicleTransform;

        public int ActivePedestrianCount { get; private set; }

        private sealed class PooledPed
        {
            public GameObject Go;
            public Animator Anim;
            public WaypointLoopAgent Agent;
            public float GroundOffsetY;
            public float WalkSpeed;
        }

        private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
        private float _sidewalkY = 0.15f;

        public void SetPedestrianPrefabs(GameObject[] prefabs) => pedestrianPrefabs = prefabs;
        public void SetPedestrianControllers(RuntimeAnimatorController[] controllers) => pedestrianControllers = controllers;
        public void SetYieldVehicle(Transform vehicleTransform) => _heroVehicleTransform = vehicleTransform;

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
                int prefabIdx = pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 ? (i % pedestrianPrefabs.Length) : 0;
                GameObject go;
                float groundOffset = 0f;
                if (pedestrianPrefabs != null && pedestrianPrefabs.Length > 0 && pedestrianPrefabs[prefabIdx] != null)
                {
                    go = Instantiate(pedestrianPrefabs[prefabIdx], transform);
                    go.transform.position = Vector3.zero;
                    AssetGroundingUtility.FitHeightAndGround(go, 1.72f, 0f);
                    groundOffset = go.transform.position.y;
                    AssetGroundingUtility.EnableGpuInstancingAndCollectEmissives(go, null, Color.white, 0f, true, sharedCache);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.transform.SetParent(transform, false);
                    go.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
                    groundOffset = 0.85f;
                }
                go.name = $"Pedestrian_{i}";
                go.tag = "Pedestrian";

                var anim = go.GetComponentInChildren<Animator>();
                if (anim != null && pedestrianControllers != null && pedestrianControllers.Length > 0)
                {
                    var ctrl = pedestrianControllers[prefabIdx % pedestrianControllers.Length];
                    if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                }

                float walkSpeed = 1.25f + (i % 3) * 0.22f;
                var agent = new WaypointLoopAgent(route, i % route.Length, walkSpeed);
                go.transform.position = new Vector3(agent.Position.X, _sidewalkY + groundOffset, agent.Position.Y);
                if (anim != null && anim.runtimeAnimatorController != null)
                    anim.SetFloat(AnimSpeedHash, 1.0f);

                _pool.Add(new PooledPed { Go = go, Anim = anim, Agent = agent, GroundOffsetY = groundOffset, WalkSpeed = walkSpeed });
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
            bool checkVehicle = _heroVehicleTransform != null;
            Vector3 vehPos = checkVehicle ? _heroVehicleTransform.position : Vector3.zero;
            for (int i = 0; i < _activeCount; i++)
            {
                var p = _pool[i];
                bool yielding = false;
                if (checkVehicle)
                {
                    float dx = vehPos.x - p.Agent.Position.X;
                    float dz = vehPos.z - p.Agent.Position.Y;
                    if (dx * dx + dz * dz < 22f) yielding = true;
                }

                p.Agent.Step(dt, yielding);
                p.Go.transform.position = new Vector3(p.Agent.Position.X, _sidewalkY + p.GroundOffsetY, p.Agent.Position.Y);
                if (!yielding && p.Agent.Forward.LengthSquared > 0.01f)
                {
                    Vector3 fwd = new Vector3(p.Agent.Forward.X, 0f, p.Agent.Forward.Y);
                    p.Go.transform.rotation = Quaternion.Slerp(
                        p.Go.transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), dt * 5f);
                }
                if (p.Anim != null && p.Anim.runtimeAnimatorController != null)
                    p.Anim.SetFloat(AnimSpeedHash, yielding ? 0f : 1f, 0.12f, dt);
            }
        }
    }
}
