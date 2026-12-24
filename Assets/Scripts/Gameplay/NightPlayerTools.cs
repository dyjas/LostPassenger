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
        public Material canMaterial;
        public float bonkRange = 3.85f;
        public float bonkDamage = 34f;
        public float swingCooldown = 0.42f;

        [Header("Flashlight Battery")]
        public float maxBattery = 100f;
        public float drainPerSec = 2.5f;
        public float BatteryNormalized => maxBattery > 0f ? Mathf.Clamp01(battery / maxBattery) : 1f;
        public void RechargeBattery(float amount) { battery = Mathf.Min(maxBattery, battery + amount); }

        private float battery = 100f;
        private InputAction attackAction;
        private InputAction tossAction;
        private InputAction flashlightAction;
        private float cdTimer;
        private float tossCdTimer;
        private float swingAnim;
        private Quaternion baseWeaponRot;

        private void Awake()
        {
            attackAction = new InputAction("NightBonk", InputActionType.Button, "<Mouse>/leftButton");
            tossAction = new InputAction("NightTossCan", InputActionType.Button, "<Mouse>/rightButton");
            flashlightAction = new InputAction("NightLight", InputActionType.Button, "<Keyboard>/f");
            if (weaponPivot != null) baseWeaponRot = weaponPivot.localRotation;
        }

        private void OnEnable() { attackAction?.Enable(); tossAction?.Enable(); flashlightAction?.Enable(); }
        private void OnDisable() { attackAction?.Disable(); tossAction?.Disable(); flashlightAction?.Disable(); }
        private void OnDestroy() { attackAction?.Dispose(); tossAction?.Dispose(); flashlightAction?.Dispose(); }

        private void Update()
        {
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.IsPlayerHidden) return;

            if (playerFlashlight != null && playerFlashlight.enabled)
            {
                battery = Mathf.Max(0f, battery - drainPerSec * Time.deltaTime);
                if (battery <= 0.1f)
                {
                    playerFlashlight.enabled = false;
                    dir.ShowBanner("FLASHLIGHT DEAD!", Core.Palette.HazardRed);
                }
                else if (battery < 16f)
                {
                    playerFlashlight.intensity = 10f + Mathf.Sin(Time.time * 28f) * 6f;
                }
                else
                {
                    playerFlashlight.intensity = 18f;
                }
            }

            if (flashlightAction.WasPressedThisFrame() && playerFlashlight != null)
            {
                if (!playerFlashlight.enabled && battery <= 0.5f)
                {
                    dir.ShowBanner("NEED BATTERY!", Core.Palette.HazardRed);
                }
                else
                {
                    playerFlashlight.enabled = !playerFlashlight.enabled;
                    AirportAudio.Instance?.PlayFlashlight();
                }
            }

            if (cdTimer > 0f) cdTimer -= Time.deltaTime;
            if (tossCdTimer > 0f) tossCdTimer -= Time.deltaTime;

            if (tossAction.WasPressedThisFrame() && tossCdTimer <= 0f && playerCamera != null)
            {
                tossCdTimer = 1.6f;
                var can = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                can.name = "DistractionCan";
                Destroy(can.GetComponent<Collider>());
                can.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.8f;
                can.transform.localScale = new Vector3(0.22f, 0.28f, 0.22f);
                if (canMaterial != null) can.GetComponent<Renderer>().sharedMaterial = canMaterial;
                var dc = can.AddComponent<DistractionCan>();
                dc.velocity = playerCamera.transform.forward * 14f + Vector3.up * 4.5f;
            }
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
                        bool backstab = Vector3.Dot(g.transform.forward, (g.transform.position - transform.position).normalized) > 0.35f;
                        g.TakeBonk(backstab ? bonkDamage * 2f : bonkDamage, transform.position, backstab);
                    }
                }
            }
        }
    }
}
