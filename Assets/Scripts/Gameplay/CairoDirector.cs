using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Director for Level 3: Giza Open World — "THE LOST PASSPORT & PYRAMID HEIST".
    /// Hard Resident Evil-style puzzle chain across the whole district:
    /// 1) 4 Clue Notes -> Randomized 4-Digit Exchange Vault -> EGP Pack (+$25!)
    /// 2) 3 Ancient Tablets -> Randomized 3-Rune Sphinx Pedestal -> Sphinx Medallion!
    /// 3) 4 Bazaar Story Stops (Cig Shop, Perfume, Free Pita, Ice Cream Paranoia)
    /// 4) Keffiyeh Seller Finale (requires ALL 3 above!) -> Win Peter's Missing Passport!
    /// </summary>
    public class CairoDirector : MonoBehaviour
    {
        public static CairoDirector Instance { get; private set; }

        public FPPlayerController player;
        public Camera playerCamera;
        public int startDollars = 40;
        public int totalStops = 4;
        public int totalMemories = 5;
        public int totalChests = 6;

        [Header("UI")]
        public GameObject titlePanel;
        public GameObject hudPanel;
        public GameObject endPanel;
        public Button playButton;
        public Button restartButton;
        public Button menuButton;
        public TextMeshProUGUI walletText;
        public TextMeshProUGUI zoneText;
        public TextMeshProUGUI checklistText;
        public TextMeshProUGUI bannerText;
        public Image paranoiaVignette;
        public GameObject chatBubble;
        public TextMeshProUGUI chatSenderText;
        public TextMeshProUGUI chatMessageText;
        public Image chatAccent;
        public TextMeshProUGUI endTitleText;
        public TextMeshProUGUI endSubText;

        [Header("Story Choice Modal")]
        public GameObject choiceModal;
        public TextMeshProUGUI choiceTitleText;
        public TextMeshProUGUI choiceBodyText;
        public Button choiceBtnA;
        public Button choiceBtnB;
        public TextMeshProUGUI choiceLabelA;
        public TextMeshProUGUI choiceLabelB;

        [Header("Giza Puzzle Modals")]
        public GameObject noteModal;
        public TextMeshProUGUI noteTitleText;
        public TextMeshProUGUI noteBodyText;
        public Button noteCloseBtn;

        public GameObject vaultModal;
        public TextMeshProUGUI vaultDisplayText;
        public TextMeshProUGUI vaultFeedbackText;
        public Button[] vaultDigitBtns; // 0..9
        public Button vaultClearBtn;
        public Button vaultEnterBtn;
        public Button vaultCloseBtn;

        public GameObject sphinxModal;
        public TextMeshProUGUI sphinxDisplayText;
        public TextMeshProUGUI sphinxFeedbackText;
        public Button[] sphinxRuneBtns; // SUN, CAMEL, SCARAB, EYE
        public Button sphinxClearBtn;
        public Button sphinxCloseBtn;
        public GameObject promptPill;
        public TextMeshProUGUI promptPillText;

        public bool IsRunning { get; private set; }
        public bool IsModalOpen { get; private set; }
        public int LastModalCloseFrame { get; private set; } = -1;
        public bool ParanoiaActive { get; private set; }
        public int Dollars { get; private set; }
        public int StopsDone { get; private set; }
        public int MemoriesFound { get; private set; }
        public int ChestsOpened { get; private set; }
        public int ScamsDodged { get; private set; }
        public bool HasBrassKey { get; private set; }
        public GizaVehicle ActiveVehicle { get; private set; }
        public bool HasEgpPack { get; private set; }
        public bool HasSphinxMedallion { get; private set; }
        public bool HasTwoZillaCoin { get; private set; }
        public int BagsReturned => HotelBagDrop.Instance != null ? HotelBagDrop.Instance.bagsOpened : 0;
        public bool CigDone { get; private set; }
        public bool PerfumeDone { get; private set; }
        public bool DinnerDone { get; private set; }
        public bool IceCreamDone { get; private set; }
        public string VaultCode { get; private set; } = "5274";
        public string[] SphinxOrder { get; private set; } = { "SUN", "CAMEL", "SCARAB" };

        public bool KeffiyehUnlocked => BagsReturned >= 2 && StopsDone >= totalStops && HasEgpPack && HasSphinxMedallion;

        private readonly string[] runeNames = { "SUN", "CAMEL", "SCARAB", "EYE" };
        private readonly System.Collections.Generic.List<string> sphinxEntry = new();
        private string vaultEntry = "";
        private GizaKeypadVault activeVault;
        private GizaSphinxPuzzle activeSphinx;

        private float chatTimer;
        private float bannerTimer;
        private float paranoiaTimer;
        private float hudRefreshTimer;
        private float baseFov = 70f;
        private bool ended;
        private int lastInteractFrame = -1;
        private System.Action pendingChoiceA;
        private System.Action pendingChoiceB;
        private InputAction restartKey;
        private InputAction menuKey;
        private InputAction escKey;
        private InputAction shoveKey;

        private void Awake()
        {
            Instance = this;
            restartKey = new InputAction("CairoRestart", InputActionType.Button, "<Keyboard>/r");
            menuKey = new InputAction("CairoMenu", InputActionType.Button, "<Keyboard>/m");
            escKey = new InputAction("CairoEsc", InputActionType.Button, "<Keyboard>/escape");
            shoveKey = new InputAction("CairoShove", InputActionType.Button, "<Keyboard>/f");
            RollPuzzles();
        }

        private void RollPuzzles()
        {
            VaultCode = $"{Random.Range(1, 10)}{Random.Range(1, 10)}{Random.Range(1, 10)}{Random.Range(1, 10)}";
            var pool = new System.Collections.Generic.List<string>(runeNames);
            SphinxOrder = new string[3];
            for (int i = 0; i < 3; i++)
            {
                int pick = Random.Range(0, pool.Count);
                SphinxOrder[i] = pool[pick];
                pool.RemoveAt(pick);
            }
        }

        private void OnEnable() { restartKey?.Enable(); menuKey?.Enable(); escKey?.Enable(); shoveKey?.Enable(); }
        private void OnDisable() { restartKey?.Disable(); menuKey?.Disable(); escKey?.Disable(); shoveKey?.Disable(); }
        private void OnDestroy() { restartKey?.Dispose(); menuKey?.Dispose(); escKey?.Dispose(); shoveKey?.Dispose(); if (Instance == this) Instance = null; }

        private void Start()
        {
            Dollars = startDollars;
            if (playerCamera != null) baseFov = playerCamera.fieldOfView;
            if (playButton != null) playButton.onClick.AddListener(StartCairo);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            if (menuButton != null) menuButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
            if (choiceBtnA != null) choiceBtnA.onClick.AddListener(() => PickChoice(true));
            if (choiceBtnB != null) choiceBtnB.onClick.AddListener(() => PickChoice(false));

            if (noteCloseBtn != null) noteCloseBtn.onClick.AddListener(CloseAllModals);
            if (vaultCloseBtn != null) vaultCloseBtn.onClick.AddListener(CloseAllModals);
            if (vaultClearBtn != null) vaultClearBtn.onClick.AddListener(() => { vaultEntry = ""; RefreshVaultUI("CLEARED"); });
            if (vaultEnterBtn != null) vaultEnterBtn.onClick.AddListener(SubmitVaultCode);
            if (vaultDigitBtns != null)
            {
                for (int i = 0; i < vaultDigitBtns.Length; i++)
                {
                    int d = i;
                    if (vaultDigitBtns[i] != null) vaultDigitBtns[i].onClick.AddListener(() => PressVaultDigit(d));
                }
            }

            if (sphinxCloseBtn != null) sphinxCloseBtn.onClick.AddListener(CloseAllModals);
            if (sphinxClearBtn != null) sphinxClearBtn.onClick.AddListener(() => { sphinxEntry.Clear(); RefreshSphinxUI("DIALS RESET"); });
            if (sphinxRuneBtns != null)
            {
                for (int i = 0; i < sphinxRuneBtns.Length && i < runeNames.Length; i++)
                {
                    string r = runeNames[i];
                    if (sphinxRuneBtns[i] != null) sphinxRuneBtns[i].onClick.AddListener(() => PressSphinxRune(r));
                }
            }

            if (titlePanel != null) titlePanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (choiceModal != null) choiceModal.SetActive(false);
            if (noteModal != null) noteModal.SetActive(false);
            if (vaultModal != null) vaultModal.SetActive(false);
            if (sphinxModal != null) sphinxModal.SetActive(false);
            if (chatBubble != null) chatBubble.SetActive(false);
            if (paranoiaVignette != null) paranoiaVignette.color = new Color(0.55f, 0.16f, 0.85f, 0f);
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            RefreshHUD();
        }

        public void StartCairo()
        {
            IsRunning = true;
            IsModalOpen = false;
            ended = false;
            Dollars = startDollars;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
            if (endPanel != null) endPanel.SetActive(false);
            if (player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
            if (CairoAmbienceAudio.Instance == null)
                gameObject.AddComponent<CairoAmbienceAudio>();
            LevelIntroCard.Show("DAY 2  •  CAIRO, EGYPT", "Peter finally landed with everyone's bags — broke, no eSIM, only USD.\nReturn the bags to Room 304, earn EGP & recover the passport!", 2.8f);
            ShowChat("CASPER", "Peter LOST his passport! Return our bags to Room 304, crack the Vault & hit the bazaar!", Palette.AccentGold);
            RefreshHUD();
        }

        public void SetJournalOpenState(bool open)
        {
            IsModalOpen = open;
        }

        public bool TryConsumeInteract()
        {
            if (PauseMenuController.IsPaused) return false;
            if (lastInteractFrame == Time.frameCount) return false;
            lastInteractFrame = Time.frameCount;
            return true;
        }

        public void CloseAllModals()
        {
            if (IsModalOpen) LastModalCloseFrame = Time.frameCount;
            IsModalOpen = false;
            if (choiceModal != null) choiceModal.SetActive(false);
            if (noteModal != null) noteModal.SetActive(false);
            if (vaultModal != null) vaultModal.SetActive(false);
            if (sphinxModal != null) sphinxModal.SetActive(false);
            if (CairoJournal.Instance != null)
                CairoJournal.Instance.ForceClose();
            if (CairoHaggleMinigame.Instance != null && CairoHaggleMinigame.Instance.IsPlaying)
                CairoHaggleMinigame.Instance.Close();
            if (CairoCasino.Instance != null && CairoCasino.Instance.IsOpen)
                CairoCasino.Instance.ForceClose();
            if (IsRunning && !ended && player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
        }

        public void OpenGizaNote(GizaClueNote note)
        {
            if (note == null || noteModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            noteModal.SetActive(true);
            string val = note.noteKind == GizaNoteKind.VaultDigit
                ? VaultCode[Mathf.Clamp(note.index, 0, VaultCode.Length - 1)].ToString()
                : (note.noteKind == GizaNoteKind.SphinxOrder
                    ? SphinxOrder[Mathf.Clamp(note.index, 0, SphinxOrder.Length - 1)]
                    : "");
            string resolved = note.noteKind == GizaNoteKind.DiaryLore
                ? note.bodyTemplate
                : string.Format(note.bodyTemplate, note.index + 1, val);
            if (noteTitleText != null) noteTitleText.text = note.title;
            if (noteBodyText != null) noteBodyText.text = resolved;
            CairoJournal.Instance?.RecordNote(note, resolved);
            RefreshHUD();
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        public void OpenVaultModal(GizaKeypadVault vault)
        {
            if (vaultModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            activeVault = vault;
            vaultEntry = "";
            vaultModal.SetActive(true);
            RefreshVaultUI("4-DIGIT EXCHANGE VAULT CODE");
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        private void PressVaultDigit(int d)
        {
            if (vaultEntry.Length >= 4) return;
            vaultEntry += d.ToString();
            AirportAudio.Instance?.PlayFlashlight();
            RefreshVaultUI(vaultEntry.Length == 4 ? "PRESS OK TO UNLOCK" : "...");
        }

        private void RefreshVaultUI(string msg)
        {
            if (vaultDisplayText != null) vaultDisplayText.text = vaultEntry.PadRight(4, '_');
            if (vaultFeedbackText != null) vaultFeedbackText.text = msg;
        }

        public void SubmitVaultCode()
        {
            if (vaultEntry == VaultCode)
            {
                HasEgpPack = true;
                Dollars += 25;
                ScamsDodged++;
                AirportAudio.Instance?.PlayCashRegister();
                AirportAudio.Instance?.PlayKeycard();
                activeVault?.MarkUnlocked();
                CloseAllModals();
                ShowBanner("EGP PACK UNLOCKED! +$25!", Palette.PropTealLight);
                ShowChat("PETER", "OH THANK GOD!! REAL EGYPTIAN POUNDS (finally no begging Casper!)", Palette.PropTealLight);
                RefreshHUD();
            }
            else
            {
                vaultEntry = "";
                AirportAudio.Instance?.PlayDoorLocked();
                Spend(2);
                RefreshVaultUI("WRONG CODE! -$2 FEE!");
                ShowChat("VAULT ALARM", "incorrect pin! hustlers heard the buzzer!", Palette.HazardRed);
            }
        }

        public void OpenSphinxModal(GizaSphinxPuzzle sphinx)
        {
            if (sphinxModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            activeSphinx = sphinx;
            sphinxEntry.Clear();
            sphinxModal.SetActive(true);
            RefreshSphinxUI("MATCH 3 ANCIENT TABLETS (ORDER MATTERS!)");
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        private void PressSphinxRune(string rune)
        {
            if (sphinxEntry.Count >= 3) return;
            sphinxEntry.Add(rune);
            AirportAudio.Instance?.PlayCanClink();
            if (sphinxEntry.Count < 3)
            {
                RefreshSphinxUI($"PICKED {sphinxEntry.Count}/3");
                return;
            }

            bool match = sphinxEntry[0] == SphinxOrder[0] && sphinxEntry[1] == SphinxOrder[1] && sphinxEntry[2] == SphinxOrder[2];
            if (match)
            {
                HasSphinxMedallion = true;
                ScamsDodged++;
                AirportAudio.Instance?.PlayKeycard();
                activeSphinx?.MarkSolved();
                CloseAllModals();
                ShowBanner("SPHINX MEDALLION UNLOCKED!", Palette.AccentGold);
                ShowChat("CASPER", "NO WAY BRO ACTUALLY SOLVED THE SPHINX!! Bring it to the Keffiyeh Seller!", Palette.AccentGold);
                RefreshHUD();
            }
            else
            {
                sphinxEntry.Clear();
                AirportAudio.Instance?.PlayBonk();
                RefreshSphinxUI("WRONG ORDER! STONE LOCKED — TRY AGAIN!");
                TriggerParanoia(7f);
            }
        }

        private void RefreshSphinxUI(string msg)
        {
            if (sphinxDisplayText != null)
            {
                string a = sphinxEntry.Count > 0 ? sphinxEntry[0] : "___";
                string b = sphinxEntry.Count > 1 ? sphinxEntry[1] : "___";
                string c = sphinxEntry.Count > 2 ? sphinxEntry[2] : "___";
                sphinxDisplayText.text = $"{a}  •  {b}  •  {c}";
            }
            if (sphinxFeedbackText != null) sphinxFeedbackText.text = msg;
        }

        public void OpenStopChoice(CairoStoryStop stop)
        {
            if (stop == null || IsModalOpen) return;
            if (stop.stopKind == CairoStopKind.KeffiyehBoss && !KeffiyehUnlocked)
            {
                AirportAudio.Instance?.PlayDoorLocked();
                string missing = "";
                if (BagsReturned < 2) missing += $"Crew Bags ({BagsReturned}/2) ";
                if (!HasEgpPack) missing += "EGP Vault ";
                if (!HasSphinxMedallion) missing += "Sphinx Medallion ";
                if (StopsDone < totalStops) missing += $"Bazaar ({StopsDone}/{totalStops})";
                ShowBanner($"NEED: {missing.Trim()}", Palette.HazardOrange);
                ShowChat("KEFFIYEH SELLER", $"Wait my friend! Still missing: {missing.Trim()}! Finish the whole trip first!", Palette.AccentGold);
                return;
            }

            CloseAllModals();
            IsModalOpen = true;
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            if (choiceModal != null) choiceModal.SetActive(true);

            switch (stop.stopKind)
            {
                case CairoStopKind.CigShop:
                    SetChoiceUI("SUPA'S CIGARETTE SHOP",
                        "Supa grins behind the counter: \"Special price for my Polish friend! Only $10!\"\n(Normal price is literally $2...)",
                        "PAY $10 (+3 CIGS, SCAMMED)", () => { Spend(10); player?.GetComponent<CairoSnackInventory>()?.AddCig(3); MarkStop(stop, "Cig"); ShowChat("SUPA", "*laughs* fine take 3 fresh packs bro! [3]", Palette.HazardRed); },
                        "FLEX 2 ZILLA (-$2, +2 CIGS)", () => { Spend(2); player?.GetComponent<CairoSnackInventory>()?.AddCig(2); ScamsDodged++; MarkStop(stop, "Cig"); ShowChat("CASPER", "HAHA HE KNEW WE KNEW!! saved $8 & got cigs [3]!", Palette.PropTealLight); });
                    break;

                case CairoStopKind.PerfumeStall:
                    SetChoiceUI("EGYPTIAN PERFUME STALL",
                        "You remember Siri doesn't even like perfume...\nSuddenly enlightenment hits Peter.",
                        "BUY FOR SIRI (-$20, +2 SPRAY)", () => { Spend(20); player?.GetComponent<CairoSnackInventory>()?.AddPerfume(2); MarkStop(stop, "Perfume"); ShowChat("PETER", "broke now, but Siri's perfume [6] repels hustlers!", Palette.HazardOrange); },
                        "SMALL VIAL (-$5, +1 SPRAY)", () => { Spend(5); player?.GetComponent<CairoSnackInventory>()?.AddPerfume(1); ScamsDodged++; MarkStop(stop, "Perfume"); ShowChat("YOU", "smartest decision of the whole Cairo trip. [6]", Palette.PropTealLight); });
                    break;

                case CairoStopKind.Restaurant:
                    bool brokeAtDinner = Dollars <= 5;
                    SetChoiceUI("LUXURY-LOOKING RESTAURANT",
                        brokeAtDinner
                            ? "You only have $" + Dollars + " left! Everyone else ordered steaks & cocktails.\nThank god still water & pita are FREE..."
                            : "Everyone ordered steaks & cocktails.\nMenu says: still water & pita are FREE!",
                        "SPARKLING WATER (-$12, +2 H2O)", () => { Spend(12); player?.GetComponent<CairoSnackInventory>()?.AddSparklingWater(2); MarkStop(stop, "Dinner"); ShowChat("CASPER", "\"don't be ridiculous I'll buy you water\" — bro picked SPARKLING [5]!!", Palette.HazardRed); },
                        "FREE PITA + STILL WATER (+1 H2O)", () => { player?.GetComponent<CairoSnackInventory>()?.AddSparklingWater(1); ScamsDodged++; MarkStop(stop, "Dinner"); ShowChat("WAITER", brokeAtDinner ? "poor friend! free pita & still water [5] for you." : "smart tourist. free pita + water [5] for you!", Palette.PropTealLight); });
                    break;

                case CairoStopKind.IceCreamParanoia:
                    SetChoiceUI("DOWNTOWN ICE CREAM & HASHISH",
                        "Everyone else sobered up already.\nPeter smoked too much and thinks EVERYONE is staring...",
                        "RUN! (PARANOIA 18s)", () => { TriggerParanoia(18f); MarkStop(stop, "IceCream"); ShowChat("PETER", "EGYPTIAN JAIL!! EAT LAY'S [2] TO CALM DOWN!!", Palette.HazardRed); },
                        "GRAB CONE (-$4)", () => { Spend(4); TriggerParanoia(10f); MarkStop(stop, "IceCream"); ShowChat("CASPER", "relax bro eat a Lay's bag [2]!", Palette.AccentGold); });
                    break;

                case CairoStopKind.KeffiyehBoss:
                    string zillaLine = HasTwoZillaCoin
                        ? "And I see the LEGENDARY 2 Zilla Coin in your pocket — real Giza scholar!"
                        : "I heard you learned the 2 Zilla rule the hard way at Supa's!";
                    SetChoiceUI("KEFFIYEH SELLER — FINAL TEST",
                        "He holds Peter's LOST PASSPORT & a crisp keffiyeh scarf!\n" +
                        $"\"Bags returned to Room 304 ({BagsReturned}/2), real EGP from the Vault, Supa's cigs, Siri's perfume, free pita & ice cream paranoia — what a trip!\n" +
                        $"{zillaLine}\"",
                        "PAY $50 SCAM PRICE", () => { Spend(15); TriggerParanoia(10f); ShowChat("KEFFIYEH SELLER", "HAHA NO MY FRIEND — DON'T GET SCAMMED AT THE FINISH LINE! USE 2 ZILLA + EGP!", Palette.HazardRed); },
                        HasTwoZillaCoin ? "FLEX 2 ZILLA COIN + EGP + STORIES" : "OFFER 2 ZILLA + EGP + MEDALLION",
                        () => { ScamsDodged++; Finish(true); });
                    break;
            }
        }

        private void SetChoiceUI(string title, string body, string lblA, System.Action actA, string lblB, System.Action actB)
        {
            if (choiceTitleText != null) choiceTitleText.text = title;
            if (choiceBodyText != null) choiceBodyText.text = body;
            if (choiceLabelA != null) choiceLabelA.text = lblA;
            if (choiceLabelB != null) choiceLabelB.text = lblB;
            pendingChoiceA = actA;
            pendingChoiceB = actB;
        }

        private void PickChoice(bool isA)
        {
            AirportAudio.Instance?.PlayPickup();
            var act = isA ? pendingChoiceA : pendingChoiceB;
            IsModalOpen = false;
            if (choiceModal != null) choiceModal.SetActive(false);
            if (!ended && player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
            act?.Invoke();
            RefreshHUD();
        }

        private void MarkStop(CairoStoryStop stop, string tag)
        {
            if (stop != null) stop.MarkCompleted();
            switch (tag)
            {
                case "Cig": CigDone = true; break;
                case "Perfume": PerfumeDone = true; break;
                case "Dinner": DinnerDone = true; break;
                case "IceCream": IceCreamDone = true; break;
            }
            StopsDone++;
            ShowBanner(KeffiyehUnlocked ? "ALL READY! SEE KEFFIYEH SELLER!" : $"STOP DONE ({StopsDone}/{totalStops})", Palette.AccentGold);
        }

        public void SetRidingVehicle(GizaVehicle veh)
        {
            ActiveVehicle = veh;
        }

        public void OnChestOpened(string label, int bonusUsd, int sch, int lays, bool grantsKey)
        {
            ChestsOpened++;
            Dollars += bonusUsd;
            if (grantsKey) HasBrassKey = true;
            var inv = player != null ? player.GetComponent<CairoSnackInventory>() : null;
            if (inv != null)
            {
                if (sch > 0) inv.AddSchweppes(sch);
                if (lays > 0) inv.AddLays(lays);
            }
            string keyNote = grantsKey ? " + BRASS KEY!" : "";
            ShowBanner($"OPENED {label}: +${bonusUsd}{keyNote}", Palette.AccentGold);
            ShowChat("LOOT CHEST", grantsKey
                ? "FOUND THE BRASS KEY!! Unlocks the golden chests behind the Pyramids!"
                : $"Looted {label}: +${bonusUsd} USD, +{sch} Schweppes, +{lays} Lay's!",
                Palette.AccentGold);
            RefreshHUD();
        }

        public void CollectMemory(string name, string line, int bonus)
        {
            MemoriesFound++;
            Dollars += bonus;
            if (!string.IsNullOrEmpty(name) && name.ToUpperInvariant().Contains("2 ZILLA"))
            {
                HasTwoZillaCoin = true;
                CairoJournal.Instance?.RecordMilestone("mem_2zilla", "2 ZILLA COIN FOUND",
                    "Picked up the legendary 2 Zilla coin near the Plateau! Bring it to the Keffiyeh Seller finale!", "TRIP ITEM");
            }
            FriendsPatienceHUD.Instance?.AddPatience(+5f);
            ShowBanner($"CLUE {MemoriesFound}/{totalMemories}! +${bonus} USD", Palette.PropTealLight);
            ShowChat("PETER MEMORY", $"{name}: {line}", Palette.PropTealLight);
            RefreshHUD();
        }

        public void NotifyProgressChanged() => RefreshHUD();

        public void AddPhotoBonus(int bonus, string subject)
        {
            Dollars += bonus;
            FriendsPatienceHUD.Instance?.AddPatience(+4f);
            ShowBanner($"{subject}! +${bonus} USD", Palette.AccentGold);
            ShowChat("TRIP FEED", $"{subject} (+${bonus} USD)", Palette.AccentGold);
            RefreshHUD();
        }

        public void Spend(int amount)
        {
            Dollars = Mathf.Max(0, Dollars - amount);
            if (Dollars == 0) ShowBanner("0 USD! CHECK MINI-MART, PAWN, OR VAULT!", Palette.HazardRed);
            RefreshHUD();
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0) return true;
            if (Dollars < amount) return false;
            Dollars -= amount;
            RefreshHUD();
            return true;
        }

        public void AddDollars(int amount)
        {
            if (amount <= 0) return;
            Dollars += amount;
            RefreshHUD();
        }

        public void GetHustled(int amount, string line)
        {
            if (!IsRunning || ended || IsModalOpen) return;
            var inv = player != null ? player.GetComponent<CairoSnackInventory>() : null;
            bool hat = inv != null && inv.IsWearingEgyptHat;
            int finalAmt = hat ? Mathf.Max(1, amount / 2) : amount;
            AirportAudio.Instance?.PlayBonk();
            Spend(finalAmt);
            FriendsPatienceHUD.Instance?.AddPatience(hat ? -6f : -12f, hat ? "EGYPT HAT DISCOUNT!" : "GOT SCAMMED");
            ShowBanner(hat ? $"EGYPT HAT! -${finalAmt} (HALF!)" : $"SCAMMED! -${finalAmt} USD", hat ? Palette.AccentGold : Palette.HazardRed);
            ShowChat("STREET HUSTLER", hat ? "nice white EGYPT hat bro — half price! " + line : line, hat ? Palette.AccentGold : Palette.HazardRed);
        }

        public void TriggerParanoia(float duration)
        {
            ParanoiaActive = true;
            paranoiaTimer = Mathf.Max(paranoiaTimer, duration);
            ShowBanner("PARANOIA! EAT LAY'S [2]!", Palette.HazardOrange);
        }

        public void CalmParanoia()
        {
            ParanoiaActive = false;
            paranoiaTimer = 0f;
            if (playerCamera != null) playerCamera.fieldOfView = baseFov;
            if (paranoiaVignette != null) paranoiaVignette.color = new Color(0.55f, 0.16f, 0.85f, 0f);
        }

        public void ShowBanner(string text, Color col)
        {
            if (bannerText == null) return;
            bannerText.text = text;
            bannerText.color = col;
            bannerText.gameObject.SetActive(true);
            bannerTimer = 2.8f;
        }

        public void ShowChat(string sender, string msg, Color col)
        {
            if (chatBubble == null) return;
            chatBubble.SetActive(true);
            chatTimer = 4.8f;
            if (chatSenderText != null) { chatSenderText.text = sender; chatSenderText.color = col; }
            if (chatMessageText != null) chatMessageText.text = msg;
            if (chatAccent != null) chatAccent.color = col;
        }

        private void RefreshHUD()
        {
            if (walletText != null)
            {
                string egp = HasEgpPack ? " + EGP" : "";
                walletText.text = $"${Dollars} USD{egp}";
                walletText.color = HasEgpPack ? Palette.PropTealLight : (Dollars > 15 ? Palette.AccentGold : Palette.HazardRed);
            }
            if (checklistText != null)
            {
                if (CairoJournal.Instance != null)
                {
                    checklistText.text = CairoJournal.Instance.BuildActiveTaskSummary(this);
                }
                else
                {
                    string sBag = BagsReturned >= 2 ? "[X]" : "[ ]";
                    string sV = HasEgpPack ? "[X]" : "[ ]";
                    string sS = HasSphinxMedallion ? "[X]" : "[ ]";
                    string sB = StopsDone >= totalStops ? "[X]" : "[ ]";
                    string sK = KeffiyehUnlocked ? "[!]" : "[ ]";
                    checklistText.text =
                        $"THE LOST PASSPORT\n" +
                        $"{sBag} Crew Bags in Rm 304 ({BagsReturned}/2)\n" +
                        $"{sV} Exchange Vault (4 Notes)\n" +
                        $"{sS} Sphinx Runes (3 Tablets)\n" +
                        $"{sB} Bazaar Stops ({StopsDone}/{totalStops})\n" +
                        $"{sK} Keffiyeh Seller Finale!";
                }
            }
        }

        private void Finish(bool won)
        {
            CloseAllModals();
            IsRunning = false;
            ended = true;
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(true);
            if (endTitleText != null)
            {
                endTitleText.text = won ? "PASSPORT RECOVERED!!" : "STUCK IN GIZA";
                endTitleText.color = Palette.AccentGold;
            }
            if (endSubText != null)
            {
                string zillaTag = HasTwoZillaCoin ? "FOUND" : "MISSED";
                endSubText.text =
                    $"Bags in Room 304: {BagsReturned}/2  •  EGP Vault: {VaultCode}  •  Sphinx: {SphinxOrder[0]}-{SphinxOrder[1]}-{SphinxOrder[2]}\n" +
                    $"2 Zilla Coin: {zillaTag}  •  Bazaar Stories: {StopsDone}/{totalStops}  •  Memories: {MemoriesFound}/{totalMemories}\n" +
                    $"Wallet: ${Dollars} USD + EGP  •  Scams Dodged: {ScamsDodged}";
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused) return;
            if (IsRunning && !IsModalOpen)
            {
                hudRefreshTimer -= Time.deltaTime;
                if (hudRefreshTimer <= 0f)
                {
                    hudRefreshTimer = 0.4f;
                    RefreshHUD();
                }
            }
            if (IsModalOpen && escKey != null && escKey.WasPressedThisFrame())
            {
                CloseAllModals();
                return;
            }
            if (IsRunning && !IsModalOpen && ActiveVehicle == null && shoveKey != null && shoveKey.WasPressedThisFrame() && player != null)
            {
                // Playful [F] shove triggers full ragdoll physics on close street hustlers!
                var rags = FindObjectsByType<RagdollTrigger>();
                foreach (var r in rags)
                {
                    if (r == null || r.IsRagdolled) continue;
                    Vector3 toR = r.transform.position - player.transform.position;
                    toR.y = 0f;
                    if (toR.magnitude < 3.6f && Vector3.Angle(player.transform.forward, toR.normalized) < 70f)
                    {
                        r.LaunchRagdoll(player.transform.forward * 10.5f + Vector3.up * 5.8f, 6.0f);
                        FriendsPatienceHUD.Instance?.AddPatience(+7f, "SAVED BY SHOVE LOL");
                        ShowBanner("SHOVE! RAGDOLL!", Palette.AccentGold);
                        ShowChat("PETER", "STOP SCAMMING US BRO!! *shoves hustler*", Palette.AccentGold);
                        break;
                    }
                }
            }
            if (promptPill != null && promptPillText != null && player != null)
            {
                string near = null;
                if (IsRunning && !IsModalOpen)
                {
                    Vector3 pp = player.transform.position;
                    foreach (var n in FindObjectsByType<GizaClueNote>())
                        if (Vector3.Distance(pp, n.transform.position) <= n.interactRadius)
                        { near = $"[E] INSPECT {n.title}"; break; }
                    if (near == null)
                        foreach (var c in FindObjectsByType<GizaChest>())
                            if (!c.IsOpened && Vector3.Distance(pp, c.transform.position) <= c.interactRadius)
                            { near = c.requiresBrassKey && !HasBrassKey ? "[E] LOCKED CHEST (BRASS KEY)" : $"[E] OPEN {c.chestLabel}"; break; }
                    if (near == null)
                        foreach (var v in FindObjectsByType<GizaKeypadVault>())
                            if (!v.IsUnlocked && Vector3.Distance(pp, v.transform.position) <= v.interactRadius)
                            { near = "[E] EXCHANGE VAULT KEYPAD"; break; }
                    if (near == null)
                        foreach (var sp in FindObjectsByType<GizaSphinxPuzzle>())
                            if (!sp.IsSolved && Vector3.Distance(pp, sp.transform.position) <= sp.interactRadius)
                            { near = "[E] SPHINX RUNE PEDESTAL"; break; }
                    if (near == null && CairoHaggleMinigame.Instance != null && !CairoHaggleMinigame.Instance.IsPlaying &&
                        Vector3.Distance(pp, CairoHaggleMinigame.Instance.transform.position) <= CairoHaggleMinigame.Instance.interactRadius)
                        near = "[E] 2 ZILLA HAGGLE MINIGAME";
                    if (near == null && CairoCasino.Instance != null && !CairoCasino.Instance.IsOpen)
                        foreach (var cs in FindObjectsByType<CairoCasinoStation>())
                            if (Vector3.Distance(pp, cs.transform.position) <= cs.interactRadius)
                            { near = $"[E] PLAY {cs.stationLabel}"; break; }
                    if (near == null && HotelBagDrop.Instance != null)
                    {
                        var readyBag = HotelBagDrop.Instance.FindReadyFriendBag();
                        if (readyBag != null && Vector3.Distance(pp, HotelBagDrop.Instance.transform.position) <= HotelBagDrop.Instance.acceptRadius + 2.5f)
                            near = $"[E] OPEN {readyBag.lootLabel} FOR LOOT!";
                    }
                    if (near == null)
                        foreach (var st in FindObjectsByType<CairoStoryStop>())
                            if (!st.Completed && Vector3.Distance(pp, st.transform.position) <= st.interactRadius)
                            { near = st.promptLabel; break; }
                    if (near == null)
                        foreach (var sh in FindObjectsByType<CairoStoreShelf>())
                            if (Vector3.Distance(pp, sh.transform.position) <= sh.interactRadius)
                            { near = sh.snackKind == CairoSnackKind.Schweppes ? $"[E] BUY SCHWEPPES (${sh.priceDollars})" : $"[E] BUY LAY'S (${sh.priceDollars})"; break; }
                    if (near == null)
                        foreach (var hk in FindObjectsByType<HookahLounge>())
                            if (Vector3.Distance(pp, hk.transform.position) <= hk.interactRadius)
                            { near = "[E] SMOKE APPLE SHISHA"; break; }
                    if (near == null && ActiveVehicle == null)
                        foreach (var gv in FindObjectsByType<GizaVehicle>())
                            if (!gv.IsRidden && Vector3.Distance(pp, gv.transform.position) <= gv.interactRadius)
                            { near = gv.vehicleKind == GizaVehicleKind.Camel ? "[E] RIDE CAMEL" : "[E] DRIVE CAIRO TAXI"; break; }
                    if (near == null)
                        foreach (var ds in FindObjectsByType<CairoDowntownStop>())
                            if (!ds.Completed && Vector3.Distance(pp, ds.transform.position) <= ds.interactRadius)
                            { near = ds.promptLabel; break; }
                    if (near == null && ActiveVehicle == null)
                        foreach (var cn in FindObjectsByType<CairoCrewNPC>())
                            if (Vector3.Distance(pp, cn.transform.position) <= cn.interactRadius)
                            { near = $"[E] TALK TO {cn.GetDisplayName()}"; break; }
                    if (near == null && ActiveVehicle == null)
                        foreach (var bs in FindObjectsByType<CairoBusStop>())
                            if (Vector3.Distance(pp, bs.transform.position) <= bs.interactRadius)
                            { near = $"[E] BOARD BUS → {bs.routeLabel}"; break; }
                    if (near == null)
                        foreach (var rc in FindObjectsByType<GizaCheckpointRace>())
                            if (!rc.IsRacing && Vector3.Distance(pp, rc.transform.position) <= rc.triggerRadius)
                            { near = "[E] START PYRAMID DASH RACE"; break; }
                    if (near == null && GrabbableLoot.CurrentlyHeld == null)
                        foreach (var lt in FindObjectsByType<GrabbableLoot>())
                            if (!lt.Delivered && Vector3.Distance(pp, lt.transform.position) <= lt.grabDistance)
                            {
                                near = lt.isFriendBag
                                    ? $"[G] GRAB {lt.lootLabel} (HOTEL ROOM)"
                                    : $"[G] GRAB {lt.lootLabel} (${lt.sellValue})";
                                break;
                            }
                }
                promptPill.SetActive(near != null);
                if (near != null) promptPillText.text = near;
            }
            if (!IsModalOpen && menuKey != null && menuKey.WasPressedThisFrame())
            {
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                SceneManager.LoadScene("MainMenu");
                return;
            }
            if (ended && restartKey != null && restartKey.WasPressedThisFrame())
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }
            if (chatTimer > 0f)
            {
                chatTimer -= Time.deltaTime;
                if (chatTimer <= 0f && chatBubble != null) chatBubble.SetActive(false);
            }
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f && bannerText != null) bannerText.gameObject.SetActive(false);
            }
            if (zoneText != null && player != null)
            {
                Vector3 pos = player.transform.position;
                string zName;
                if (pos.x > 195f) zName = "DOWNTOWN CAIRO CENTER";
                else if (pos.y > 3.6f) zName = "STAR VIEW INN ROOFTOP";
                else if (pos.x >= 36f && pos.x <= 60f && pos.z >= -49f && pos.z <= -27f) zName = "NILE GOLD CASINO";
                else if (pos.x >= -53f && pos.x <= -31f && pos.z >= -48f && pos.z <= -32f) zName = "BALADI MEZE RESTAURANT";
                else if (pos.x >= 67f && pos.x <= 89f && pos.z >= -48f && pos.z <= -32f) zName = "LUXURY BISTRO";
                else if (pos.z < -44f && pos.x >= -24f && pos.x <= 24f)
                    zName = pos.x < -8f ? "ROOM 304 • BEDROOM" : (pos.x > 8f ? "ROOM 304 • KITCHEN" : (pos.z < -58f ? "ROOM 304 • BATHROOM" : "ROOM 304 • LIVING ROOM"));
                else if (pos.z < -26f && pos.x >= -24f && pos.x <= 24f) zName = "STAR VIEW INN • GRAND LOBBY";
                else if (pos.z > 158f) zName = "GIZA PLATEAU • PYRAMIDS";
                else if (pos.x < -88f) zName = "CAMEL STABLES & BEDOUIN CAMP";
                else if (pos.x > 88f) zName = "GIZA GARAGE & TAXI DEPOT";
                else if (pos.z >= 62f && pos.z <= 82f) zName = "MARKET CROSS RD";
                else if (pos.z >= 136f && pos.z <= 156f) zName = "PLATEAU GATE RD";
                else if (pos.z >= -16f && pos.z <= 4f) zName = "HOTEL BLVD";
                else if (pos.x >= -86f && pos.x <= -66f) zName = "BAZAAR SOUQ LN";
                else if (pos.x >= 66f && pos.x <= 86f) zName = "TAXI & EXCHANGE ST";
                else if (pos.x >= -12f && pos.x <= 12f) zName = "AL MANSOUREYA RD";
                else if (pos.x < 0f && pos.z < 62f) zName = "MINI-MART & SHISHA QTR";
                else if (pos.x > 0f && pos.z < 62f) zName = "PERFUME & CIGAR QTR";
                else if (pos.x < 0f) zName = "DINNER & SPICE BAZAAR";
                else zName = "EXCHANGE & PAWN DISTRICT";
                float pyrDist = Mathf.Max(0f, 258f - pos.z);
                zoneText.text = $"{zName}   •   PYRAMID: {pyrDist:0}m";
            }
            if (paranoiaTimer > 0f)
            {
                paranoiaTimer -= Time.deltaTime;
                float wave = Mathf.Sin(Time.time * 4.5f);
                if (playerCamera != null) playerCamera.fieldOfView = baseFov + 8f + wave * 5f;
                if (paranoiaVignette != null) paranoiaVignette.color = new Color(0.55f, 0.16f, 0.85f, 0.18f + 0.12f * Mathf.Abs(wave));
                if (paranoiaTimer <= 0f) CalmParanoia();
            }
        }
    }
}
