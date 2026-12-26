using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Boulevard Hookah / Shisha Lounge next to the Cairo tea locals!
    /// Press [E] close by to take a chill puff — emits a big stylized smoke burst,
    /// refills stamina, calms paranoia, and triggers hilarious trip banter!
    /// </summary>
    public class HookahLounge : MonoBehaviour
    {
        public ParticleSystem smokeBurst;
        public float interactRadius = 4.2f;

        private InputAction eKey;
        private float cd;
        private int puffCount;

        private readonly string[] puffLines =
        {
            "PETER: apple shisha in Giza slaps way harder than back home!",
            "CASPER: bro pass the hose stop hogging it!!",
            "LOCAL: welcome to Cairo my friend! best mint tea & shisha!",
            "PETER: wait... okay maybe ONE less puff next time..."
        };

        private void Awake() => eKey = new InputAction("HookahPuff", InputActionType.Button, "<Keyboard>/e");
        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (cd > 0f) cd -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius && cd <= 0f && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cd = 1.8f;
                puffCount++;
                AirportAudio.Instance?.PlayDoorOpen();
                if (smokeBurst != null) smokeBurst.Emit(24);
                dir.player.RefillStamina();
                dir.CalmParanoia();
                dir.ShowBanner($"SHISHA PUFF #{puffCount}!", Palette.PropTealLight);
                dir.ShowChat("BOULEVARD LOUNGE", puffLines[(puffCount - 1) % puffLines.Length], Palette.PropTealLight);
            }
        }
    }
}
