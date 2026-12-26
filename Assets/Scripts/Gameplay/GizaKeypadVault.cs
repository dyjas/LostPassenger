using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Locked steel Exchange Vault in East Giza Taxi Alley!
    /// Requires the randomized 4-digit code split across 4 notes (Room 304, Balcony, Mini-Mart, Camel Stables).
    /// Unlocks the Egyptian Pounds (EGP) pack + $25 bonus needed for the Keffiyeh Seller finale!
    /// </summary>
    public class GizaKeypadVault : MonoBehaviour
    {
        public Renderer statusLed;
        public Material unlockedMat;
        public float interactRadius = 4.6f;
        public bool IsUnlocked { get; private set; }

        private InputAction eKey;
        private void Awake() => eKey = new InputAction("GizaVault", InputActionType.Button, "<Keyboard>/e");
        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        public void MarkUnlocked()
        {
            IsUnlocked = true;
            if (statusLed != null && unlockedMat != null) statusLed.sharedMaterial = unlockedMat;
        }

        private void Update()
        {
            if (IsUnlocked) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;
            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                AirportAudio.Instance?.PlayFlashlight();
                dir.OpenVaultModal(this);
            }
        }
    }
}
