using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    public enum GizaNoteKind { VaultDigit, SphinxOrder }

    /// <summary>
    /// World clue note or ancient Sphinx tablet scattered across Giza Open World!
    /// Press [E] close by to inspect — reveals randomized digits for the Exchange Vault
    /// OR the exact 3-symbol order for the Sphinx Relic Pedestal!
    /// </summary>
    public class GizaClueNote : MonoBehaviour
    {
        public GizaNoteKind noteKind = GizaNoteKind.VaultDigit;
        public string title = "GIZA NOTE";
        public int index; // 0..3 for vault digits, 0..2 for sphinx order positions
        public string bodyTemplate = "{1}";
        public float interactRadius = 3.8f;

        private InputAction eKey;
        private void Awake() => eKey = new InputAction($"GizaNote_{name}", InputActionType.Button, "<Keyboard>/e");
        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;
            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius && eKey.WasPressedThisFrame())
            {
                AirportAudio.Instance?.PlayPickup();
                dir.OpenGizaNote(this);
            }
        }
    }
}
