using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Director for Level 3: Cairo Reunion (2024 Trip Finale!).
    /// Features Peter's $40 USD wallet, 4 real-story bazaar stops (Cigarette Scam,
    /// Perfume for Siri, Free Pita + Sparkling Water, Hashish Paranoia Ice Cream),
    /// roaming $2 math-trick hustlers, and the photo-accurate Keffiyeh Seller finale!
    /// </summary>
    public class CairoDirector : MonoBehaviour
    {
        public static CairoDirector Instance { get; private set; }

        public FPPlayerController player;
        public Camera playerCamera;
        public int startDollars = 40;
        public int totalStops = 4;
        public int totalMemories = 5;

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

        public bool IsRunning { get; private set; }
        public bool IsModalOpen { get; private set; }
        public bool ParanoiaActive { get; private set; }
        public int Dollars { get; private set; }
        public int StopsDone { get; private set; }
        public int MemoriesFound { get; private set; }
        public int ScamsDodged { get; private set; }
        public bool CigDone { get; private set; }
        public bool PerfumeDone { get; private set; }
        public bool DinnerDone { get; private set; }
        public bool IceCreamDone { get; private set; }
        public bool KeffiyehUnlocked => StopsDone >= totalStops;

        private float chatTimer;
        private float bannerTimer;
        private float paranoiaTimer;
        private float baseFov = 70f;
        private bool ended;
        private CairoStoryStop activeStop;
        private System.Action pendingChoiceA;
        private System.Action pendingChoiceB;
        private InputAction restartKey;
        private InputAction menuKey;

        private void Awake()
        {
            Instance = this;
            restartKey = new InputAction("CairoRestart", InputActionType.Button, "<Keyboard>/r");
            menuKey = new InputAction("CairoMenu", InputActionType.Button, "<Keyboard>/m");
        }

        private void OnEnable() { restartKey?.Enable(); menuKey?.Enable(); }
        private void OnDisable() { restartKey?.Disable(); menuKey?.Disable(); }
        private void OnDestroy() { restartKey?.Dispose(); menuKey?.Dispose(); if (Instance == this) Instance = null; }

        private void Start()
        {
            Dollars = startDollars;
            if (playerCamera != null) baseFov = playerCamera.fieldOfView;
            if (playButton != null) playButton.onClick.AddListener(StartCairo);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            if (menuButton != null) menuButton.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
            if (choiceBtnA != null) choiceBtnA.onClick.AddListener(() => PickChoice(true));
            if (choiceBtnB != null) choiceBtnB.onClick.AddListener(() => PickChoice(false));

            if (titlePanel != null) titlePanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (choiceModal != null) choiceModal.SetActive(false);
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
            ShowChat("CASPER", "Wake up in Giza Hotel Room 304! Leave the hotel, explore the streets & meet the boys near the Pyramids!", Palette.AccentGold);
            RefreshHUD();
        }

        public void CollectMemory(string name, string line, int bonus)
        {
            MemoriesFound++;
            Dollars += bonus;
            ShowBanner($"CLUE {MemoriesFound}/{totalMemories}! +${bonus} USD", Palette.PropTealLight);
            ShowChat("PETER MEMORY", $"{name}: {line}", Palette.PropTealLight);
            RefreshHUD();
        }

        public void OpenStopChoice(CairoStoryStop stop)
        {
            if (stop == null || IsModalOpen) return;
            if (stop.stopKind == CairoStopKind.KeffiyehBoss && !KeffiyehUnlocked)
            {
                AirportAudio.Instance?.PlayDoorLocked();
                ShowBanner($"FINISH BAZAAR STOPS FIRST ({StopsDone}/{totalStops})", Palette.HazardOrange);
                ShowChat("KEFFIYEH SELLER", "my friend, my friend! explore Cairo first, then come get best price!", Palette.AccentGold);
                return;
            }

            activeStop = stop;
            IsModalOpen = true;
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            if (choiceModal != null) choiceModal.SetActive(true);

            switch (stop.stopKind)
            {
                case CairoStopKind.CigShop:
                    SetChoiceUI("HOTEL CIGARETTE SHOP",
                        "Salesman grins: \"Special price for my Polish friend! Only $10!\"\n(Normal price is literally $2...)",
                        "PAY $10 (GET SCAMMED)", () => { Spend(10); MarkStop(stop, "Cig"); ShowChat("SALESMAN", "*walks out laughing at you*", Palette.HazardRed); },
                        "FLEX 2 ZILLA (-$2)", () => { Spend(2); ScamsDodged++; MarkStop(stop, "Cig"); ShowChat("CASPER", "HAHA HE KNEW WE KNEW!! saved $8!", Palette.PropTealLight); });
                    break;

                case CairoStopKind.PerfumeStall:
                    SetChoiceUI("EGYPTIAN PERFUME STALL",
                        "You remember Siri doesn't even like perfume...\nSuddenly enlightenment hits Peter.",
                        "BUY FOR SIRI (-$20)", () => { Spend(20); MarkStop(stop, "Perfume"); ShowChat("PETER", "bro I have $0 left now... worth it?", Palette.HazardOrange); },
                        "HOLD CASH (DODGE -$5)", () => { Spend(5); ScamsDodged++; MarkStop(stop, "Perfume"); ShowChat("YOU", "smartest decision of the whole Cairo trip.", Palette.PropTealLight); });
                    break;

                case CairoStopKind.Restaurant:
                    SetChoiceUI("LUXURY-LOOKING RESTAURANT",
                        "Everyone ordered steaks & cocktails.\nYou check the menu: still water & pita are FREE!",
                        "SPARKLING WATER (-$12)", () => { Spend(12); MarkStop(stop, "Dinner"); ShowChat("CASPER", "\"don't be ridiculous I'll buy you water\" — bro picked SPARKLING!!", Palette.HazardRed); },
                        "FREE PITA + STILL WATER", () => { ScamsDodged++; MarkStop(stop, "Dinner"); ShowChat("WAITER", "smart tourist. free pita + still water for you!", Palette.PropTealLight); });
                    break;

                case CairoStopKind.IceCreamParanoia:
                    SetChoiceUI("DOWNTOWN ICE CREAM & HASHISH",
                        "Everyone else sobered up already.\nPeter smoked too much and thinks EVERYONE is staring...",
                        "RUN TO PYRAMIDS (PARANOIA!)", () => { TriggerParanoia(18f); MarkStop(stop, "IceCream"); ShowChat("PETER", "BRO WE'RE GOING TO EGYPTIAN JAIL!! EVERYONE IS LOOKING!!", Palette.HazardRed); },
                        "GRAB CONE & CHILL (-$4)", () => { Spend(4); TriggerParanoia(10f); MarkStop(stop, "IceCream"); ShowChat("CASPER", "relax bro they're looking bc we're white in downtown Cairo lol", Palette.AccentGold); });
                    break;

                case CairoStopKind.KeffiyehBoss:
                    SetChoiceUI("THE KEFFIYEH SELLER",
                        "The legend himself wraps a scarf on your head with a cigarette in hand.\n\"My friend, for you, $50 — best photo at Pyramids!\"",
                        "HAGGLE -> $10 + PHOTO", () => { Spend(10); ScamsDodged++; Finish(true); },
                        "PAY $30 + CAMEL RIDE", () => { Spend(30); Finish(true); });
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
            if (KeffiyehUnlocked)
                ShowBanner("PYRAMID OPEN! FIND THE KEFFIYEH SELLER!", Palette.AccentGold);
            else
                ShowBanner($"STOP DONE ({StopsDone}/{totalStops})", Palette.PropTealLight);
        }

        public void Spend(int amount)
        {
            Dollars = Mathf.Max(0, Dollars - amount);
            if (Dollars == 0)
                ShowBanner("0 USD LEFT! (FREE PITA ONLY!)", Palette.HazardRed);
            RefreshHUD();
        }

        public void GetHustled(int amount, string line)
        {
            if (!IsRunning || ended || IsModalOpen) return;
            AirportAudio.Instance?.PlayBonk();
            Spend(amount);
            ShowBanner($"SCAMMED! -${amount} USD", Palette.HazardRed);
            ShowChat("STREET HUSTLER", line, Palette.HazardRed);
        }

        public void TriggerParanoia(float duration)
        {
            ParanoiaActive = true;
            paranoiaTimer = Mathf.Max(paranoiaTimer, duration);
            ShowBanner("PARANOIA MODE!", Palette.HazardOrange);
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
            bannerTimer = 2.6f;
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
                walletText.text = Dollars > 0 ? $"WALLET: ${Dollars} USD" : "WALLET: $0 (PITA ONLY)";
                walletText.color = Dollars > 15 ? Palette.AccentGold : Palette.HazardRed;
            }
            if (checklistText != null)
            {
                string s1 = CigDone ? "[X]" : "[ ]";
                string s2 = PerfumeDone ? "[X]" : "[ ]";
                string s3 = DinnerDone ? "[X]" : "[ ]";
                string s4 = IceCreamDone ? "[X]" : "[ ]";
                string s5 = KeffiyehUnlocked ? "[!]" : "[ ]";
                checklistText.text =
                    $"GIZA OPEN WORLD ({StopsDone}/{totalStops})\n" +
                    $"{s1} Hotel Cigarette Shop\n" +
                    $"{s2} Perfume for Siri\n" +
                    $"{s3} Free Pita & Water\n" +
                    $"{s4} Ice Cream (Downtown)\n" +
                    $"{s5} Keffiyeh Seller @ Pyramid\n" +
                    $"Clues Found: {MemoriesFound}/{totalMemories}";
            }
        }

        private void Finish(bool won)
        {
            IsRunning = false;
            IsModalOpen = false;
            ended = true;
            if (choiceModal != null) choiceModal.SetActive(false);
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(true);
            if (endTitleText != null)
            {
                endTitleText.text = won ? "BEST WORST TRIP OF 2024!!" : "BROKE IN CAIRO";
                endTitleText.color = Palette.AccentGold;
            }
            if (endSubText != null)
            {
                endSubText.text = $"Left Giza Hotel Room 304, explored the whole district & got the iconic Pyramid keffiyeh photo!\n" +
                                  $"Wallet Left: ${Dollars} USD   •   Clues: {MemoriesFound}/{totalMemories}   •   Scams Dodged: {ScamsDodged}/5";
            }
        }

        private void Update()
        {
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
                string zName = pos.y > 3.6f ? "ROOFTOP PYRAMID BALCONY"
                    : (pos.z < -26f ? "HOTEL ROOM 304"
                    : (pos.z < -12f ? "GIZA HOTEL LOBBY"
                    : (pos.x < -17f && pos.z < 8f ? "GIZA MINI-MART"
                    : (pos.z > 62f ? "PYRAMID PLATEAU"
                    : (pos.x < -28f ? "CAMEL STABLES"
                    : (pos.x > 28f ? "EXCHANGE & TAXI ALLEY" : "GIZA BAZAAR STREETS"))))));
                float pyrDist = Mathf.Max(0f, 92f - pos.z);
                zoneText.text = $"{zName}   •   PYRAMID: {pyrDist:0}m";
            }
            if (paranoiaTimer > 0f)
            {
                paranoiaTimer -= Time.deltaTime;
                float wave = Mathf.Sin(Time.time * 4.5f);
                if (playerCamera != null)
                    playerCamera.fieldOfView = baseFov + 8f + wave * 5f;
                if (paranoiaVignette != null)
                    paranoiaVignette.color = new Color(0.55f, 0.16f, 0.85f, 0.18f + 0.12f * Mathf.Abs(wave));
                if (paranoiaTimer <= 0f)
                {
                    ParanoiaActive = false;
                    if (playerCamera != null) playerCamera.fieldOfView = baseFov;
                    if (paranoiaVignette != null) paranoiaVignette.color = new Color(0.55f, 0.16f, 0.85f, 0f);
                }
            }
        }
    }
}
