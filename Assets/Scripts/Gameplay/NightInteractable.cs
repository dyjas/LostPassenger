using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Resident Evil-style interactable zone (Working Phone Outlet, Locked Baggage Door, or Open Cargo Hatch!).
    /// Triggers automatically when close OR when pressing E!
    /// </summary>
    public class NightInteractable : MonoBehaviour
    {
        public enum ZoneKind { WorkingOutlet, LockedBaggageDoor, CargoHatch, BreakerSwitch }
        public ZoneKind kind;
        public float radius = 3.2f;
        public GameObject doorToOpen;
        private bool used;

        private void Update()
        {
            if (used) return;
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= radius)
            {
                if (kind == ZoneKind.WorkingOutlet && dir.HasCharger && !dir.PhoneCharged)
                {
                    used = true;
                    dir.ChargePhone();
                }
                else if (kind == ZoneKind.LockedBaggageDoor && dir.HasKeycard && !dir.BaggageUnlocked)
                {
                    used = true;
                    dir.UnlockBaggageDoor(doorToOpen);
                }
                else if (kind == ZoneKind.CargoHatch && dir.BagsCollected >= dir.totalBags)
                {
                    used = true;
                    dir.EscapeInCargoHold();
                }
                else if (kind == ZoneKind.BreakerSwitch && !dir.CamerasDisabled)
                {
                    used = true;
                    dir.DisableAllCameras();
                }
                else if (kind == ZoneKind.LockedBaggageDoor && !dir.HasKeycard)
                {
                    dir.HintLockedDoor();
                }
                else if (kind == ZoneKind.WorkingOutlet && !dir.HasCharger)
                {
                    dir.HintNeedCharger();
                }
                else if (kind == ZoneKind.CargoHatch && dir.BagsCollected < dir.totalBags)
                {
                    dir.HintNeedBags();
                }
            }
        }
    }
}
