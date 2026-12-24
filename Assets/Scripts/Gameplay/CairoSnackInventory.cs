using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// First-person Giza everyday snack & drink inventory!
    /// Press 1 (Schweppes) or 2 (Lay's) to hold the physical 3D item, LMB to sip/crunch!
    /// - Schweppes: refills 100% stamina + 4s refreshing sprint boost!
    /// - Lay's Chips: calms Hashish Paranoia Mode immediately + hilarious chat reaction!
    /// </summary>
    public class CairoSnackInventory : MonoBehaviour
    {
        public GameObject schweppesViewmodel;
        public GameObject laysViewmodel;
        public TextMeshProUGUI snackHudText;

        public int SchweppesCount { get; private set; } = 1;
        public int LaysCount { get; private set; } = 1;
        public int SelectedSlot { get; private set; } // 0 = hands, 1 = Schweppes, 2 = Lay's

        private InputAction key0, key1, key2, useKey;
        private float useAnim;

        private void Awake()
        {
            key0 = new InputAction("SnackNone", InputActionType.Button, "<Keyboard>/3");
            key1 = new InputAction("SnackSchweppes", InputActionType.Button, "<Keyboard>/1");
            key2 = new InputAction("SnackLays", InputActionType.Button, "<Keyboard>/2");
            useKey = new InputAction("SnackUse", InputActionType.Button, "<Mouse>/leftButton");
        }

        private void OnEnable() { key0?.Enable(); key1?.Enable(); key2?.Enable(); useKey?.Enable(); RefreshUI(); }
        private void OnDisable() { key0?.Disable(); key1?.Disable(); key2?.Disable(); useKey?.Disable(); }
        private void OnDestroy() { key0?.Dispose(); key1?.Dispose(); key2?.Dispose(); useKey?.Dispose(); }

        public void AddSchweppes(int amt = 1) { SchweppesCount += amt; Select(1); RefreshUI(); }
        public void AddLays(int amt = 1) { LaysCount += amt; Select(2); RefreshUI(); }

        public void Select(int slot)
        {
            SelectedSlot = slot;
            if (schweppesViewmodel != null) schweppesViewmodel.SetActive(slot == 1 && SchweppesCount > 0);
            if (laysViewmodel != null) laysViewmodel.SetActive(slot == 2 && LaysCount > 0);
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (snackHudText == null) return;
            string sTag = SelectedSlot == 1 ? "> " : "";
            string lTag = SelectedSlot == 2 ? "> " : "";
            snackHudText.text = $"{sTag}[1] SCHWEPPES x{SchweppesCount}   •   {lTag}[2] LAY'S x{LaysCount}   •   [LMB] CONSUME";
        }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;

            if (key1.WasPressedThisFrame()) Select(1);
            if (key2.WasPressedThisFrame()) Select(2);
            if (key0.WasPressedThisFrame()) Select(0);

            if (useAnim > 0f)
            {
                useAnim -= Time.deltaTime;
                float kick = Mathf.Sin(Mathf.Clamp01(useAnim / 0.24f) * Mathf.PI) * 0.14f;
                if (schweppesViewmodel != null && schweppesViewmodel.activeSelf)
                    schweppesViewmodel.transform.localPosition = new Vector3(0.32f, -0.22f + kick, 0.50f - kick * 0.4f);
                if (laysViewmodel != null && laysViewmodel.activeSelf)
                    laysViewmodel.transform.localPosition = new Vector3(0.32f, -0.22f + kick, 0.52f - kick * 0.4f);
            }

            if (useKey.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked)
            {
                if (SelectedSlot == 1 && SchweppesCount > 0)
                {
                    SchweppesCount--;
                    useAnim = 0.24f;
                    AirportAudio.Instance?.PlayCanClink();
                    dir.player?.RefillStamina();
                    dir.player?.ApplySpeedBoost(1.32f, 4.2f);
                    dir.ShowBanner("FIZZY SCHWEPPES! +STAMINA", Palette.AccentGold);
                    dir.ShowChat("PETER", "ahhh ice-cold Schweppes in Giza!! best drink on earth", Palette.AccentGold);
                    Select(SchweppesCount > 0 ? 1 : (LaysCount > 0 ? 2 : 0));
                }
                else if (SelectedSlot == 2 && LaysCount > 0)
                {
                    LaysCount--;
                    useAnim = 0.24f;
                    AirportAudio.Instance?.PlayPickup();
                    dir.CalmParanoia();
                    dir.ShowBanner("CRUNCH! LAY'S CHIPS!", Palette.HazardOrange);
                    dir.ShowChat("CASPER", "everyday Cairo lunch: Lay's chips & Schweppes!", Palette.PropTealLight);
                    Select(LaysCount > 0 ? 2 : (SchweppesCount > 0 ? 1 : 0));
                }
            }
        }
    }
}
