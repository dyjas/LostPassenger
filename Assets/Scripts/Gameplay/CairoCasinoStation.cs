using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    public enum CasinoGameKind
    {
        Slots,
        Roulette,
        Blackjack
    }

    /// <summary>
    /// Interactive station inside Nile Gold Casino (Slots, Roulette, Blackjack).
    /// Press [E] when standing near a table/machine to open that game's betting modal.
    /// </summary>
    public class CairoCasinoStation : MonoBehaviour
    {
        public CasinoGameKind gameKind = CasinoGameKind.Slots;
        public string stationLabel = "PHARAOH SLOTS";
        public float interactRadius = 3.6f;

        private InputAction eKey;
        private float cooldown;

        private void Awake()
        {
            eKey = new InputAction($"CasinoE_{gameKind}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            var casino = CairoCasino.Instance;
            if (dir == null || casino == null || !dir.IsRunning || dir.IsModalOpen || casino.IsOpen) return;
            if (dir.player == null || cooldown > 0f) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cooldown = 0.5f;
                casino.Open(gameKind);
            }
        }
    }
}
