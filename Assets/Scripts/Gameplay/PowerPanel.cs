using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Main Server Room Fuse & Voltage Breaker Puzzle!
    /// Slot 3 Fuses, then toggle switches A/B/C/D to hit the target voltage.
    /// Restoring power shuts down all CCTV cameras, unlocks the Tarmac Gate, and makes noise!
    /// </summary>
    public class PowerPanel : MonoBehaviour
    {
        public string panelLabel = "SERVER POWER BOARD";
        public Renderer statusLight;
        public Material onlineMat;
        public bool IsOnline { get; private set; }

        public string PromptText
        {
            get
            {
                if (IsOnline) return $"{panelLabel} (ONLINE)";
                var d = NightAirportDirector.Instance;
                int f = d != null ? d.FusesCollected : 0;
                return f < 3 ? $"[E] {panelLabel} (FUSES {f}/3)" : $"[E] SOLVE {panelLabel}";
            }
        }

        public void Interact()
        {
            if (IsOnline) return;
            var dir = NightAirportDirector.Instance;
            if (dir == null) return;
            AirportAudio.Instance?.PlayFlashlight();
            dir.OpenPowerModal(this);
        }

        public void MarkOnline()
        {
            IsOnline = true;
            if (statusLight != null && onlineMat != null)
                statusLight.sharedMaterial = onlineMat;
        }
    }
}
