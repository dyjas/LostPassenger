using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Level 2 combat & flashlight tools:
    /// - Left-Click swings the Duty Free Bottle to BONK/KO Security Guards!
    /// - F toggles Peter's personal flashlight in the dark terminal!
    /// </summary>
    public class NightPlayerTools : MonoBehaviour
    {
        public Camera playerCamera;
        public Light playerFlashlight;
        public Transform weaponPivot;
        public float bonkRange = 3.8f;
        public float bonkDamage = 34f;
        public float swingCooldown = 0.42f;

        private InputAction attackAction;
        private InputAction flashlightAction;
        private float cdTimer;
        private float swingAnim;
        private Quaternion baseWeaponRot;

        private void Awake()
        {
            attackAction = new InputAction("NightBonk", InputActionType.Button, "<Mouse>/leftButton");
            flashlightAction = new InputAction("NightLight", InputActionType.Button, "<Keyboard>/f");
            if (weaponPivot != null) baseWeaponRot = weaponPivot.localRotation;
        }

        private void OnEnable() { attackAction?.Enable(); flashlightAction?.Enable(); }
        private void OnDisable() { attackAction?.Disable(); flashlightAction?.Disable(); }
        private void OnDestroy() { attackAction?.Dispose(); flashlightAction?.Dispose(); }

        private void Update()
        {
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            if (flashlightAction.WasPressedThisFrame() && playerFlashlight != null)
                playerFlashlight.enabled = !playerFlashlight.enabled;

            if (cdTimer > 0f) cdTimer -= Time.deltaTime;
            if (swingAnim > 0f)
            {
                swingAnim -= Time.deltaTime;
                if (weaponPivot != null)
                {
                    float t = Mathf.Sin(Mathf.Clamp01(swingAnim / 0.22f) * Mathf.PI);
                    weaponPivot.localRotation = baseWeaponRot * Quaternion.Euler(t * 72f, -t * 28f, 0f);
                }
            }

            if (attackAction.WasPressedThisFrame())
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    FindAnyObjectByType<FPPlayerController>()?.SetCursorLocked(true);
                    return;
                }
                if (!dir.HasWeapon || cdTimer > 0f) return;

                cdTimer = swingCooldown;
                swingAnim = 0.22f;

                var guards = FindObjectsByType<SecurityGuardAI>();
                foreach (var g in guards)
                {
                    if (g == null || g.IsDead) continue;
                    Vector3 toG = g.transform.position - transform.position;
                    float d = toG.magnitude;
                    float ang = Vector3.Angle(playerCamera.transform.forward, toG.normalized);
                    if (d <= bonkRange && ang <= 65f)
                    {
                        g.TakeBonk(bonkDamage, transform.position);
                    }
                }
            }
        }
    }
}
