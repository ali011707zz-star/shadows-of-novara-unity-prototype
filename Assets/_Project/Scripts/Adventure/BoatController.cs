using System.Collections.Generic;
using UnityEngine;
using Novara.Player;

namespace Novara.Adventure
{
    /// <summary>
    /// Wave-synced wooden coastal boat & drivable sailboat controller.
    /// Uses the exact CoastalWorldMath.SampleWaveHeight formula matching CoastalWater.shader
    /// so hulls heave, pitch, and roll realistically on the shimmering turquoise bay.
    /// </summary>
    public sealed class BoatController : MonoBehaviour
    {
        public static readonly List<BoatController> AllBoats = new List<BoatController>();

        [SerializeField] private bool bobbingOnly;
        [SerializeField] private float maxForwardSpeed = 13.5f;
        [SerializeField] private float maxReverseSpeed = 4.2f;
        [SerializeField] private float acceleration = 6.2f;
        [SerializeField] private float turnRateDeg = 54f;
        [SerializeField] private float waterlineOffset = -0.06f;
        [SerializeField] private float hullHalfLength = 2.9f;
        [SerializeField] private float hullHalfWidth = 1.15f;
        [SerializeField] private Transform helmSeatAnchor;
        [SerializeField] private Transform sailTransform;

        private InputController _input;
        private float _forwardSpeed;
        private float _yawDeg;
        private float _smoothY;
        private float _smoothPitch;
        private float _smoothRoll;
        private float _phaseOffset;
        private bool _playerInside;
        private Vector3 _basePos;

        public bool BobbingOnly => bobbingOnly;
        public bool PlayerInside => _playerInside;
        public float SpeedKmh => Mathf.Abs(_forwardSpeed) * 3.6f;
        public float SpeedKnots => Mathf.Abs(_forwardSpeed) * 1.94384f;
        public Transform HelmSeatAnchor => helmSeatAnchor != null ? helmSeatAnchor : transform;

        public Vector3 ExitWorldPosition
        {
            get
            {
                // If moored near Main Pier, put player cleanly onto the pier deck!
                float dxPier = Mathf.Abs(transform.position.x - CoastalWorldMath.MainPierX);
                if (dxPier < 9.5f && transform.position.z <= CoastalWorldMath.MainPierStartZ + 1f
                    && transform.position.z >= CoastalWorldMath.MainPierEndZ - 3.5f)
                {
                    float pz = Mathf.Clamp(transform.position.z, CoastalWorldMath.MainPierEndZ + 1.5f, CoastalWorldMath.MainPierStartZ - 1.5f);
                    return new Vector3(CoastalWorldMath.MainPierX, CoastalWorldMath.MainPierDeckY + 0.12f, pz);
                }
                // Otherwise place player safely on dry sand/quay closest to boat if near shore, else back on main pier
                float hHere = CoastalWorldMath.SampleHeight(transform.position.x, transform.position.z);
                if (hHere > 0.3f)
                    return new Vector3(transform.position.x, hHere + 0.15f, transform.position.z);
                return new Vector3(CoastalWorldMath.MainPierX, CoastalWorldMath.MainPierDeckY + 0.15f, CoastalWorldMath.MainPierEndZ + 4.5f);
            }
        }

        public static BoatController FindNearest(Vector3 worldPos, float maxDist = 8.5f)
        {
            BoatController best = null;
            float bestD2 = maxDist * maxDist;
            for (int i = 0; i < AllBoats.Count; i++)
            {
                BoatController b = AllBoats[i];
                if (b == null || b.bobbingOnly || !b.gameObject.activeInHierarchy) continue;
                Vector3 delta = b.transform.position - worldPos;
                delta.y = 0f;
                float d2 = delta.sqrMagnitude;
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    best = b;
                }
            }
            return best;
        }

        public void Configure(bool decorativeBobbingOnly, Transform helmAnchor, Transform sail, float yawDeg)
        {
            bobbingOnly = decorativeBobbingOnly;
            helmSeatAnchor = helmAnchor;
            sailTransform = sail;
            _yawDeg = yawDeg;
            _basePos = transform.position;
            _smoothY = transform.position.y;
            _phaseOffset = (transform.position.x * 0.17f + transform.position.z * 0.23f);
            if (!AllBoats.Contains(this)) AllBoats.Add(this);
        }

        public void Initialize(InputController input)
        {
            _input = input;
            _yawDeg = transform.eulerAngles.y;
            _basePos = transform.position;
            _smoothY = transform.position.y;
        }

        public void SetPlayerInside(bool inside)
        {
            _playerInside = inside;
            if (!inside) _forwardSpeed *= 0.25f;
        }

        private void OnEnable()
        {
            if (!AllBoats.Contains(this)) AllBoats.Add(this);
        }

