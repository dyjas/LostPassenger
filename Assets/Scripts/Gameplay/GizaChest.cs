using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Ornate Giza Treasure Chest / Supply Crate!
    /// Press [E] to swing the lid open and collect bonus USD, Schweppes, Lay's, or the Brass Chest Key.
    /// Locked chests require the gleaming Brass Key hidden near the Small Pyramid!
    /// </summary>
    public class GizaChest : MonoBehaviour
    {
        public string chestLabel = "GIZA CHEST";
        public Transform lidPivot;
        public int bonusDollars = 10;
        public int bonusSchweppes = 1;
        public int bonusLays = 1;
        public bool requiresBrassKey;
        public bool grantsBrassKey;
        public float interactRadius = 4.2f;

        public bool IsOpened { get; private set; }

        private InputAction eKey;
        private Quaternion closedRot;
        private Quaternion openRot;

        private void Awake()
        {
            eKey = new InputAction($"Chest_{name}", InputActionType.Button, "<Keyboard>/e");
            if (lidPivot != null)
            {
                closedRot = lidPivot.localRotation;
                openRot = closedRot * Quaternion.Euler(-108f, 0f, 0f);
            }
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (lidPivot != null)
                lidPivot.localRotation = Quaternion.Slerp(lidPivot.localRotation, IsOpened ? openRot : closedRot, Time.deltaTime * 6f);

            if (IsOpened) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                if (requiresBrassKey && !dir.HasBrassKey)
                {
                    AirportAudio.Instance?.PlayDoorLocked();
                    dir.ShowBanner("LOCKED — NEED BRASS KEY!", Palette.HazardRed);
                    dir.ShowChat("SYSTEM", "This golden chest is locked! Check the Small Pyramid east side for the Brass Key!", Palette.HazardRed);
                    return;
                }

                IsOpened = true;
                AirportAudio.Instance?.PlayKeycard();
                dir.OnChestOpened(chestLabel, bonusDollars, bonusSchweppes, bonusLays, grantsBrassKey);
            }
        }
    }
}
