using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Locked Closed Café Safe requiring the randomized 4-digit keypad code.
    /// Entering the right code unlocks the Blue Staff Keycard; wrong code buzzes & alerts guards!
    /// </summary>
    public class KeypadSafe : MonoBehaviour
    {
        public string safeLabel = "CAFÉ MANAGER SAFE";
        public Renderer statusLight;
        public Material unlockedMat;
        public bool IsUnlocked { get; private set; }

        public string PromptText => IsUnlocked ? $"{safeLabel} (UNLOCKED)" : $"[E] ENTER CODE — {safeLabel}";

        public void Interact()
        {
            if (IsUnlocked) return;
            var dir = NightAirportDirector.Instance;
            if (dir == null) return;
            AirportAudio.Instance?.PlayFlashlight();
            dir.OpenKeypadModal(this);
        }

        public void MarkUnlocked()
        {
            IsUnlocked = true;
            if (statusLight != null && unlockedMat != null)
                statusLight.sharedMaterial = unlockedMat;
        }
    }
}
