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
        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(stamina / maxStamina) : 1f;

        private CharacterController cc;
        private float stamina = 100f;
        private float exhaustedTimer;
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

        private void Update()
        {
            if (escapeAction != null && escapeAction.WasPressedThisFrame())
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

            // Movement + Crouch stealth + Stamina!
            Vector2 move = moveAction != null ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            IsCrouching = crouchAction != null && crouchAction.IsPressed();
            if (exhaustedTimer > 0f) exhaustedTimer -= Time.deltaTime;
            bool wantsSprint = !IsCrouching && sprintAction != null && sprintAction.IsPressed() && move.y > 0.1f;
            bool sprinting = wantsSprint && stamina > 1f && exhaustedTimer <= 0f;
            IsSprinting = sprinting;

            if (sprinting)
            {
                stamina = Mathf.Max(0f, stamina - staminaDrainPerSec * Time.deltaTime);
                if (stamina <= 0.1f) exhaustedTimer = 1.6f;
            }
            else
            {
                float regenMult = IsCrouching ? 1.35f : 1f;
                stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSec * regenMult * Time.deltaTime);
            }

            float speed = IsCrouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
            Vector3 horiz = (transform.forward * move.y + transform.right * move.x) * speed;

            if (cc.isGrounded)
            {
                coyoteTimer = 0.14f;
                if (verticalVel < 0f) verticalVel = -2f;
            }
            else
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (jumpAction != null && jumpAction.WasPressedThisFrame() && coyoteTimer > 0f)
            {
                verticalVel = jumpVelocity;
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
                float targetFov = baseFov + (sprinting ? 7f : (IsCrouching ? -4f : 0f));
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
