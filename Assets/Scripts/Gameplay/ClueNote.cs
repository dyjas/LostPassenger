using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Readable trip-comedy note scattered around Frankfurt Airport at 3:00 AM.
    /// Reveals one digit of the randomized 4-digit Café Safe keypad code!
    /// </summary>
    public class ClueNote : MonoBehaviour
    {
        public string noteTitle = "SCRIBBLED NOTE";
        public int digitIndex; // 0..3
        public string noteBodyTemplate = "Digit {0}: {1}";
        public bool wasRead { get; private set; }

        public string PromptText => wasRead ? $"[E] RE-READ {noteTitle}" : $"[E] READ {noteTitle}";

        public void Interact()
        {
            wasRead = true;
            var dir = NightAirportDirector.Instance;
            if (dir == null) return;
            AirportAudio.Instance?.PlayPickup();
            string body = dir.FormatClueText(digitIndex, noteBodyTemplate);
            dir.OpenNoteModal(noteTitle, body);
        }
    }
}
