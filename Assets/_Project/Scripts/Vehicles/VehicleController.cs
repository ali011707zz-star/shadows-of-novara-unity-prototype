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
        [SerializeField] private float maxMotorTorque = 2100f;
        [SerializeField] private float maxBrakeTorque = 3600f;
        [SerializeField] private float maxSpeedKmh = 165f;
        [SerializeField] private float antiRollStiffness = 6200f;

        private Rigidbody _rb;
        private InputController _input;
        private AudioController _audio;
        private Material _brakeLightMat;
        private bool _playerInside;
        private bool _brakingVisual;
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
        public Transform DriverSeatAnchor => driverSeatAnchor;
        public Vector3 ExitWorldPosition => exitAnchorLeft != null
            ? exitAnchorLeft.position
            : transform.position - transform.right * 2.15f + Vector3.up * 0.2f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = 1440f;
            _rb.linearDamping = 0.04f;
            _rb.angularDamping = 0.42f;
            _rb.centerOfMass = new Vector3(0f, -0.38f, 0.08f);
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            EnsureAnchors();
            AutoBindNamedParts();
            EnsureWheelColliders();
            ConfigureHeadlights();
            EnsureBrakeLightBar();
        }

        public void Initialize(InputController input, AudioController audio, NovaraConfigAsset cfg)
        {
            _input = input;
            _audio = audio;
            if (cfg != null)
            {
                _rb.mass = cfg.vehicleMassKg;
                maxMotorTorque = Mathf.Max(1600f, cfg.maxMotorTorqueNm);
                maxBrakeTorque = Mathf.Max(2800f, cfg.maxBrakeTorqueNm);
                maxSpeedKmh = Mathf.Max(140f, cfg.maxSpeedKmh);
                antiRollStiffness = cfg.antiRollStiffness;
            }
        }

        public void SetPlayerInside(bool inside)
        {
            _playerInside = inside;
            _doorOpenTarget = 0f;
            if (inside)
            {
                if (_audio != null) _audio.PlayEngineStart();
            }
            else
            {
                if (_audio != null) _audio.StopEngine();
                ApplyBrake(maxBrakeTorque * 0.65f);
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
            float fwdSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
            float throttle = _playerInside && _input != null ? _input.VehicleThrottle : 0f;
            float brake = _playerInside && _input != null ? _input.VehicleBrake : 0f;
            float steer = _playerInside && _input != null ? _input.VehicleSteer : 0f;
            bool handbrake = !_playerInside || (_input != null && _input.HandbrakeHeld);

            // Reverse smoothly when stationary/moving slowly and holding brake
            float netDrive = throttle - (fwdSpeed < 1.5f ? brake * 0.70f : 0f);
            VehicleDrivetrainState dt = VehiclePhysicsMath.ComputeDrivetrain(fwdSpeed, netDrive, steer, _currentGear, maxSpeedKmh);
            _currentGear = dt.Gear;
            EngineRpm = dt.EngineRpm;
            SpeedKmh = Mathf.Abs(dt.SpeedKmh);

            if (wheelFL != null && wheelFR != null && wheelRL != null && wheelRR != null)
            {
                wheelFL.steerAngle = dt.SteerAngleDeg;
                wheelFR.steerAngle = dt.SteerAngleDeg;

                float driveTorque = Mathf.Clamp(dt.WheelTorqueNm, -maxMotorTorque, maxMotorTorque);
                // AWD-biased sporty balance (65% rear / 35% front) for crisp acceleration & stability
                wheelRL.motorTorque = driveTorque * 0.65f;
                wheelRR.motorTorque = driveTorque * 0.65f;
                wheelFL.motorTorque = driveTorque * 0.35f;
                wheelFR.motorTorque = driveTorque * 0.35f;

                float bTorque = 0f;
                bool isDrifting = _playerInside && handbrake && SpeedKmh > 18f;
                if (handbrake)
                {
                    wheelRL.brakeTorque = maxBrakeTorque;
                    wheelRR.brakeTorque = maxBrakeTorque;
                    wheelFL.brakeTorque = _playerInside ? 0f : maxBrakeTorque * 0.6f;
                    wheelFR.brakeTorque = _playerInside ? 0f : maxBrakeTorque * 0.6f;
                }
                else
                {
                    if (brake > 0.05f && fwdSpeed > 1.2f) bTorque = brake * maxBrakeTorque;
                    ApplyBrake(bTorque);
                }

                // Dynamic rear grip for smooth street drifting on handbrake
                float rearStiff = isDrifting ? 0.62f : 1.48f;
                SetSidewaysStiffness(wheelRL, rearStiff);
                SetSidewaysStiffness(wheelRR, rearStiff);

                // Subtle aerodynamic downforce at highway speeds for planted stability
                if (SpeedKmh > 60f)
                {
                    float downforce = (SpeedKmh - 60f) * 14f;
                    _rb.AddForce(-transform.up * downforce);
                }

                ApplyAntiRoll(wheelFL, wheelFR);
                ApplyAntiRoll(wheelRL, wheelRR);
                _brakingVisual = _playerInside && (brake > 0.1f || handbrake);
            }

            if (_playerInside && _audio != null)
                _audio.UpdateEngine(dt.EnginePitch, Mathf.Max(throttle, brake), handbrake && SpeedKmh > 14f);
        }

        private void Update()
        {
            UpdateWheelVisual(wheelFL, visualFL);
            UpdateWheelVisual(wheelFR, visualFR);
            UpdateWheelVisual(wheelRL, visualRL);
            UpdateWheelVisual(wheelRR, visualRR);

            if (steeringWheelMesh != null && wheelFL != null)
                steeringWheelMesh.localRotation = _steerBaseRot * Quaternion.Euler(0f, 0f, -wheelFL.steerAngle * 3.0f);

            _doorOpenCurrent = Mathf.MoveTowards(_doorOpenCurrent, _doorOpenTarget, Time.deltaTime * 3.2f);
            if (doorLeftMesh != null)
                doorLeftMesh.localRotation = _doorLeftClosedRot * Quaternion.Euler(0f, -58f * _doorOpenCurrent, 0f);
            if (doorRightMesh != null)
                doorRightMesh.localRotation = _doorRightClosedRot * Quaternion.Euler(0f, 58f * _doorOpenCurrent, 0f);

            if (_brakeLightMat != null && _brakeLightMat.HasProperty("_EmissionColor"))
            {
                Color emit = _brakingVisual
                    ? new Color(2.4f, 0.12f, 0.08f)
                    : new Color(0.28f, 0.02f, 0.02f);
                _brakeLightMat.EnableKeyword("_EMISSION");
                _brakeLightMat.SetColor("_EmissionColor", emit);
            }
        }

        private static void SetSidewaysStiffness(WheelCollider wc, float stiffness)
        {
            if (wc == null) return;
            var curve = wc.sidewaysFriction;
            if (Mathf.Abs(curve.stiffness - stiffness) > 0.01f)
            {
                curve.stiffness = stiffness;
                wc.sidewaysFriction = curve;
            }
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
            if (wc == null || vis == null) return;
            wc.GetWorldPose(out Vector3 pos, out Quaternion rot);
            vis.SetPositionAndRotation(pos, rot);
        }

        private void EnsureAnchors()
        {
            if (driverSeatAnchor == null)
            {
                var seat = new GameObject("DriverSeatAnchor").transform;
                seat.SetParent(transform, false);
                seat.localPosition = new Vector3(-0.34f, 0.36f, -0.08f);
                driverSeatAnchor = seat;
            }
            if (exitAnchorLeft == null)
            {
                var exit = new GameObject("ExitAnchorLeft").transform;
                exit.SetParent(transform, false);
                exit.localPosition = new Vector3(-2.15f, 0.25f, 0.0f);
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

        private void EnsureWheelColliders()
        {
            if (wheelFL != null) return;
            var root = new GameObject("WheelColliders").transform;
            root.SetParent(transform, false);
            wheelFL = CreateWheel(root, "WC_FL", new Vector3(-0.82f, 0.36f, 1.32f));
            wheelFR = CreateWheel(root, "WC_FR", new Vector3(0.82f, 0.36f, 1.32f));
            wheelRL = CreateWheel(root, "WC_RL", new Vector3(-0.82f, 0.36f, -1.32f));
            wheelRR = CreateWheel(root, "WC_RR", new Vector3(0.82f, 0.36f, -1.32f));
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
            wc.suspensionSpring = new JointSpring { spring = 36000f, damper = 4600f, targetPosition = 0.5f };
            wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.38f, extremumValue = 1.35f, asymptoteSlip = 0.8f, asymptoteValue = 0.72f, stiffness = 1.45f };
            wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.25f, extremumValue = 1.35f, asymptoteSlip = 0.55f, asymptoteValue = 0.82f, stiffness = 1.48f };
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
            hl.range = 32f;
            hl.spotAngle = 62f;
            hl.intensity = 4.6f;
            hl.color = new Color(1.0f, 0.96f, 0.88f);
            hl.shadows = LightShadows.None;
            hl.enabled = false;

            var rGo = new GameObject("HeadlightRight");
            rGo.transform.SetParent(transform, false);
            rGo.transform.localPosition = new Vector3(0.62f, 0.62f, 2.05f);
            var hr = rGo.AddComponent<Light>();
            hr.type = LightType.Spot;
            hr.range = 32f;
            hr.spotAngle = 62f;
            hr.intensity = 4.6f;
            hr.color = new Color(1.0f, 0.96f, 0.88f);
            hr.shadows = LightShadows.None;
            hr.enabled = false;

            headlights = new[] { hl, hr };
        }

        private void EnsureBrakeLightBar()
        {
            if (_brakeLightMat != null) return;
            _brakeLightMat = AssetGroundingUtility.CreateUrpLitMaterial(
                "Mat_HeroBrakeLights", new Color(0.75f, 0.05f, 0.05f), 0.7f, 0.1f);
            var barL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barL.name = "BrakeLight_L";
            barL.transform.SetParent(transform, false);
            barL.transform.localPosition = new Vector3(-0.56f, 0.74f, -2.06f);
            barL.transform.localScale = new Vector3(0.42f, 0.10f, 0.06f);
            barL.GetComponent<Renderer>().sharedMaterial = _brakeLightMat;
            barL.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(barL.GetComponent<Collider>());

            var barR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barR.name = "BrakeLight_R";
            barR.transform.SetParent(transform, false);
            barR.transform.localPosition = new Vector3(0.56f, 0.74f, -2.06f);
            barR.transform.localScale = new Vector3(0.42f, 0.10f, 0.06f);
            barR.GetComponent<Renderer>().sharedMaterial = _brakeLightMat;
            barR.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(barR.GetComponent<Collider>());
        }
    }
}
