using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Luggage return & open-for-loot zone inside Star View Inn Suite 304!
    /// Bring Peter's Suitcase or Casper's Bag here (carry with [G] or drop inside the rug),
    /// then press [E] to open the bag and loot cash, snacks, and bonus Squad Patience!
    /// </summary>
    public class HotelBagDrop : MonoBehaviour
    {
        public static HotelBagDrop Instance { get; private set; }

        public float acceptRadius = 4.2f;
        public int bagsOpened { get; private set; }

        private InputAction eKey;

        private void Awake()
        {
            Instance = this;
            eKey = new InputAction("HotelBagE", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() { eKey?.Dispose(); if (Instance == this) Instance = null; }

        public GrabbableLoot FindReadyFriendBag()
        {
            var loots = FindObjectsByType<GrabbableLoot>();
            foreach (var l in loots)
            {
                if (l == null || l.Delivered || !l.isFriendBag) continue;
                float d = Vector3.Distance(
                    new Vector3(l.transform.position.x, 0f, l.transform.position.z),
                    new Vector3(transform.position.x, 0f, transform.position.z));
                if (d <= acceptRadius) return l;
            }
            return null;
        }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            var ready = FindReadyFriendBag();
            if (ready == null) return;

            float pd = Vector3.Distance(dir.player.transform.position, transform.position);
            if (pd <= acceptRadius + 2.5f && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                OpenBag(ready, dir);
            }
        }

        private void OpenBag(GrabbableLoot bag, CairoDirector dir)
        {
            int val = bag.sellValue;
            string label = bag.lootLabel;
            int sch = bag.bonusSchweppes;
            int lays = bag.bonusLays;
            int coins = bag.bonusCoins;

            bag.MarkDelivered();
            bagsOpened++;
            dir.AddDollars(val);
            var inv = dir.player != null ? dir.player.GetComponent<CairoSnackInventory>() : null;
            if (inv != null)
            {
                if (sch > 0) inv.AddSchweppes(sch);
                if (lays > 0) inv.AddLays(lays);
                if (coins > 0) inv.AddCoins(coins);
            }
            AirportAudio.Instance?.PlayCashRegister();
            string noteBody = label.Contains("PETER")
                ? $"Peter's suitcase finally made it inside Room 304! Found ${val} USD plus snacks inside. Crew bags returned: {bagsOpened}/2."
                : $"Casper's duffel bag is back safe in Room 304! Found ${val} USD, snacks & souvenir coins inside. Crew bags returned: {bagsOpened}/2.";
            CairoJournal.Instance?.RecordMilestone($"bag_{label}", $"{label} RETURNED", noteBody, "TRIP LOG");
            FriendsPatienceHUD.Instance?.AddPatience(+14f, $"FOUND {label} ({bagsOpened}/2)!");
            string bannerTail = bagsOpened >= 2 ? "ALL BAGS SAFE! CHECK VAULT!" : $"({bagsOpened}/2 BAGS)";
            dir.ShowBanner($"OPENED {label}! +${val} USD • {bannerTail}", Palette.AccentGold);
            dir.ShowChat("CASPER", bagsOpened >= 2
                ? $"YES!! Both bags are safe in Room 304! Found ${val} USD inside — now crack the Exchange Vault for EGP!"
                : $"YES!! You got {label} back to Room 304 ({bagsOpened}/2)! Found ${val} USD inside!", Palette.PropTealLight);
            dir.NotifyProgressChanged();
        }
    }
}
