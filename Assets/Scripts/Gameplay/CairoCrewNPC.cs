using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum CrewMemberKind
    {
        Casper,
        Mateusz,
        Peter
    }

    /// <summary>
    /// Makes Casper, Mateusz, and Peter outside Star View Inn actually react to your trip progress!
    /// Press [E] near any friend to hear dynamic banter tied to bags returned, money left,
    /// Downtown Cairo, vault status, and the Keffiyeh Seller finale.
    /// </summary>
    public class CairoCrewNPC : MonoBehaviour
    {
        public CrewMemberKind member = CrewMemberKind.Casper;
        public float interactRadius = 3.6f;

        private InputAction eKey;
        private float cd;

        private void Awake()
        {
            eKey = new InputAction($"CrewE_{member}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        public string GetDisplayName() => member switch
        {
            CrewMemberKind.Casper => "CASPER",
            CrewMemberKind.Mateusz => "MATEUSZ",
            _ => "PETER"
        };

        private void Update()
        {
            if (cd > 0f) cd -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null || cd > 0f) return;
            if (dir.ActiveVehicle != null) return;

            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cd = 0.8f;
                Speak(dir);
            }
        }

        public void Speak(CairoDirector dir)
        {
            if (dir == null) return;
            int bags = HotelBagDrop.Instance != null ? HotelBagDrop.Instance.bagsOpened : 0;
            bool broke = dir.Dollars <= 3;

            string line;
            Color col;
            if (dir.KeffiyehUnlocked)
            {
                line = member switch
                {
                    CrewMemberKind.Casper => "We're set!! Head up Al Mansoureya Rd to the Keffiyeh Seller at the Great Pyramid!",
                    CrewMemberKind.Mateusz => "Don't forget to flex the 2 Zilla coin + Sphinx Medallion on the boss!",
                    _ => "I swear I won't lose my passport again... probably."
                };
                col = Palette.AccentGold;
            }
            else if (broke)
            {
                line = member switch
                {
                    CrewMemberKind.Casper => "bro you literally have $0 left — enjoy FREE pita at the restaurant while we eat!",
                    CrewMemberKind.Mateusz => "Why did you exchange everything to USD and blow it in Giza? Try the Pawn or Downtown Bus!",
                    _ => "Wait... does still water cost extra?"
                };
                col = Palette.HazardRed;
            }
            else if (bags < 2)
            {
                line = member switch
                {
                    CrewMemberKind.Casper => $"My bag & Peter's suitcase are still out there ({bags}/2 in Room 304). Bring them [G] home to open!",
                    CrewMemberKind.Mateusz => "Check the Exchange Vault notes too — nobody in Giza wants Polish zloty or USD!",
                    _ => "I literally landed with everyone's bags... I just forgot where I put them."
                };
                col = Palette.PropTealLight;
            }
            else if (!dir.HasEgpPack)
            {
                line = member switch
                {
                    CrewMemberKind.Casper => "Nice, both bags are safe in Room 304! Now find the 4 notes and crack the Exchange Vault for EGP!",
                    CrewMemberKind.Mateusz => "Catch the green Capital Bus 122 right here on Hotel Blvd if you want to check Downtown Cairo!",
                    _ => "Do we need an eSIM or can I just wave at camels?"
                };
                col = Palette.AccentGold;
            }
            else
            {
                line = member switch
                {
                    CrewMemberKind.Casper => $"Stops done: {dir.StopsDone}/{dir.totalStops}. Don't overpay Supa for $10 cigs!",
                    CrewMemberKind.Mateusz => "Hit the Luxury Bistro & Ice Cream Parlor next, then straight to the Pyramids!",
                    _ => "Should I buy Siri perfume? She said she hates it so obviously YES."
                };
                col = Palette.PropTealLight;
            }

            AirportAudio.Instance?.PlayPickup();
            dir.ShowChat(GetDisplayName(), line, col);
        }
    }
}
