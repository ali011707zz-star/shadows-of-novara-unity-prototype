using UnityEngine;
using Novara.Audio;
using Novara.Core;

namespace Novara.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimVertical = Animator.StringToHash("VerticalSpeed");
        private static readonly int AnimDriving = Animator.StringToHash("IsDriving");
        private static readonly int AnimJump = Animator.StringToHash("Jump");
        private static readonly int AnimEnterVehicle = Animator.StringToHash("EnterVehicle");
        private static readonly int AnimExitVehicle = Animator.StringToHash("ExitVehicle");

        [SerializeField] private float walkSpeed = 2.8f;
        [SerializeField] private float runSpeed = 6.2f;
        [SerializeField] private float sprintSpeed = 9.0f;
        [SerializeField] private float jumpHeight = 1.55f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float turnSmoothTime = 0.10f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;

        private CharacterController _cc;
        private InputController _input;
        private Transform _cameraTransform;
        private AudioController _audio;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _turnVelocity;
        private bool _inVehicle;
        private bool _transitioning;
        private bool _transitionIntoVehicle;
        private float _transitionElapsed;
        private const float VehicleTransitionDuration = 0.58f;
        private Transform _transitionSeat;
        private Vector3 _transitionStartPosition;
        private Vector3 _transitionTargetPosition;
        private Quaternion _transitionStartRotation;
        private Quaternion _transitionTargetRotation;
        private Quaternion _visualBaseRotation = Quaternion.identity;

        public bool IsInVehicle => _inVehicle;
        public bool IsTransitioning => _transitioning;
        public float CurrentHorizontalSpeed { get; private set; }

        private void Awake()
        {
            EnsureCharacterController();
        }

        private void EnsureCharacterController()
        {
            if (_cc == null)
            {
                _cc = GetComponent<CharacterController>();
                if (_cc != null)
                {
                    _cc.height = 1.80f;
                    _cc.radius = 0.34f;
                    _cc.center = new Vector3(0f, 0.90f, 0f);
                    _cc.stepOffset = 0.25f;
                    _cc.slopeLimit = 45f;
                }
            }
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
        }

        public void Initialize(InputController input, Transform cameraTransform, AudioController audio, NovaraConfigAsset cfg)
        {
            EnsureCharacterController();
            _input = input;
            _cameraTransform = cameraTransform;
            _audio = audio;
            if (cfg != null)
            {
                walkSpeed = cfg.walkSpeed;
                runSpeed = cfg.runSpeed;
                sprintSpeed = cfg.sprintSpeed;
                jumpHeight = cfg.jumpHeight;
                gravity = cfg.gravity;
            }
        }

        public void BindVisual(Transform visual, Animator anim)
        {
            visualRoot = visual;
            _visualBaseRotation = visualRoot != null ? visualRoot.localRotation : Quaternion.identity;
            animator = anim;
        }

        public void EnterVehicleSeat(Transform seatAnchor)
        {
            EnsureCharacterController();
            if (seatAnchor == null || _inVehicle || _transitioning) return;

            _transitionSeat = seatAnchor;
            _transitionIntoVehicle = true;
            _transitionElapsed = 0f;
            _transitionStartPosition = transform.position;
            _transitionStartRotation = transform.rotation;
            _transitionTargetPosition = seatAnchor.position + seatAnchor.rotation * new Vector3(0f, -0.60f, 0f);
            _transitionTargetRotation = seatAnchor.rotation;
            if (_cc != null) _cc.enabled = false;
            transform.SetParent(null, true);
            if (animator != null) animator.SetTrigger(AnimEnterVehicle);
            _transitioning = true;
        }

        public void ExitVehicleTo(Vector3 exitWorldPosition, float yawDeg)
        {
            EnsureCharacterController();
            if (!_inVehicle || _transitioning) return;

            _transitionSeat = null;
            _transitionIntoVehicle = false;
            _transitionElapsed = 0f;
            _transitionStartPosition = transform.position;
            _transitionStartRotation = transform.rotation;
            _transitionTargetPosition = exitWorldPosition;
            _transitionTargetRotation = Quaternion.Euler(0f, yawDeg, 0f);
            transform.SetParent(null, true);
            if (animator != null) animator.SetTrigger(AnimExitVehicle);
            _transitioning = true;
        }

        private void Update()
        {
            if (_transitioning)
            {
                AdvanceVehicleTransition();
                return;
            }
            if (_inVehicle || _input == null) return;
            if (_cc == null) EnsureCharacterController();
            if (_cc == null) return;

            bool grounded = _cc.isGrounded;
            if (grounded)
            {
                _coyoteTimer = 0.12f;
                if (_verticalVelocity < 0f) _verticalVelocity = -2.0f;
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            Vector2 move = _input.MoveInput;
            float mag = move.magnitude;
            float targetSpeed = 0f;
            if (mag > 0.08f)
            {
                if (_input.SprintHeld) targetSpeed = sprintSpeed;
                else if (mag > 0.65f) targetSpeed = runSpeed * mag;
                else targetSpeed = walkSpeed * Mathf.Clamp01(mag / 0.65f);
            }

            Vector3 moveDir = Vector3.zero;
            if (mag > 0.08f)
            {
                float camYaw = _cameraTransform != null ? _cameraTransform.eulerAngles.y : transform.eulerAngles.y;
                float inputAngle = Mathf.Atan2(move.x, move.y) * Mathf.Rad2Deg + camYaw;
                float smoothYaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, inputAngle, ref _turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);
                moveDir = Quaternion.Euler(0f, inputAngle, 0f) * Vector3.forward;
            }

            if (_input.JumpPressed && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _coyoteTimer = 0f;
                if (animator != null) animator.SetTrigger(AnimJump);
            }

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = moveDir * targetSpeed;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            CurrentHorizontalSpeed = new Vector2(_cc.velocity.x, _cc.velocity.z).magnitude;

            // Animator transitions (Idle / Walk / Run / Sprint / Jump / Fall / Land)
            if (animator != null)
            {
                float normalizedSpeed = CurrentHorizontalSpeed / Mathf.Max(0.1f, sprintSpeed);
                animator.SetFloat(AnimSpeed, normalizedSpeed, 0.1f, Time.deltaTime);
                animator.SetBool(AnimGrounded, _cc.isGrounded);
                animator.SetFloat(AnimVertical, _verticalVelocity);
            }

            if (_audio != null)
                _audio.TickFootsteps(CurrentHorizontalSpeed, _cc.isGrounded);
        }

        private void AdvanceVehicleTransition()
        {
            _transitionElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_transitionElapsed / VehicleTransitionDuration);
            float eased = t * t * (3f - 2f * t);
            transform.position = _transitionStartPosition + (_transitionTargetPosition - _transitionStartPosition) * eased;
            transform.rotation = Quaternion.Slerp(_transitionStartRotation, _transitionTargetRotation, eased);

            if (visualRoot != null)
            {
                float lean = 12f * 4f * eased * (1f - eased);
                visualRoot.localRotation = _visualBaseRotation * Quaternion.Euler(lean, 0f, 0f);
            }

            if (t < 1f) return;

            if (_transitionIntoVehicle)
            {
                transform.SetParent(_transitionSeat, false);
                transform.localPosition = new Vector3(0f, -0.60f, 0f);
                transform.localRotation = Quaternion.identity;
                _inVehicle = true;
                _verticalVelocity = 0f;
                if (animator != null)
                {
                    animator.SetBool(AnimDriving, true);
                    animator.SetFloat(AnimSpeed, 0f);
                    animator.SetBool(AnimGrounded, true);
                }
                GameState.SetDriving(true);
            }
            else
            {
                _inVehicle = false;
                if (_cc != null) _cc.enabled = true;
                _verticalVelocity = -2f;
                _coyoteTimer = 0f;
                if (animator != null) animator.SetBool(AnimDriving, false);
                GameState.SetDriving(false);
            }

            if (visualRoot != null) visualRoot.localRotation = _visualBaseRotation;
            CurrentHorizontalSpeed = 0f;
            _transitioning = false;
        }
    }
}
