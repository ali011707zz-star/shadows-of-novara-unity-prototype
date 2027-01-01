using UnityEngine;
using UnityEngine.InputSystem;

namespace Novara.Player
{
    /// <summary>
    /// Unified input layer built exclusively on Unity 6.7 Input System + mobile touch virtual controls.
    /// Zero legacy UnityEngine.Input references.
    /// </summary>
    public sealed class InputController : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool CameraSwitchPressed { get; private set; }

        public float VehicleThrottle { get; private set; }
        public float VehicleBrake { get; private set; }
        public float VehicleSteer { get; private set; }
        public bool HandbrakeHeld { get; private set; }

        // Mobile virtual control state written by MobileHUD
        private Vector2 _virtualMove;
        private Vector2 _virtualLookDelta;
        private bool _virtualSprint;
        private bool _virtualJumpQueued;
        private bool _virtualInteractQueued;
        private bool _virtualCamSwitchQueued;
        private float _virtualGas;
        private float _virtualBrake;
        private bool _virtualSteerLeft;
        private bool _virtualSteerRight;
        private bool _virtualHandbrake;

        public void SetVirtualMove(Vector2 move) => _virtualMove = Vector2.ClampMagnitude(move, 1f);
        public void AddVirtualLookDelta(Vector2 delta) => _virtualLookDelta += delta;
        public void SetVirtualSprint(bool held) => _virtualSprint = held;
        public void TriggerVirtualJump() => _virtualJumpQueued = true;
        public void TriggerVirtualInteract() => _virtualInteractQueued = true;
        public void TriggerVirtualCameraSwitch() => _virtualCamSwitchQueued = true;
        public void SetVirtualGas(float v) => _virtualGas = Mathf.Clamp01(v);
        public void SetVirtualBrake(float v) => _virtualBrake = Mathf.Clamp01(v);
        public void SetVirtualSteerLeft(bool held) => _virtualSteerLeft = held;
        public void SetVirtualSteerRight(bool held) => _virtualSteerRight = held;
        public void SetVirtualHandbrake(bool held) => _virtualHandbrake = held;

        private void Update()
        {
            var kb = Keyboard.current;
            Vector2 kbMove = Vector2.zero;
            bool kbSprint = false;
            bool kbJump = false;
            bool kbInteract = false;
            bool kbCamSwitch = false;
            float kbGas = 0f, kbBrake = 0f, kbSteer = 0f;
            bool kbHandbrake = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
                kbMove = Vector2.ClampMagnitude(kbMove, 1f);

                kbSprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                kbJump = kb.spaceKey.wasPressedThisFrame;
                kbInteract = kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                kbCamSwitch = kb.cKey.wasPressedThisFrame;

                kbGas = (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f;
                kbBrake = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbSteer += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbSteer -= 1f;
                kbHandbrake = kb.spaceKey.isPressed;
            }

            Vector2 mouseLook = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                mouseLook = mouse.delta.ReadValue() * 0.14f;

            MoveInput = _virtualMove.sqrMagnitude > 0.001f ? _virtualMove : kbMove;
            LookDelta = _virtualLookDelta + mouseLook;
            _virtualLookDelta = Vector2.zero;

            SprintHeld = _virtualSprint || kbSprint;
            JumpPressed = _virtualJumpQueued || kbJump;
            _virtualJumpQueued = false;

            InteractPressed = _virtualInteractQueued || kbInteract;
            _virtualInteractQueued = false;

            CameraSwitchPressed = _virtualCamSwitchQueued || kbCamSwitch;
            _virtualCamSwitchQueued = false;

            VehicleThrottle = Mathf.Max(_virtualGas, kbGas);
            VehicleBrake = Mathf.Max(_virtualBrake, kbBrake);
            bool hasVirtualSteer = _virtualSteerLeft || _virtualSteerRight;
            VehicleSteer = hasVirtualSteer
                ? (_virtualSteerRight ? 1f : 0f) - (_virtualSteerLeft ? 1f : 0f)
                : kbSteer;
            HandbrakeHeld = _virtualHandbrake || kbHandbrake;
        }
    }
}
