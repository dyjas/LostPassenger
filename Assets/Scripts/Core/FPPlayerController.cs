using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Tactile first-person "friendslop" controller (WASD, Mouse Look, Space Jump, Shift Sprint, headbob + FOV kick).
    /// Pure InputSystem actions — zero legacy Input calls.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FPPlayerController : MonoBehaviour
    {
        public Camera playerCamera;
        public Transform viewmodelPivot;

        [Header("Feel")]
        public float walkSpeed = 6.2f;
        public float sprintSpeed = 9.4f;
        public float crouchSpeed = 3.2f;
        public float jumpVelocity = 7.4f;
        public float gravity = 20f;
        public float lookSensitivity = 0.14f;
        public float maxPitch = 78f;

        [Header("Stamina")]
        public float maxStamina = 100f;
        public float staminaDrainPerSec = 28f;
        public float staminaRegenPerSec = 22f;

        [Header("Headbob")]
        public float bobSpeed = 10f;
        public float bobAmount = 0.055f;

        public bool ControlsActive { get; set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsSlowed => slowTimer > 0f;
        public bool HasSpeedBoost => boostTimer > 0f;
        public bool IsStunned => stunTimer > 0f;
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(stamina / maxStamina) : 1f;

        private CharacterController cc;
        private float stamina = 100f;
        private float exhaustedTimer;
        private float slowTimer;
        private float slowMultiplier = 1f;
        private float boostTimer;
        private float boostMultiplier = 1f;
        private float stunTimer;
        private Vector3 externalVel;
        private Vector3 frameConveyorVel;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private InputAction escapeAction;

        private float pitch;
        private float verticalVel;
        private float coyoteTimer;
        private float bobPhase;
        private float baseCamY;
        private float currentCamY;
        private float baseFov = 68f;
        private Vector3 baseVmPos;

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (playerCamera != null)
            {
                baseCamY = playerCamera.transform.localPosition.y;
                currentCamY = baseCamY;
                baseFov = playerCamera.fieldOfView;
            }
            if (viewmodelPivot != null) baseVmPos = viewmodelPivot.localPosition;

            moveAction = new InputAction("FPMove", InputActionType.Value);
            var wasd = moveAction.AddCompositeBinding("2DVector");
            wasd.With("Up", "<Keyboard>/w");
            wasd.With("Down", "<Keyboard>/s");
            wasd.With("Left", "<Keyboard>/a");
            wasd.With("Right", "<Keyboard>/d");
            var arr = moveAction.AddCompositeBinding("2DVector");
            arr.With("Up", "<Keyboard>/upArrow");
            arr.With("Down", "<Keyboard>/downArrow");
            arr.With("Left", "<Keyboard>/leftArrow");
            arr.With("Right", "<Keyboard>/rightArrow");

            lookAction = new InputAction("FPLook", InputActionType.Value, "<Pointer>/delta");
            jumpAction = new InputAction("FPJump", InputActionType.Button, "<Keyboard>/space");
            sprintAction = new InputAction("FPSprint", InputActionType.Button, "<Keyboard>/leftShift");
            crouchAction = new InputAction("FPCrouch", InputActionType.Button, "<Keyboard>/c");
            crouchAction.AddBinding("<Keyboard>/leftCtrl");
            escapeAction = new InputAction("FPEscape", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            lookAction?.Enable();
            jumpAction?.Enable();
            sprintAction?.Enable();
            crouchAction?.Enable();
            escapeAction?.Enable();
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            lookAction?.Disable();
            jumpAction?.Disable();
            sprintAction?.Disable();
            crouchAction?.Disable();
            escapeAction?.Disable();
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
            lookAction?.Dispose();
            jumpAction?.Dispose();
            sprintAction?.Dispose();
            crouchAction?.Dispose();
            escapeAction?.Dispose();
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ApplyExternalSlow(float mult, float duration)
        {
            slowMultiplier = Mathf.Clamp(mult, 0.2f, 1f);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        public void ApplySpeedBoost(float mult, float duration)
        {
            boostMultiplier = Mathf.Max(1f, mult);
            boostTimer = Mathf.Max(boostTimer, duration);
        }

        public void RefillStamina()
        {
            stamina = maxStamina;
            exhaustedTimer = 0f;
        }

        public void AddFrameConveyor(Vector3 vel)
        {
            frameConveyorVel = vel;
        }

        public void ApplyKnockback(Vector3 impulse, float stunDuration = 0.45f)
        {
            externalVel = new Vector3(impulse.x, 0f, impulse.z);
            if (impulse.y > 0.05f) verticalVel = Mathf.Max(verticalVel, impulse.y);
            stunTimer = Mathf.Max(stunTimer, stunDuration);
        }

        public void ApplyStun(float duration)
        {
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public void TeleportTo(Vector3 worldPos)
        {
            externalVel = Vector3.zero;
            frameConveyorVel = Vector3.zero;
            verticalVel = -1f;
            if (cc != null) cc.enabled = false;
            transform.position = worldPos;
            if (cc != null) cc.enabled = true;
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused) return;
            if (escapeAction != null && escapeAction.WasPressedThisFrame() && PauseMenuController.Instance == null)
                SetCursorLocked(false);

            if (!ControlsActive) return;

            // Mouse look
            Vector2 look = lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
            if (Cursor.lockState == CursorLockMode.Locked && look.sqrMagnitude > 0.0001f)
            {
                transform.Rotate(Vector3.up, look.x * lookSensitivity);
                pitch = Mathf.Clamp(pitch - look.y * lookSensitivity, -maxPitch, maxPitch);
                if (playerCamera != null)
                    playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            // External hazard timers
            if (slowTimer > 0f) slowTimer -= Time.deltaTime;
            if (boostTimer > 0f) boostTimer -= Time.deltaTime;
            if (stunTimer > 0f) stunTimer -= Time.deltaTime;

            // Movement + Crouch stealth + Stamina + Hazards!
            Vector2 move = (moveAction != null && stunTimer <= 0f) ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            IsCrouching = crouchAction != null && crouchAction.IsPressed();
            if (exhaustedTimer > 0f) exhaustedTimer -= Time.deltaTime;
            bool blockedBySlow = slowTimer > 0f;
            bool wantsSprint = !IsCrouching && !blockedBySlow && sprintAction != null && sprintAction.IsPressed() && move.y > 0.1f;
            bool sprinting = wantsSprint && stamina > 1f && exhaustedTimer <= 0f;
            IsSprinting = sprinting;

            if (sprinting)
            {
                float drain = boostTimer > 0f ? staminaDrainPerSec * 0.25f : staminaDrainPerSec;
                stamina = Mathf.Max(0f, stamina - drain * Time.deltaTime);
                if (stamina <= 0.1f) exhaustedTimer = 1.6f;
            }
            else
            {
                float regenMult = IsCrouching ? 1.35f : 1f;
                stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSec * regenMult * Time.deltaTime);
            }

            float speed = IsCrouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
            if (slowTimer > 0f) speed *= slowMultiplier;
            if (boostTimer > 0f) speed *= boostMultiplier;
            Vector3 horiz = (transform.forward * move.y + transform.right * move.x) * speed + frameConveyorVel + externalVel;
            externalVel = Vector3.Lerp(externalVel, Vector3.zero, Time.deltaTime * 7.5f);
            frameConveyorVel = Vector3.zero;

            if (cc.isGrounded)
            {
                coyoteTimer = 0.14f;
                if (verticalVel < 0f) verticalVel = -2f;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (stunTimer <= 0f && jumpAction != null && jumpAction.WasPressedThisFrame() && coyoteTimer > 0f)
            {
                verticalVel = blockedBySlow ? jumpVelocity * 0.72f : jumpVelocity;
                coyoteTimer = 0f;
            }

            verticalVel -= gravity * Time.deltaTime;
            Vector3 vel = horiz + Vector3.up * verticalVel;
            cc.Move(vel * Time.deltaTime);

            // Headbob + FOV kick + tactile viewmodel sway!
            float mag = move.magnitude;
            if (cc.isGrounded && mag > 0.05f)
                bobPhase += Time.deltaTime * bobSpeed * (sprinting ? 1.35f : 1f);

            float bobY = cc.isGrounded ? Mathf.Sin(bobPhase) * bobAmount * mag : 0f;
            float bobX = cc.isGrounded ? Mathf.Cos(bobPhase * 0.5f) * bobAmount * 0.55f * mag : 0f;

            if (playerCamera != null)
            {
                float targetEyeY = IsCrouching ? baseCamY * 0.58f : baseCamY;
                currentCamY = Mathf.Lerp(currentCamY, targetEyeY, Time.deltaTime * 11f);
                Vector3 lp = playerCamera.transform.localPosition;
                lp.y = currentCamY + bobY * (IsCrouching ? 0.45f : 1f);
                playerCamera.transform.localPosition = lp;
                float targetFov = baseFov + (boostTimer > 0f ? 11f : (sprinting ? 7f : (IsCrouching ? -4f : (slowTimer > 0f ? -4f : 0f))));
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, Time.deltaTime * 8f);
            }

            if (viewmodelPivot != null)
            {
                Vector3 sway = new Vector3(-look.x * 0.002f + bobX * 0.9f, -look.y * 0.0018f - Mathf.Abs(bobY) * 0.9f, 0f);
                viewmodelPivot.localPosition = Vector3.Lerp(viewmodelPivot.localPosition, baseVmPos + sway, Time.deltaTime * 11f);
            }
        }
    }
}
