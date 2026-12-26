using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Level 2 Director — "3:00 AM AT FRANKFURT" (Resident Evil x RV There Yet!).
    /// 3 scarier room-specific guards + quiet eerie puzzle rooms:
    /// - 4 clue notes revealing a randomized 4-digit Café Safe code -> Blue Keycard!
    /// - Staff Lockers -> Green Keycard + Fuse #2!
    /// - 3 Power Fuses -> Server Room Voltage Breaker Puzzle -> Power ON, Cameras OFF, Tarmac Gate unlocked (makes noise!)
    /// - Security Chief -> Red Keycard -> Baggage Claim -> 3 Friends' Suitcases -> Cairo Jet Cargo Hatch!
    /// - 4 Hiding Lockers to duck inside when footsteps approach!
    /// </summary>
    public class NightAirportDirector : MonoBehaviour
    {
        public static NightAirportDirector Instance { get; private set; }

        public FPPlayerController player;
        public NightPlayerTools tools;
        public float maxHp = 100f;
        public int totalBags = 3;
        public int totalFuses = 3;

        [Header("UI")]
        public GameObject titlePanel;
        public GameObject hudPanel;
        public GameObject endPanel;
        public Button playButton;
        public Button restartButton;
        public Button backToL1Button;
        public Image hpFill;
        public TextMeshProUGUI hpText;
        public Image staminaFill;
        public Image batteryFill;
        public Image damageFlash;
        public TextMeshProUGUI bannerText;
        public TextMeshProUGUI checklistText;
        public TextMeshProUGUI hotbarHintText;
        public GameObject chatBubble;
        public TextMeshProUGUI chatSenderText;
        public TextMeshProUGUI chatMessageText;
        public Image chatAccent;
        public TextMeshProUGUI endTitleText;
        public TextMeshProUGUI endSubText;
        public GameObject weaponViewmodel;
        public GameObject keycardViewmodel;
        public Transform cargoDoorVisual;
        public GameObject hidingOverlay;

        [Header("Puzzle Modals")]
        public GameObject noteModal;
        public TextMeshProUGUI noteTitleText;
        public TextMeshProUGUI noteBodyText;
        public Button noteCloseBtn;

        public GameObject keypadModal;
        public TextMeshProUGUI keypadDisplayText;
        public TextMeshProUGUI keypadFeedbackText;
        public Button[] keypadDigitBtns; // 0..9
        public Button keypadClearBtn;
        public Button keypadEnterBtn;
        public Button keypadCloseBtn;

        public GameObject powerModal;
        public TextMeshProUGUI powerStatusText;
        public TextMeshProUGUI powerVoltageText;
        public Button[] breakerBtns; // A(+30V), B(+20V), C(+50V), D(+10V)
        public TextMeshProUGUI[] breakerLabels;
        public Button powerCloseBtn;

        public bool IsRunning { get; private set; }
        public bool IsModalOpen { get; private set; }
        public int LastModalCloseFrame { get; private set; } = -1;
        public bool IsPlayerHidden { get; private set; }
        public HidingLocker CurrentLocker { get; private set; }

        public bool HasWeapon { get; private set; }
        public bool HasCharger { get; private set; }
        public bool PhoneCharged { get; private set; }
        public bool HasBlueKeycard { get; private set; }
        public bool HasGreenKeycard { get; private set; }
        public bool HasKeycard { get; private set; }
        public bool BaggageUnlocked { get; private set; }
        public bool CamerasDisabled { get; private set; }
        public bool PowerRestored { get; private set; }
        public int FusesCollected { get; private set; }
        public int BagsCollected { get; private set; }
        public int GuardsBonked { get; private set; }
        public string SafeCode { get; private set; } = "4227";

        private readonly int[] breakerVoltages = { 30, 20, 50, 10 };
        private readonly string[] breakerNames = { "A (+30V)", "B (+20V)", "C (+50V)", "D (+10V)" };
        private bool[] breakerStates = new bool[4];
        private int targetVoltage = 80;

        private string keypadEntry = "";
        private KeypadSafe activeSafe;
        private PowerPanel activePowerPanel;
        private float hp;
        private float chatTimer;
        private float bannerTimer;
        private float damageFlashAlpha;
        private float hintCooldown;
        private bool ended;
        private InputAction restartKey;
        private InputAction menuKey;
        private InputAction escCloseKey;

        private void Awake()
        {
            Instance = this;
            restartKey = new InputAction("NightRestart", InputActionType.Button, "<Keyboard>/r");
            menuKey = new InputAction("NightMenu", InputActionType.Button, "<Keyboard>/m");
            escCloseKey = new InputAction("NightEscClose", InputActionType.Button, "<Keyboard>/escape");
            RollPuzzleSeeds();
        }

        private void RollPuzzleSeeds()
        {
            // Memorable randomized 4-digit code (digits 1..9)
            SafeCode = $"{Random.Range(1, 10)}{Random.Range(1, 10)}{Random.Range(1, 10)}{Random.Range(1, 10)}";
            int[] possibleTargets = { 60, 70, 80, 90, 100, 40 };
            targetVoltage = possibleTargets[Random.Range(0, possibleTargets.Length)];
            breakerStates = new bool[4];
        }

        private void OnEnable() { restartKey?.Enable(); menuKey?.Enable(); escCloseKey?.Enable(); }
        private void OnDisable() { restartKey?.Disable(); menuKey?.Disable(); escCloseKey?.Disable(); }
        private void OnDestroy() { restartKey?.Dispose(); menuKey?.Dispose(); escCloseKey?.Dispose(); if (Instance == this) Instance = null; }

        private void Start()
        {
            hp = maxHp;
            if (playButton != null) playButton.onClick.AddListener(StartNight);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            if (backToL1Button != null)
            {
                backToL1Button.onClick.AddListener(() => SceneManager.LoadScene("Level3_CairoReunion"));
                var bt = backToL1Button.GetComponentInChildren<TextMeshProUGUI>();
                if (bt != null) bt.text = "LEVEL 3: CAIRO ->";
            }

            if (noteCloseBtn != null) noteCloseBtn.onClick.AddListener(CloseAllModals);
            if (keypadCloseBtn != null) keypadCloseBtn.onClick.AddListener(CloseAllModals);
            if (keypadClearBtn != null) keypadClearBtn.onClick.AddListener(() => { keypadEntry = ""; RefreshKeypadUI("CLEARED"); });
            if (keypadEnterBtn != null) keypadEnterBtn.onClick.AddListener(SubmitKeypadCode);
            if (keypadDigitBtns != null)
            {
                for (int i = 0; i < keypadDigitBtns.Length; i++)
                {
                    int digit = i;
                    if (keypadDigitBtns[i] != null)
                        keypadDigitBtns[i].onClick.AddListener(() => PressKeypadDigit(digit));
                }
            }

            if (powerCloseBtn != null) powerCloseBtn.onClick.AddListener(CloseAllModals);
            if (breakerBtns != null)
            {
                for (int i = 0; i < breakerBtns.Length; i++)
                {
                    int idx = i;
                    if (breakerBtns[i] != null)
                        breakerBtns[i].onClick.AddListener(() => ToggleBreaker(idx));
                }
            }

            if (titlePanel != null) titlePanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (chatBubble != null) chatBubble.SetActive(false);
            if (hidingOverlay != null) hidingOverlay.SetActive(false);
            if (noteModal != null) noteModal.SetActive(false);
            if (keypadModal != null) keypadModal.SetActive(false);
            if (powerModal != null) powerModal.SetActive(false);
            if (weaponViewmodel != null) weaponViewmodel.SetActive(false);
            if (keycardViewmodel != null) keycardViewmodel.SetActive(false);
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            RefreshChecklist();
        }

        public void StartNight()
        {
            IsRunning = true;
            IsModalOpen = false;
            IsPlayerHidden = false;
            CurrentLocker = null;
            ended = false;
            hp = maxHp;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
            if (endPanel != null) endPanel.SetActive(false);
            if (player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
            LevelIntroCard.Show("3:00 AM  •  FRANKFURT AIRPORT", "Peter missed the gate — everyone else is on the way to Cairo.\nSurvive the night, find the bags & sneak into the cargo hold!", 2.8f);
            ShowChat("CAIRO BOYS GC", "it's dead quiet at 3am... read notes, crack the café safe, restore power & escape!", Palette.PropTealLight);
            RefreshChecklist();
        }

        public string FormatClueText(int digitIndex, string template)
        {
            int idx = Mathf.Clamp(digitIndex, 0, SafeCode.Length - 1);
            char digit = SafeCode[idx];
            return string.Format(template, idx + 1, digit);
        }

        public void SetPlayerHidden(bool hidden, HidingLocker locker, Vector3 movePos, Vector3 lookDir)
        {
            IsPlayerHidden = hidden;
            CurrentLocker = locker;
            if (hidingOverlay != null) hidingOverlay.SetActive(hidden);
            if (player != null)
            {
                player.TeleportTo(movePos);
                if (lookDir.sqrMagnitude > 0.01f)
                    player.transform.rotation = Quaternion.LookRotation(new Vector3(lookDir.x, 0f, lookDir.z));
                player.ControlsActive = !hidden && !IsModalOpen;
            }
            if (hidden)
                ShowBanner("HIDDEN", Palette.PropTealLight);
        }

        public void OpenNoteModal(string title, string body)
        {
            if (noteModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            noteModal.SetActive(true);
            if (noteTitleText != null) noteTitleText.text = title;
            if (noteBodyText != null) noteBodyText.text = body;
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        public void OpenKeypadModal(KeypadSafe safe)
        {
            if (keypadModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            activeSafe = safe;
            keypadEntry = "";
            keypadModal.SetActive(true);
            RefreshKeypadUI("ENTER 4-DIGIT CODE");
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        private void PressKeypadDigit(int d)
        {
            if (keypadEntry.Length >= 4) return;
            keypadEntry += d.ToString();
            AirportAudio.Instance?.PlayFlashlight();
            RefreshKeypadUI(keypadEntry.Length == 4 ? "PRESS ENTER" : "...");
        }

        private void RefreshKeypadUI(string msg)
        {
            if (keypadDisplayText != null)
                keypadDisplayText.text = keypadEntry.PadRight(4, '_');
            if (keypadFeedbackText != null)
                keypadFeedbackText.text = msg;
        }

        public void SubmitKeypadCode()
        {
            if (keypadEntry == SafeCode)
            {
                AirportAudio.Instance?.PlayKeycard();
                activeSafe?.MarkUnlocked();
                CloseAllModals();
                if (!HasBlueKeycard)
                    OnPickupCollected(NightKeyItem.BlueKeycard, "BLUE KEYCARD");
                ShowBanner("SAFE UNLOCKED!", Palette.PropTealLight);
            }
            else
            {
                AirportAudio.Instance?.PlayDoorLocked();
                keypadEntry = "";
                RefreshKeypadUI("WRONG CODE! ALARM!");
                damageFlashAlpha = Mathf.Max(damageFlashAlpha, 0.25f);
                AlertNearbyGuardsNoise(player != null ? player.transform.position : Vector3.zero, 28f);
                ShowChat("SYSTEM", "WRONG CODE! That beep echoed down the hall...", Palette.HazardRed);
            }
        }

        public void OpenPowerModal(PowerPanel panel)
        {
            if (powerModal == null) return;
            CloseAllModals();
            IsModalOpen = true;
            activePowerPanel = panel;
            powerModal.SetActive(true);
            RefreshPowerUI();
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        public void ToggleBreaker(int idx)
        {
            if (FusesCollected < totalFuses)
            {
                AirportAudio.Instance?.PlayDoorLocked();
                RefreshPowerUI();
                return;
            }
            breakerStates[idx] = !breakerStates[idx];
            AirportAudio.Instance?.PlayFlashlight();
            RefreshPowerUI();

            int total = CurrentVoltage();
            if (total == targetVoltage)
            {
                RestorePower();
                CloseAllModals();
            }
        }

        private int CurrentVoltage()
        {
            int sum = 0;
            for (int i = 0; i < breakerStates.Length; i++)
                if (breakerStates[i]) sum += breakerVoltages[i];
            return sum;
        }

        private void RefreshPowerUI()
        {
            int cur = CurrentVoltage();
            if (powerStatusText != null)
            {
                powerStatusText.text = FusesCollected < totalFuses
                    ? $"MISSING FUSES: {FusesCollected}/{totalFuses}  (FIND IN DUTY FREE, MAINT & LOCKERS)"
                    : $"ALL 3 FUSES SLOTTED!  MATCH TARGET: {targetVoltage}V";
                powerStatusText.color = FusesCollected < totalFuses ? Palette.HazardOrange : Palette.PropTealLight;
            }
            if (powerVoltageText != null)
            {
                powerVoltageText.text = $"CURRENT: {cur}V  /  TARGET: {targetVoltage}V";
                powerVoltageText.color = cur > targetVoltage ? Palette.HazardRed : (cur == targetVoltage ? Palette.PropTealLight : Palette.AccentGold);
            }
            if (breakerLabels != null)
            {
                for (int i = 0; i < breakerLabels.Length && i < breakerStates.Length; i++)
                {
                    if (breakerLabels[i] != null)
                        breakerLabels[i].text = $"{breakerNames[i]}  [{(breakerStates[i] ? "ON" : "OFF")}]";
                    if (breakerBtns != null && i < breakerBtns.Length && breakerBtns[i] != null)
                    {
                        var img = breakerBtns[i].GetComponent<Image>();
                        if (img != null) img.color = breakerStates[i] ? Palette.PropTealLight : Palette.WallPanel;
                    }
                }
            }
        }

        public void RestorePower()
        {
            if (PowerRestored) return;
            PowerRestored = true;
            activePowerPanel?.MarkOnline();
            DisableAllCameras();
            AirportAudio.Instance?.PlayKeycard();
            ShowBanner("POWER ONLINE! TARMAC UNLOCKED!", Palette.AccentGold);
            ShowChat("SYSTEM", "POWER RESTORED! CCTV offline & Tarmac Gate powered — WATCH OUT, guards heard the breakers!", Palette.AccentGold);
            AlertNearbyGuardsNoise(player != null ? player.transform.position : Vector3.zero, 42f);
            RefreshChecklist();
        }

        private void AlertNearbyGuardsNoise(Vector3 pos, float radius)
        {
            var guards = FindObjectsByType<SecurityGuardAI>();
            foreach (var g in guards)
            {
                if (g == null || g.IsDead) continue;
                if (Vector3.Distance(g.transform.position, pos) <= radius)
                    g.Investigate(pos);
            }
        }

        public void CloseAllModals()
        {
            if (IsModalOpen) LastModalCloseFrame = Time.frameCount;
            IsModalOpen = false;
            if (noteModal != null) noteModal.SetActive(false);
            if (keypadModal != null) keypadModal.SetActive(false);
            if (powerModal != null) powerModal.SetActive(false);
            if (IsRunning && !ended && player != null)
            {
                player.ControlsActive = !IsPlayerHidden;
                player.SetCursorLocked(true);
            }
        }

        public void OnPickupCollected(NightKeyItem kind, string label)
        {
            switch (kind)
            {
                case NightKeyItem.WeaponBottle:
                    HasWeapon = true;
                    if (weaponViewmodel != null) weaponViewmodel.SetActive(true);
                    ShowChat("PETER #3 (TANK)", "GOT THE DUTY FREE BOTTLE! LMB TO BONK GUARDS!", Palette.AccentGold);
                    break;
                case NightKeyItem.ChargerCable:
                    HasCharger = true;
                    ShowChat("PETER #1 (DRIP)", "found a charger cable! plug into the glowing green outlet in Closed Café!", Palette.PropTealLight);
                    break;
                case NightKeyItem.BlueKeycard:
                    HasBlueKeycard = true;
                    ShowBanner("+BLUE KEYCARD", Palette.PropTealLight);
                    ShowChat("PETER #1 (DRIP)", "BLUE KEYCARD! unlocks Staff Lockers & Maintenance Shortcut!", Palette.PropTealLight);
                    break;
                case NightKeyItem.GreenKeycard:
                    HasGreenKeycard = true;
                    ShowBanner("+GREEN KEYCARD", Palette.AccentGold);
                    ShowChat("PETER #2 (KEFFIYEH)", "GREEN KEYCARD! unlocks CCTV Server Room!", Palette.AccentGold);
                    break;
                case NightKeyItem.RedKeycard:
                    HasKeycard = true;
                    if (keycardViewmodel != null) keycardViewmodel.SetActive(true);
                    ShowBanner("+RED KEYCARD", Palette.HazardOrange);
                    ShowChat("PETER #2 (KEFFIYEH)", "RED KEYCARD! unlock Baggage Claim!", Palette.HazardOrange);
                    break;
                case NightKeyItem.Fuse:
                    FusesCollected++;
                    ShowBanner($"FUSE {FusesCollected}/{totalFuses}", Palette.AccentGold);
                    ShowChat("PETER #1 (DRIP)", $"grabbed {label} ({FusesCollected}/{totalFuses})! bring all 3 to Server Room!", Palette.AccentGold);
                    break;
                case NightKeyItem.LostBag:
                    BagsCollected++;
                    ShowChat("CASPER", $"oh sick u found {label} ({BagsCollected}/{totalBags})!! get to the Cairo Jet cargo hold!", Palette.AccentGold);
                    break;
                case NightKeyItem.EnergySnack:
                    hp = Mathf.Min(maxHp, hp + 35f);
                    ShowBanner("+35 HP SANDWICH", Palette.PropTealLight);
                    break;
                case NightKeyItem.Battery:
                    tools?.RechargeBattery(65f);
                    ShowBanner("+65% BATTERY", Palette.AccentGold);
                    break;
            }
            RefreshChecklist();
        }

        public void ChargePhone()
        {
            PhoneCharged = true;
            tools?.RechargeBattery(100f);
            ShowBanner("PHONE & LIGHT 100%!", Palette.PropTealLight);
            ShowChat("YOU (IN CAIRO)", "HINT: Café safe code is on 4 notes around the airport! Cargo hatch is ready once power is back!", Palette.PropTealLight);
            RefreshChecklist();
        }

        public void DisableAllCameras()
        {
            if (CamerasDisabled) return;
            CamerasDisabled = true;
            var cams = FindObjectsByType<SecurityCamera>();
            foreach (var c in cams) c.DisableCamera();
            RefreshChecklist();
        }

        public void TriggerCameraAlarm(Vector3 spotPos, float radius)
        {
            if (!IsRunning || ended || IsPlayerHidden) return;
            AirportAudio.Instance?.PlayDoorLocked();
            damageFlashAlpha = Mathf.Max(damageFlashAlpha, 0.42f);
            ShowBanner("CAMERA ALARM!!", Palette.HazardRed);
            ShowChat("CCTV", "INTRUDER DETECTED — DISPATCHING UNITS!", Palette.HazardRed);
            AlertNearbyGuardsNoise(spotPos, radius);
        }

        public void ShowBanner(string text, Color col)
        {
            if (bannerText == null) return;
            bannerText.text = text;
            bannerText.color = col;
            bannerText.gameObject.SetActive(true);
            bannerTimer = 2.2f;
        }

        public void UnlockBaggageDoor(GameObject door)
        {
            BaggageUnlocked = true;
            if (door != null) door.SetActive(false);
            ShowChat("PETER #2 (KEFFIYEH)", "BAGGAGE ROOM UNLOCKED! grab all 3 suitcases!", Palette.AccentGold);
            RefreshChecklist();
        }

        public void OnGuardDefeated(SecurityGuardAI guard, bool backstab = false)
        {
            GuardsBonked++;
            ShowBanner(backstab ? "STEALTH KO!" : "GUARD KO'd!", Palette.AccentGold);
            ShowChat("PETER #3 (TANK)", backstab ? "CLEAN SNEAK BONK!! zzz" : "BONK!! night security SLEEPING!!", Palette.AccentGold);
            if (guard.dropsKeycardOnKo && !HasKeycard)
                OnPickupCollected(NightKeyItem.RedKeycard, "RED KEYCARD");
            RefreshChecklist();
        }

        public void DamagePeter(float dmg)
        {
            if (!IsRunning || ended) return;
            hp = Mathf.Max(0f, hp - dmg);
            damageFlashAlpha = 0.58f;
            ShowBanner($"-{Mathf.RoundToInt(dmg)} HP", Palette.HazardRed);
            ShowChat("GUARD", "STOP!! DO NOT RUN INTO THE CARGO BAY!!", Palette.HazardRed);
            if (hp <= 0f) Finish(false);
        }

        public void EscapeInCargoHold() => Finish(true);
        public void HintLockedDoor() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", "LOCKED — KO the Security Chief for the RED KEYCARD!", Palette.HazardRed); } }
        public void HintNeedCharger() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", "Phone dead! Find the CHARGER CABLE in Maintenance!", Palette.AccentGold); } }
        public void HintNeedBags() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", $"Need all {totalBags} friend bags first! ({BagsCollected}/{totalBags})", Palette.HazardOrange); } }

        public void ShowChat(string sender, string msg, Color col)
        {
            if (chatBubble == null) return;
            chatBubble.SetActive(true);
            chatTimer = 4.6f;
            if (chatSenderText != null) { chatSenderText.text = sender; chatSenderText.color = col; }
            if (chatMessageText != null) chatMessageText.text = msg;
            if (chatAccent != null) chatAccent.color = col;
        }

        private void RefreshChecklist()
        {
            if (checklistText != null)
            {
                string cBlue = HasBlueKeycard ? "[X]" : "[ ]";
                string cGreen = HasGreenKeycard ? "[X]" : "[ ]";
                string cFuse = FusesCollected >= totalFuses ? "[X]" : "[ ]";
                string cPow = PowerRestored ? "[X]" : "[ ]";
                string cRed = HasKeycard ? "[X]" : "[ ]";
                string cBag = BagsCollected >= totalBags ? "[X]" : "[ ]";
                string cWep = HasWeapon ? "[X]" : "[ ]";
                checklistText.text =
                    $"3:00 AM PUZZLES (RE x RV)\n" +
                    $"{cWep} Duty Free Bottle (Weapon)\n" +
                    $"{cBlue} Café Safe -> Blue Key (4 Notes)\n" +
                    $"{cGreen} Staff Lockers -> Green Key\n" +
                    $"{cFuse} Collect Power Fuses ({FusesCollected}/{totalFuses})\n" +
                    $"{cPow} Server Room Voltage Puzzle\n" +
                    $"{cRed} Chief Guard -> Red Key\n" +
                    $"{cBag} Baggage Claim Bags ({BagsCollected}/{totalBags})\n" +
                    $"[ ] Cargo Hatch -> CAIRO!";
            }
            if (hotbarHintText != null)
            {
                hotbarHintText.text = HasWeapon
                    ? "LMB: BONK  •  RMB: CAN  •  E: INTERACT / HIDE  •  CTRL/C: CROUCH  •  F: LIGHT"
                    : "E: INTERACT / NOTES / HIDE  •  RMB: CAN  •  CTRL/C: CROUCH  •  F: LIGHT";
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
                endTitleText.text = won ? "STOWED AWAY TO CAIRO!!" : "BANNED FROM FRANKFURT";
                endTitleText.color = won ? Palette.AccentGold : Palette.HazardRed;
            }
            if (endSubText != null)
            {
                endSubText.text = won
                    ? $"Cracked the safe, restored airport power, stole all {totalBags}/{totalBags} suitcases & hid in the cargo hold!\nGuards BONK'd: {GuardsBonked}  •  Safe Code was: {SafeCode}"
                    : "Security locked all 3 Peter braincells in Lost & Found.\nPress R or click TRY AGAIN.";
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused) return;
            if (IsModalOpen && escCloseKey != null && escCloseKey.WasPressedThisFrame())
            {
                CloseAllModals();
                return;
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
            if (hintCooldown > 0f) hintCooldown -= Time.deltaTime;
            if (chatTimer > 0f)
            {
                chatTimer -= Time.deltaTime;
                if (chatTimer <= 0f && chatBubble != null) chatBubble.SetActive(false);
            }
            if (hpFill != null) hpFill.fillAmount = Mathf.Clamp01(hp / Mathf.Max(1f, maxHp));
            if (hpText != null) hpText.text = $"HP {Mathf.CeilToInt(hp)}/{Mathf.CeilToInt(maxHp)}";
            if (staminaFill != null && player != null) staminaFill.fillAmount = player.StaminaNormalized;
            if (batteryFill != null && tools != null) batteryFill.fillAmount = tools.BatteryNormalized;
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f && bannerText != null) bannerText.gameObject.SetActive(false);
            }
            if (damageFlash != null)
            {
                damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, Time.deltaTime * 1.6f);
                damageFlash.color = Palette.WithAlpha(Palette.HazardRed, damageFlashAlpha);
            }
        }
    }
}
