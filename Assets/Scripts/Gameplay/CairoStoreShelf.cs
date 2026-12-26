using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum CairoSnackKind { Schweppes, Lays }

    /// <summary>
    /// Interactive Mini-Mart fridge or chip rack in Giza!
    /// Press [E] close by to grab a cold Schweppes can or Lay's bag ($2, or free if broke!).
    /// </summary>
    public class CairoStoreShelf : MonoBehaviour
    {
        public CairoSnackKind snackKind = CairoSnackKind.Schweppes;
        public int priceDollars = 2;
        public float interactRadius = 4.2f;

        private InputAction eKey;
        private float cd;

        private void Awake()
        {
            eKey = new InputAction($"Shelf_{name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            if (cd > 0f) cd -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;

            float d = Vector3.Distance(dir.player.transform.position, transform.position);
            if (d <= interactRadius && cd <= 0f && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                cd = 0.6f;
                var inv = dir.player.GetComponent<CairoSnackInventory>();
                if (inv == null) return;

                bool free = dir.Dollars < priceDollars;
                if (!free) dir.Spend(priceDollars);
                AirportAudio.Instance?.PlayPickup();

                if (snackKind == CairoSnackKind.Schweppes)
                {
                    inv.AddSchweppes(1);
                    dir.ShowBanner(free ? "FREE SCHWEPPES!" : "BOUGHT SCHWEPPES (-$2)", Palette.AccentGold);
                    dir.ShowChat("CASHIER", free ? "broke tourist! take one Schweppes free!" : "coldest Schweppes in Giza my friend!", Palette.AccentGold);
                }
                else
                {
                    inv.AddLays(1);
                    dir.ShowBanner(free ? "FREE LAY'S!" : "BOUGHT LAY'S (-$2)", Palette.HazardOrange);
                    dir.ShowChat("CASHIER", free ? "free Lay's for the boys!" : "fresh Lay's! eat up before Pyramids!", Palette.PropTealLight);
                }
            }
        }
    }
}
