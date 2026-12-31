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

        [SerializeField] private float walkSpeed = 2.4f;
        [SerializeField] private float runSpeed = 5.0f;
        [SerializeField] private float sprintSpeed = 7.8f;
        [SerializeField] private float jumpHeight = 1.35f;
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
        private bool _transitionLocked;

        public bool IsInVehicle => _inVehicle;
        public bool IsTransitionLocked => _transitionLocked;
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
            animator = anim;
        }

        public void SetTransitionLock(bool locked)
        {
            EnsureCharacterController();
            _transitionLocked = locked;
            _verticalVelocity = 0f;
            CurrentHorizontalSpeed = 0f;
            if (_cc != null) _cc.enabled = !locked && !_inVehicle;
        }

        public void SetAnimLocomotion(float normalizedSpeed, bool isDriving)
        {
            if (animator == null) return;
            animator.SetBool(AnimDriving, isDriving);
            animator.SetFloat(AnimSpeed, normalizedSpeed);
            animator.SetBool(AnimGrounded, true);
            animator.SetFloat(AnimVertical, 0f);
        }

        public void EnterVehicleSeat(Transform seatAnchor)
        {
            EnsureCharacterController();
            _inVehicle = true;
            _transitionLocked = false;
            if (_cc != null) _cc.enabled = false;
            _verticalVelocity = 0f;
            CurrentHorizontalSpeed = 0f;
            transform.SetParent(seatAnchor, false);
            transform.localPosition = new Vector3(0f, -0.78f, -0.05f);
            transform.localRotation = Quaternion.identity;
            SetAnimLocomotion(0f, true);
            GameState.SetDriving(true);
        }

        public void ExitVehicleTo(Vector3 exitWorldPosition, float yawDeg)
        {
            EnsureCharacterController();
            transform.SetParent(null, true);
            transform.position = exitWorldPosition;
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            _inVehicle = false;
            if (_cc != null) _cc.enabled = !_transitionLocked;
            SetAnimLocomotion(0f, false);
            GameState.SetDriving(false);
        }

        private void Update()
        {
            if (_inVehicle || _transitionLocked || _input == null) return;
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
    }
}
