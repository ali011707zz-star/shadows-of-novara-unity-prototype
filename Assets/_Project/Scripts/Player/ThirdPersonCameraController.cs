using UnityEngine;
using Novara.Simulation;

namespace Novara.Player
{
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float pivotHeight = 1.55f;
        [SerializeField] private float desiredDistance = 4.6f;
        [SerializeField] private float minDistance = 1.6f;
        [SerializeField] private float lookSensitivity = 0.22f;
        [SerializeField] private LayerMask collisionMask = ~0;

        private InputController _input;
        private float _yaw;
        private float _pitch = 16f;
        private float _currentDist = 4.6f;
        private bool _active = true;

        public void Initialize(Transform followTarget, InputController input)
        {
            target = followTarget;
            _input = input;
            if (target != null) _yaw = target.eulerAngles.y;
            _currentDist = desiredDistance;
            int bldgLayer = LayerMask.NameToLayer("Building");
            int groundLayer = LayerMask.NameToLayer("Ground");
            int mask = 0;
            if (bldgLayer >= 0) mask |= (1 << bldgLayer);
            if (groundLayer >= 0) mask |= (1 << groundLayer);
            collisionMask = mask != 0 ? mask : (1 << 0);
        }

        public void SetActive(bool active) => _active = active;

        private void LateUpdate()
        {
            if (!_active || target == null) return;

            if (_input != null)
            {
                Vector2 look = _input.LookDelta;
                _yaw += look.x * lookSensitivity;
                _pitch = CameraCollisionMath.ClampPitch(_pitch - look.y * lookSensitivity, -12f, 56f);
            }

            Vector3 pivot = target.position + Vector3.up * pivotHeight;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 backDir = rot * Vector3.back;

            bool hitWall = Physics.SphereCast(pivot, 0.26f, backDir, out RaycastHit hit,
                desiredDistance, collisionMask, QueryTriggerInteraction.Ignore);
            float safeDist = CameraCollisionMath.ComputeSafeDistance(
                desiredDistance, hitWall, hit.distance, 0.42f, minDistance);
            _currentDist = CameraCollisionMath.SmoothDistance(_currentDist, safeDist, Time.deltaTime);

            transform.position = pivot + backDir * _currentDist;
            transform.LookAt(pivot + Vector3.up * 0.15f);
        }
    }
}
