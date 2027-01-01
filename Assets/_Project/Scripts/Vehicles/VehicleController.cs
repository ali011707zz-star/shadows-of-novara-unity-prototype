using System.Collections.Generic;
using UnityEngine;
using Novara.Audio;
using Novara.Core;
using Novara.Player;
using Novara.Simulation;

namespace Novara.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleController : MonoBehaviour
    {
        public static readonly List<VehicleController> AllDrivable = new List<VehicleController>();

        public static VehicleController FindNearest(Vector3 worldPos, float maxDistance = 5.5f)
        {
            VehicleController best = null;
            float bestSqr = maxDistance * maxDistance;
            for (int i = 0; i < AllDrivable.Count; i++)
            {
                VehicleController v = AllDrivable[i];
                if (v == null || !v.gameObject.activeInHierarchy) continue;
                float sqr = (v.transform.position - worldPos).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = v;
                }
            }
            return best;
        }

        [Header("Wheel Colliders (FL, FR, RL, RR)")]
        [SerializeField] private WheelCollider wheelFL;
        [SerializeField] private WheelCollider wheelFR;
        [SerializeField] private WheelCollider wheelRL;
        [SerializeField] private WheelCollider wheelRR;

        [Header("Visual Meshes (optional auto-bound by GLB node name)")]
        [SerializeField] private Transform visualFL;
        [SerializeField] private Transform visualFR;
        [SerializeField] private Transform visualRL;
        [SerializeField] private Transform visualRR;
        [SerializeField] private Transform steeringWheelMesh;
        [SerializeField] private Transform doorLeftMesh;
        [SerializeField] private Transform doorRightMesh;
        [SerializeField] private Transform driverSeatAnchor;
        [SerializeField] private Transform exitAnchorLeft;
        [SerializeField] private Light[] headlights;

        [Header("Tuning")]
        [SerializeField] private float maxMotorTorque = 520f;
        [SerializeField] private float maxBrakeTorque = 2400f;
        [SerializeField] private float maxSpeedKmh = 115f;
        [SerializeField] private float antiRollStiffness = 5200f;

        private Rigidbody _rb;
        private InputController _input;
        private AudioController _audio;
        private bool _playerInside;
        private bool _dormant;
        private int _currentGear = 1;
        private float _doorOpenTarget;
        private float _doorOpenCurrent;
        private Quaternion _doorLeftClosedRot = Quaternion.identity;
        private Quaternion _doorRightClosedRot = Quaternion.identity;
        private Quaternion _steerBaseRot = Quaternion.identity;

        public float SpeedKmh { get; private set; }
        public int CurrentGear => _currentGear;
        public float EngineRpm { get; private set; } = 900f;
        public bool PlayerInside => _playerInside;
        public bool IsDormant => _dormant;
        public Transform DriverSeatAnchor => driverSeatAnchor;
        public Vector3 DoorEntryWorldPosition => transform.TransformPoint(new Vector3(-1.62f, 0.0f, -0.10f));
        public Vector3 ExitWorldPosition => exitAnchorLeft != null
            ? exitAnchorLeft.position
            : transform.TransformPoint(new Vector3(-1.82f, 0.08f, -0.10f));

        private void OnEnable()
        {
            if (!AllDrivable.Contains(this))
                AllDrivable.Add(this);
        }

        private void OnDisable()
        {
            AllDrivable.Remove(this);
        }

        private void Awake()
        {
            EnsurePhysics();
            EnsureAnchors();
            AutoBindNamedParts();
            EnsureWheelColliders();
            ConfigureHeadlights();
            if (GetComponent<VehicleDashboardDisplay>() == null)
                gameObject.AddComponent<VehicleDashboardDisplay>();
            if (_dormant) ApplyDormantState(true);
        }

        private void EnsurePhysics()
        {
            if (_rb != null) return;
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) return;
            _rb.mass = 1480f;
            _rb.linearDamping = 0.06f;
            _rb.angularDamping = 0.45f;
            _rb.centerOfMass = new Vector3(0f, -0.35f, 0.05f);
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void Initialize(InputController input, AudioController audio, NovaraConfigAsset cfg)
        {
            EnsurePhysics();
            EnsureAnchors();
            AutoBindNamedParts();
            EnsureWheelColliders();
            ConfigureHeadlights();

            _input = input;
            _audio = audio;
            if (cfg != null)
            {
                if (_rb != null) _rb.mass = cfg.vehicleMassKg;
                maxMotorTorque = cfg.maxMotorTorqueNm;
                maxBrakeTorque = cfg.maxBrakeTorqueNm;
                maxSpeedKmh = cfg.maxSpeedKmh;
                antiRollStiffness = cfg.antiRollStiffness;
            }
            if (_dormant) ApplyDormantState(true);
        }

        public void SetDormant(bool dormant)
        {
            _dormant = dormant;
            ApplyDormantState(dormant);
        }

        private void ApplyDormantState(bool dormant)
        {
            EnsurePhysics();
            if (_rb != null)
            {
                if (dormant)
                {
                    if (!_rb.isKinematic)
                    {
                        _rb.linearVelocity = Vector3.zero;
                        _rb.angularVelocity = Vector3.zero;
                    }
                    _rb.isKinematic = true;
                }
                else
                {
                    _rb.isKinematic = false;
                }
            }
            if (wheelFL != null) wheelFL.enabled = !dormant;
            if (wheelFR != null) wheelFR.enabled = !dormant;
            if (wheelRL != null) wheelRL.enabled = !dormant;
            if (wheelRR != null) wheelRR.enabled = !dormant;
            if (dormant)
            {
                SpeedKmh = 0f;
                EngineRpm = 900f;
            }
        }

        public void SetDoorOpen(float open01) => _doorOpenTarget = Mathf.Clamp01(open01);

        public void SetPlayerInside(bool inside)
        {
            _playerInside = inside;
            if (inside)
            {
                if (_dormant) SetDormant(false);
                if (_audio != null) _audio.PlayEngineStart();
            }
            else
            {
                if (_audio != null) _audio.StopEngine();
                if (!_dormant) ApplyBrake(maxBrakeTorque * 0.65f);
            }
        }

        public void PulseDoorAnimation()
        {
            _doorOpenTarget = 1f;
            Invoke(nameof(CloseDoorTarget), 0.75f);
        }

        private void CloseDoorTarget() => _doorOpenTarget = 0f;

        public void SetHeadlightsEnabled(bool on)
        {
            if (headlights == null) return;
            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null) headlights[i].enabled = on;
            }
        }

        private void FixedUpdate()
        {
            if (_dormant) return;
            if (_rb == null) EnsurePhysics();
            if (_rb == null || _rb.isKinematic) return;
            float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            float throttle = _playerInside && _input != null ? _input.VehicleThrottle : 0f;
            float brake = _playerInside && _input != null ? _input.VehicleBrake : 0f;
            float steer = _playerInside && _input != null ? _input.VehicleSteer : 0f;
            bool handbrake = !_playerInside || (_input != null && _input.HandbrakeHeld);

            // Reverse when stationary/moving slow and holding brake
            float netDrive = throttle - (fwdSpeed < 1.2f ? brake * 0.65f : 0f);
            VehicleDrivetrainState dt = VehiclePhysicsMath.ComputeDrivetrain(fwdSpeed, netDrive, steer, _currentGear, maxSpeedKmh);
            _currentGear = dt.Gear;
            EngineRpm = dt.EngineRpm;
            SpeedKmh = Mathf.Abs(dt.SpeedKmh);

            if (wheelFL != null && wheelFR != null && wheelRL != null && wheelRR != null)
            {
                wheelFL.steerAngle = dt.SteerAngleDeg;
                wheelFR.steerAngle = dt.SteerAngleDeg;

                float driveTorque = Mathf.Clamp(dt.WheelTorqueNm, -maxMotorTorque, maxMotorTorque) * 1.1f;
                wheelRL.motorTorque = driveTorque;
                wheelRR.motorTorque = driveTorque;
                wheelFL.motorTorque = driveTorque * 0.35f;
                wheelFR.motorTorque = driveTorque * 0.35f;

                float bTorque = 0f;
                if (handbrake) bTorque = maxBrakeTorque;
                else if (brake > 0.05f && fwdSpeed > 1.2f) bTorque = brake * maxBrakeTorque;
                ApplyBrake(bTorque);

                ApplyAntiRoll(wheelFL, wheelFR);
                ApplyAntiRoll(wheelRL, wheelRR);
            }

            if (_playerInside && _audio != null)
                _audio.UpdateEngine(dt.EnginePitch, Mathf.Max(throttle, brake), handbrake && SpeedKmh > 14f);
        }

        private void Update()
        {
            if (!_dormant)
            {
                UpdateWheelVisual(wheelFL, visualFL);
                UpdateWheelVisual(wheelFR, visualFR);
                UpdateWheelVisual(wheelRL, visualRL);
                UpdateWheelVisual(wheelRR, visualRR);

                if (steeringWheelMesh != null && wheelFL != null)
                    steeringWheelMesh.localRotation = _steerBaseRot * Quaternion.Euler(0f, 0f, -wheelFL.steerAngle * 3.0f);
            }

            _doorOpenCurrent = Mathf.MoveTowards(_doorOpenCurrent, _doorOpenTarget, Time.deltaTime * 3.8f);
            // Front-hinged glTF doors extend toward -Z; in Unity left-handed coords +Y swings Door_L outward (-X)
            if (doorLeftMesh != null)
                doorLeftMesh.localRotation = _doorLeftClosedRot * Quaternion.Euler(0f, 62f * _doorOpenCurrent, 0f);
            if (doorRightMesh != null)
                doorRightMesh.localRotation = _doorRightClosedRot * Quaternion.Euler(0f, -62f * _doorOpenCurrent, 0f);
        }

        private void ApplyBrake(float torque)
        {
            if (wheelFL != null) wheelFL.brakeTorque = torque;
            if (wheelFR != null) wheelFR.brakeTorque = torque;
            if (wheelRL != null) wheelRL.brakeTorque = torque;
            if (wheelRR != null) wheelRR.brakeTorque = torque;
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
        {
            float travelL = 1f, travelR = 1f;
            bool gL = left.GetGroundHit(out WheelHit hitL);
            if (gL) travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            bool gR = right.GetGroundHit(out WheelHit hitR);
            if (gR) travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;

            float force = VehiclePhysicsMath.ComputeAntiRollForce(travelL, travelR, antiRollStiffness);
            if (gL) _rb.AddForceAtPosition(left.transform.up * -force, left.transform.position);
            if (gR) _rb.AddForceAtPosition(right.transform.up * force, right.transform.position);
        }

        private static void UpdateWheelVisual(WheelCollider wc, Transform vis)
        {
            if (wc == null || vis == null || !wc.enabled) return;
            wc.GetWorldPose(out Vector3 pos, out Quaternion rot);
            vis.SetPositionAndRotation(pos, rot);
        }

        private void EnsureAnchors()
        {
            if (driverSeatAnchor == null)
            {
                var seat = new GameObject("DriverSeatAnchor").transform;
                seat.SetParent(transform, false);
                seat.localPosition = new Vector3(-0.36f, 0.30f, -0.06f);
                driverSeatAnchor = seat;
            }
            if (exitAnchorLeft == null)
            {
                var exit = new GameObject("ExitAnchorLeft").transform;
                exit.SetParent(transform, false);
                exit.localPosition = new Vector3(-1.82f, 0.08f, -0.10f);
                exitAnchorLeft = exit;
            }
        }

        private void AutoBindNamedParts()
        {
            var all = GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                string n = t.name;
                if (visualFL == null && n == "Wheel_FL") visualFL = t;
                else if (visualFR == null && n == "Wheel_FR") visualFR = t;
                else if (visualRL == null && n == "Wheel_RL") visualRL = t;
                else if (visualRR == null && n == "Wheel_RR") visualRR = t;
                else if (steeringWheelMesh == null && n == "Steering_Wheel") { steeringWheelMesh = t; _steerBaseRot = t.localRotation; }
                else if (doorLeftMesh == null && (n == "Door_L" || n == "Door_FL")) { doorLeftMesh = t; _doorLeftClosedRot = t.localRotation; }
                else if (doorRightMesh == null && (n == "Door_R" || n == "Door_FR")) { doorRightMesh = t; _doorRightClosedRot = t.localRotation; }
            }
        }

        private Vector3 ResolveWheelPos(Transform vis, Vector3 fallback)
        {
            if (vis == null) return fallback;
            Vector3 lp = transform.InverseTransformPoint(vis.position);
            lp.y = Mathf.Clamp(lp.y, 0.32f, 0.42f);
            return lp;
        }

        private void EnsureWheelColliders()
        {
            if (wheelFL != null) return;
            var root = new GameObject("WheelColliders").transform;
            root.SetParent(transform, false);
            wheelFL = CreateWheel(root, "WC_FL", ResolveWheelPos(visualFL, new Vector3(-0.82f, 0.36f, 1.32f)));
            wheelFR = CreateWheel(root, "WC_FR", ResolveWheelPos(visualFR, new Vector3(0.82f, 0.36f, 1.32f)));
            wheelRL = CreateWheel(root, "WC_RL", ResolveWheelPos(visualRL, new Vector3(-0.82f, 0.36f, -1.32f)));
            wheelRR = CreateWheel(root, "WC_RR", ResolveWheelPos(visualRR, new Vector3(0.82f, 0.36f, -1.32f)));
        }

        private static WheelCollider CreateWheel(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var wc = go.AddComponent<WheelCollider>();
            wc.mass = 24f;
            wc.radius = 0.35f;
            wc.suspensionDistance = 0.22f;
            wc.suspensionSpring = new JointSpring { spring = 34000f, damper = 4400f, targetPosition = 0.5f };
            wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.38f, extremumValue = 1.2f, asymptoteSlip = 0.8f, asymptoteValue = 0.6f, stiffness = 1.25f };
            wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.25f, extremumValue = 1.3f, asymptoteSlip = 0.55f, asymptoteValue = 0.8f, stiffness = 1.35f };
            return wc;
        }

        private void ConfigureHeadlights()
        {
            if (headlights != null && headlights.Length > 0) return;
            var lGo = new GameObject("HeadlightLeft");
            lGo.transform.SetParent(transform, false);
            lGo.transform.localPosition = new Vector3(-0.62f, 0.62f, 2.05f);
            var hl = lGo.AddComponent<Light>();
            hl.type = LightType.Spot;
            hl.range = 24f;
            hl.spotAngle = 58f;
            hl.intensity = 4.2f;
            hl.color = new Color(1.0f, 0.96f, 0.88f);
            hl.shadows = LightShadows.None;
            hl.enabled = false;

            var rGo = new GameObject("HeadlightRight");
            rGo.transform.SetParent(transform, false);
            rGo.transform.localPosition = new Vector3(0.62f, 0.62f, 2.05f);
            var hr = rGo.AddComponent<Light>();
            hr.type = LightType.Spot;
            hr.range = 24f;
            hr.spotAngle = 58f;
            hr.intensity = 4.2f;
            hr.color = new Color(1.0f, 0.96f, 0.88f);
            hr.shadows = LightShadows.None;
            hr.enabled = false;

            headlights = new[] { hl, hr };
        }
    }
}
