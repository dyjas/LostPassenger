using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Real interactive sliding/hinged door for Lost Passenger!
    /// Press E to open/close. Locked doors rattle & display a red status strip
    /// until unlocked by the Red Keycard (or opened from the shortcut side!).
    /// </summary>
    public class InteractiveDoor : MonoBehaviour
    {
        public string doorLabel = "DOOR";
        public Transform movingLeaf;
        public Renderer[] lockIndicators;
        public Material lockedMat;
        public Material unlockedMat;

        public Vector3 openOffset = new Vector3(3.4f, 0f, 0f);
        public float slideSpeed = 5.5f;
        public bool isLocked;
        public bool requiresKeycard;
        public bool isOpen;
        public bool triggersBaggageUnlock;

        private Vector3 closedPos;
        private Vector3 openPos;
        private float rattleTimer;

        public string PromptText
        {
            get
            {
                if (isLocked && requiresKeycard)
                {
                    var d = NightAirportDirector.Instance;
                    return (d != null && d.HasKeycard) ? $"[E] UNLOCK {doorLabel} (RED KEYCARD)" : $"[E] LOCKED — NEED RED KEYCARD";
                }
                if (isLocked) return $"[E] LOCKED ({doorLabel})";
                return isOpen ? $"[E] CLOSE {doorLabel}" : $"[E] OPEN {doorLabel}";
            }
        }

        private void Awake()
        {
            if (movingLeaf != null)
            {
                closedPos = movingLeaf.localPosition;
                openPos = closedPos + openOffset;
            }
            UpdateIndicators();
        }

        public void Interact()
        {
            var dir = NightAirportDirector.Instance;
            if (isLocked)
            {
                if (requiresKeycard && dir != null && dir.HasKeycard)
                {
                    isLocked = false;
                    isOpen = true;
                    UpdateIndicators();
                    AirportAudio.Instance?.PlayKeycard();
                    AirportAudio.Instance?.PlayDoorOpen();
                    if (triggersBaggageUnlock) dir.UnlockBaggageDoor(null);
                    dir.ShowChat("SYSTEM", $"{doorLabel} UNLOCKED!", Core.Palette.PropTealLight);
                }
                else
                {
                    rattleTimer = 0.28f;
                    AirportAudio.Instance?.PlayDoorLocked();
                    dir?.ShowChat("SYSTEM", requiresKeycard ? "LOCKED — KO the Security Chief for the RED KEYCARD!" : $"{doorLabel} is locked from the other side!", Core.Palette.HazardRed);
                }
                return;
            }

            isOpen = !isOpen;
            AirportAudio.Instance?.PlayDoorOpen();
        }

        private void UpdateIndicators()
        {
            if (lockIndicators == null) return;
            var mat = isLocked ? lockedMat : unlockedMat;
            if (mat == null) return;
            foreach (var r in lockIndicators)
                if (r != null) r.sharedMaterial = mat;
        }

        private void Update()
        {
            if (movingLeaf == null) return;
            Vector3 target = isOpen ? openPos : closedPos;
            if (rattleTimer > 0f)
            {
                rattleTimer -= Time.deltaTime;
                target += new Vector3(Mathf.Sin(rattleTimer * 55f) * 0.12f, 0f, 0f);
            }
            movingLeaf.localPosition = Vector3.Lerp(movingLeaf.localPosition, target, Time.deltaTime * slideSpeed);
        }
    }
}
