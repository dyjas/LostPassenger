using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum DowntownStopKind
    {
        ExchangeBooth,
        DutyFree,
        ShawarmaCart
    }

    /// <summary>
    /// Downtown Cairo Center 3-stop mini-quest ("The $200 USD Panic")!
    /// Complete Exchange Booth -> Duty Free Shop -> Shawarma Cart to earn +$40 USD bonus,
    /// extra snacks, and +20% Friends' Patience!
    /// </summary>
    public class CairoDowntownStop : MonoBehaviour
    {
        public DowntownStopKind stopKind = DowntownStopKind.ExchangeBooth;
        public string promptLabel = "[E] DOWNTOWN STOP";
        public float interactRadius = 4.6f;

        public bool Completed { get; private set; }

        public static bool ExchangeDone { get; private set; }
        public static bool DutyFreeDone { get; private set; }
        public static bool ShawarmaDone { get; private set; }
        public static int CompletedCount => (ExchangeDone ? 1 : 0) + (DutyFreeDone ? 1 : 0) + (ShawarmaDone ? 1 : 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ExchangeDone = false;
            DutyFreeDone = false;
            ShawarmaDone = false;
        }

        private InputAction eKey;

        private void Awake()
        {
            eKey = new InputAction($"DtStop_{name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (Completed) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;
            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                Trigger(dir);
            }
        }

        public void Trigger(CairoDirector dir)
        {
            if (Completed || dir == null) return;
            var inv = dir.player != null ? dir.player.GetComponent<CairoSnackInventory>() : null;

            switch (stopKind)
            {
                case DowntownStopKind.ExchangeBooth:
                    Completed = true;
                    ExchangeDone = true;
                    dir.AddDollars(10);
                    AirportAudio.Instance?.PlayCashRegister();
                    FriendsPatienceHUD.Instance?.AddPatience(6f, "Got Downtown Voucher!");
                    dir.ShowBanner($"DOWNTOWN QUEST ({CompletedCount}/3): +$10 & VOUCHER!", Palette.AccentGold);
                    dir.ShowChat("MONEY CHANGER", "bro USD is useless here too — take this Duty Free voucher + 10 bucks!", Palette.PropTealLight);
                    break;

                case DowntownStopKind.DutyFree:
                    Completed = true;
                    DutyFreeDone = true;
                    if (inv != null) { inv.AddCig(2); inv.AddSchweppes(1); }
                    AirportAudio.Instance?.PlayCanClink();
                    FriendsPatienceHUD.Instance?.AddPatience(10f, "Duty Free haul!");
                    dir.ShowBanner($"DOWNTOWN QUEST ({CompletedCount}/3): DUTY FREE HAUL!", Palette.AccentGold);
                    dir.ShowChat("PETER", "remember the 2 bottles per passport + cigar from Poland?! +2 cigs [3]!", Palette.AccentGold);
                    break;

                case DowntownStopKind.ShawarmaCart:
                    Completed = true;
                    ShawarmaDone = true;
                    if (dir.Dollars >= 4) dir.Spend(4);
                    dir.CalmParanoia();
                    dir.player?.RefillStamina();
                    if (inv != null) inv.AddLays(1);
                    AirportAudio.Instance?.PlayPickup();
                    dir.ShowBanner($"DOWNTOWN QUEST ({CompletedCount}/3): FRESH SHAWARMA!", Palette.PropTealLight);
                    dir.ShowChat("SHAWARMA GUY", "best street shawarma in Downtown Cairo my friend!", Palette.PropTealLight);
                    break;
            }

            if (CompletedCount >= 3)
            {
                dir.AddDollars(40);
                AirportAudio.Instance?.PlayCashRegister();
                FriendsPatienceHUD.Instance?.AddPatience(20f, "DOWNTOWN LEGEND!!");
                dir.ShowBanner("DOWNTOWN RUN COMPLETE! +$40 USD BONUS!", Palette.AccentGold);
                dir.ShowChat("CASPER", "OK THAT BUS TRIP WAS WORTH IT!! Grab the green bus back to Giza!", Palette.AccentGold);
            }
        }
    }
}
