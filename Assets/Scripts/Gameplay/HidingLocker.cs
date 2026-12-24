using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Interactive Resident Evil-style hiding locker!
    /// Press [E] to duck inside (guards lose line-of-sight unless they saw you enter point-blank),
    /// press [E] again to exit cleanly back into the room.
    /// </summary>
    public class HidingLocker : MonoBehaviour
    {
        public string lockerLabel = "HIDE LOCKER";
        public Transform insidePoint;
        public Transform exitPoint;

        public bool IsOccupied { get; private set; }
        public string PromptText => IsOccupied ? "[E] EXIT LOCKER" : $"[E] HIDE IN {lockerLabel}";

        public void Interact()
        {
            var dir = NightAirportDirector.Instance;
            if (dir == null || dir.player == null) return;

            if (!IsOccupied)
            {
                IsOccupied = true;
                Vector3 inPos = insidePoint != null ? insidePoint.position : transform.position + transform.forward * 0.25f;
                dir.SetPlayerHidden(true, this, inPos, transform.forward);
                AirportAudio.Instance?.PlayDoorOpen();
            }
            else
            {
                IsOccupied = false;
                Vector3 outPos = exitPoint != null ? exitPoint.position : transform.position + transform.forward * 1.65f;
                dir.SetPlayerHidden(false, null, outPos, transform.forward);
                AirportAudio.Instance?.PlayDoorOpen();
            }
        }
    }
}