        private void OnDisable()
        {
            AllBoats.Remove(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (!bobbingOnly && _playerInside && _input != null)
            {
                float throttle = _input.VehicleThrottle - _input.VehicleBrake;
                if (_input.HandbrakeHeld) throttle = 0f;

                if (Mathf.Abs(throttle) > 0.02f)
                {
                    float target = throttle > 0f ? throttle * maxForwardSpeed : throttle * maxReverseSpeed;
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, target, acceleration * dt);
                }
                else
                {
                    float drag = _input.HandbrakeHeld ? 7.5f : 2.2f;
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, drag * dt);
                }

                float steer = _input.VehicleSteer;
                float steerScale = Mathf.Lerp(0.55f, 1.0f, Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 4.5f));
                float dirSign = _forwardSpeed < -0.5f ? -1f : 1f;
                _yawDeg = (_yawDeg + steer * dirSign * turnRateDeg * steerScale * dt) % 360f;

                Quaternion yawRot = Quaternion.Euler(0f, _yawDeg, 0f);
                Vector3 fwd = yawRot * Vector3.forward;
                Vector3 candidate = transform.position + fwd * (_forwardSpeed * dt);

                // Keep boat safely inside navigable world bounds and prevent climbing onto quay/land/islands
                candidate.x = Mathf.Clamp(candidate.x, -CoastalWorldMath.WorldHalfExtent + 45f, CoastalWorldMath.WorldHalfExtent - 45f);
                candidate.z = Mathf.Clamp(candidate.z, -CoastalWorldMath.WorldHalfExtent + 45f, CoastalWorldMath.WorldHalfExtent - 45f);

                float seabed = CoastalWorldMath.SampleHeight(candidate.x, candidate.z);
                if (seabed < -0.75f)
                {
                    _basePos = new Vector3(candidate.x, CoastalWorldMath.SeaLevel, candidate.z);
                }
                else
                {
                    // Gentle hull bounce off shallow rocks/quay
                    _forwardSpeed *= -0.25f;
                }

                // Subtle sail billowing when wind fills canvas
                if (sailTransform != null)
                {
                    float billow = 1.0f + Mathf.Sin(t * 2.2f) * 0.04f + Mathf.Clamp01(_forwardSpeed / maxForwardSpeed) * 0.14f;
                    sailTransform.localScale = new Vector3(billow, 1f, billow);
                }
            }
            else if (!bobbingOnly)
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, 3.0f * dt);
                if (sailTransform != null)
                    sailTransform.localScale = Vector3.Lerp(sailTransform.localScale, Vector3.one, dt * 3f);
            }

            // Sample exact CoastalWater wave height at center, bow, stern, port, starboard
            float px = bobbingOnly ? _basePos.x : transform.position.x;
            float pz = bobbingOnly ? _basePos.z : transform.position.z;
            if (!bobbingOnly) { px = _basePos.x; pz = _basePos.z; }

            Quaternion yq = Quaternion.Euler(0f, _yawDeg, 0f);
            Vector3 fDir = yq * Vector3.forward;
            Vector3 rDir = yq * Vector3.right;

            float dC = CoastalWorldMath.SampleShoreDepth01(px, pz);
            float hC = CoastalWorldMath.SampleWaveHeight(px, pz, t + _phaseOffset, dC);
            float hBow = CoastalWorldMath.SampleWaveHeight(px + fDir.x * hullHalfLength, pz + fDir.z * hullHalfLength, t + _phaseOffset, dC);
            float hStn = CoastalWorldMath.SampleWaveHeight(px - fDir.x * hullHalfLength, pz - fDir.z * hullHalfLength, t + _phaseOffset, dC);
            float hPrt = CoastalWorldMath.SampleWaveHeight(px - rDir.x * hullHalfWidth, pz - rDir.z * hullHalfWidth, t + _phaseOffset, dC);
            float hStb = CoastalWorldMath.SampleWaveHeight(px + rDir.x * hullHalfWidth, pz + rDir.z * hullHalfWidth, t + _phaseOffset, dC);

            float targetY = CoastalWorldMath.SeaLevel + hC + waterlineOffset;
            float targetPitch = Mathf.Atan2(hStn - hBow, hullHalfLength * 2f) * Mathf.Rad2Deg * 1.45f;
            float targetRoll = Mathf.Atan2(hPrt - hStb, hullHalfWidth * 2f) * Mathf.Rad2Deg * 1.35f;

            // Gentle banking tilt while turning under sail
            if (!bobbingOnly && _playerInside && _input != null)
                targetRoll -= _input.VehicleSteer * Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 9f) * 7.5f;

            _smoothY = Mathf.Lerp(_smoothY, targetY, Mathf.Clamp01(dt * 6f));
            _smoothPitch = Mathf.Lerp(_smoothPitch, Mathf.Clamp(targetPitch, -12f, 12f), Mathf.Clamp01(dt * 5f));
            _smoothRoll = Mathf.Lerp(_smoothRoll, Mathf.Clamp(targetRoll, -15f, 15f), Mathf.Clamp01(dt * 5f));

            transform.position = new Vector3(px, _smoothY, pz);
            transform.rotation = Quaternion.Euler(_smoothPitch, _yawDeg, _smoothRoll);
        }
    }
}
