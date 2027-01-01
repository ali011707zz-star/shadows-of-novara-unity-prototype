using UnityEngine;
using Novara.Player;
using Novara.Simulation;

namespace Novara.Vehicles
{
    public sealed class VehicleCamera : MonoBehaviour
    {
        public enum Mode { Chase, Cockpit, Orbit }

        [SerializeField] private VehicleController targetVehicle;
        [SerializeField] private float chaseDistance = 6.2f;
        [SerializeField] private float chaseHeight = 2.4f;
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxSpeedFov = 74f;

        private InputController _input;
        private Camera _cam;
        private Mode _mode = Mode.Chase;
        private float _orbitYawOffset;
        private float _orbitPitch = 14f;
        private float _currentDist = 6.2f;
        private bool _active;

        public Mode CurrentMode => _mode;

        public void Initialize(VehicleController vehicle, InputController input, Camera cam)
        {
            targetVehicle = vehicle;
            _input = input;
            _cam = cam;
            _currentDist = chaseDistance;
        }

        public void SetActive(bool active) => _active = active;

        public void CycleMode()
        {
            _mode = (Mode)(((int)_mode + 1) % 3);
            _orbitYawOffset = 0f;
        }

        private void LateUpdate()
        {
            if (!_active || targetVehicle == null) return;
            if (_input != null && _input.CameraSwitchPressed) CycleMode();

            Transform vt = targetVehicle.transform;
            if (_cam != null)
            {
                float speedT = Mathf.Clamp01(targetVehicle.SpeedKmh / 100f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, Mathf.Lerp(baseFov, maxSpeedFov, speedT), Time.deltaTime * 5f);
            }

            if (_mode == Mode.Cockpit)
            {
                // Eye point sits above the seat cushion and behind the wheel: far enough back that the
                // dash and steering wheel frame the view instead of filling it.
                Vector3 seat = targetVehicle.DriverSeatAnchor != null
                    ? targetVehicle.DriverSeatAnchor.position + vt.up * 0.62f + vt.forward * 0.02f
                    : vt.position + vt.up * 1.15f + vt.forward * 0.1f;
                transform.position = seat;
                transform.rotation = Quaternion.LookRotation(vt.forward + Vector3.down * 0.015f, Vector3.up);
                if (_cam != null) _cam.nearClipPlane = 0.12f;
                return;
            }

            if (_cam != null && _cam.nearClipPlane < 0.19f) _cam.nearClipPlane = 0.2f;

            if (_input != null && _input.LookDelta.sqrMagnitude > 0.01f)
            {
                _orbitYawOffset += _input.LookDelta.x * 0.24f;
                _orbitPitch = CameraCollisionMath.ClampPitch(_orbitPitch - _input.LookDelta.y * 0.20f, 4f, 44f);
            }
            else if (_mode == Mode.Chase && targetVehicle.SpeedKmh > 6f)
            {
                _orbitYawOffset = Mathf.Lerp(_orbitYawOffset, 0f, Time.deltaTime * 2.5f);
            }

            Vector3 pivot = vt.position + Vector3.up * chaseHeight * 0.6f;
            Quaternion rot = Quaternion.Euler(_orbitPitch, vt.eulerAngles.y + _orbitYawOffset, 0f);
            Vector3 backDir = rot * Vector3.back;
            bool hitWall = Physics.SphereCast(pivot, 0.30f, backDir, out RaycastHit hit, chaseDistance,
                LayerMask.GetMask("Building"), QueryTriggerInteraction.Ignore);
            float safe = CameraCollisionMath.ComputeSafeDistance(chaseDistance, hitWall, hit.distance, 0.5f, 2.2f);
            _currentDist = CameraCollisionMath.SmoothDistance(_currentDist, safe, Time.deltaTime);

            transform.position = pivot + backDir * _currentDist;
            transform.LookAt(vt.position + Vector3.up * 1.15f + vt.forward * 1.6f);
        }
    }
}
