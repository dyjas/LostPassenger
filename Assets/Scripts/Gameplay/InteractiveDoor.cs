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

        public enum DoorKeyRequirement { None, BlueKeycard, GreenKeycard, RedKeycard, PowerOnline }

        public Vector3 openOffset = new Vector3(3.4f, 0f, 0f);
        public float slideSpeed = 5.5f;
        public bool isLocked;
        public bool requiresKeycard;
        public DoorKeyRequirement keyRequirement = DoorKeyRequirement.None;
        public bool isOpen;
        public bool triggersBaggageUnlock;

        private Vector3 closedPos;
        private Vector3 openPos;
        private float rattleTimer;

        private DoorKeyRequirement EffectiveReq
        {
            get
            {
                if (keyRequirement != DoorKeyRequirement.None) return keyRequirement;
                return requiresKeycard ? DoorKeyRequirement.RedKeycard : DoorKeyRequirement.None;
            }
        }

        private bool CanUnlock(NightAirportDirector d)
        {
            if (d == null) return false;
            return EffectiveReq switch
            {
                DoorKeyRequirement.BlueKeycard => d.HasBlueKeycard,
                DoorKeyRequirement.GreenKeycard => d.HasGreenKeycard,
                DoorKeyRequirement.RedKeycard => d.HasKeycard,
                DoorKeyRequirement.PowerOnline => d.PowerRestored,
                _ => true
            };
        }

        public string PromptText
        {
            get
            {
                if (isLocked)
                {
                    var d = NightAirportDirector.Instance;
                    var req = EffectiveReq;
                    if (req != DoorKeyRequirement.None && CanUnlock(d))
                    {
                        string withWhat = req switch
                        {
                            DoorKeyRequirement.BlueKeycard => "BLUE KEYCARD",
                            DoorKeyRequirement.GreenKeycard => "GREEN KEYCARD",
                            DoorKeyRequirement.RedKeycard => "RED KEYCARD",
                            DoorKeyRequirement.PowerOnline => "POWER ONLINE!",
                            _ => "KEY"
                        };
                        return $"[E] UNLOCK {doorLabel} ({withWhat})";
                    }
                    return req switch
                    {
                        DoorKeyRequirement.BlueKeycard => $"[E] LOCKED — NEED BLUE KEYCARD (CAFÉ SAFE)",
                        DoorKeyRequirement.GreenKeycard => $"[E] LOCKED — NEED GREEN KEYCARD (LOCKERS)",
                        DoorKeyRequirement.RedKeycard => $"[E] LOCKED — NEED RED KEYCARD (CHIEF)",
                        DoorKeyRequirement.PowerOnline => $"[E] NO POWER — SOLVE SERVER ROOM BOARD",
                        _ => $"[E] LOCKED ({doorLabel})"
                    };
                }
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
                var req = EffectiveReq;
                if (req != DoorKeyRequirement.None && CanUnlock(dir))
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
                    string hint = req switch
                    {
                        DoorKeyRequirement.BlueKeycard => "LOCKED — Crack the Closed Café Safe code for the BLUE KEYCARD!",
                        DoorKeyRequirement.GreenKeycard => "LOCKED — Check the Staff Lockers for the GREEN KEYCARD!",
                        DoorKeyRequirement.RedKeycard => "LOCKED — KO the Security Chief for the RED KEYCARD!",
                        DoorKeyRequirement.PowerOnline => "NO POWER — Slot 3 fuses & solve the Server Room breaker board!",
                        _ => $"{doorLabel} is locked from the other side!"
                    };
                    dir?.ShowChat("SYSTEM", hint, Core.Palette.HazardRed);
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
