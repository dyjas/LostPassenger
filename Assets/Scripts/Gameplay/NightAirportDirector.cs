using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Level 2 Director — "3:00 AM: INTO THE PETER-VERSE" (Resident Evil x Friendslop!).
    /// Find Charger -> Charge Phone -> Grab Duty Free Bottle -> BONK Guards for Red Keycard ->
    /// Unlock Baggage Claim -> Grab 3 Friends' Suitcases -> Stow away inside the Cargo Hatch to Cairo!
    /// </summary>
    public class NightAirportDirector : MonoBehaviour
    {
        public static NightAirportDirector Instance { get; private set; }

        public FPPlayerController player;
        public NightPlayerTools tools;
        public float maxHp = 100f;
        public int totalBags = 3;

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

        public bool IsRunning { get; private set; }
        public bool HasWeapon { get; private set; }
        public bool HasCharger { get; private set; }
        public bool PhoneCharged { get; private set; }
        public bool HasKeycard { get; private set; }
        public bool BaggageUnlocked { get; private set; }
        public bool CamerasDisabled { get; private set; }
        public int BagsCollected { get; private set; }
        public int GuardsBonked { get; private set; }

        private float hp;
        private float chatTimer;
        private float bannerTimer;
        private float damageFlashAlpha;
        private float hintCooldown;
        private bool ended;
        private InputAction restartKey;
        private InputAction menuKey;

        private void Awake()
        {
            Instance = this;
            restartKey = new InputAction("NightRestart", InputActionType.Button, "<Keyboard>/r");
            menuKey = new InputAction("NightMenu", InputActionType.Button, "<Keyboard>/m");
        }

        private void OnEnable() { restartKey?.Enable(); menuKey?.Enable(); }
        private void OnDisable() { restartKey?.Disable(); menuKey?.Disable(); }
        private void OnDestroy() { restartKey?.Dispose(); menuKey?.Dispose(); if (Instance == this) Instance = null; }

        private void Start()
        {
            hp = maxHp;
            if (playButton != null) playButton.onClick.AddListener(StartNight);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            if (backToL1Button != null) backToL1Button.onClick.AddListener(() => SceneManager.LoadScene("Level1_FrankfurtFP"));
            if (titlePanel != null) titlePanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (chatBubble != null) chatBubble.SetActive(false);
            if (weaponViewmodel != null) weaponViewmodel.SetActive(false);
            if (keycardViewmodel != null) keycardViewmodel.SetActive(false);
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
            RefreshChecklist();
        }

        public void StartNight()
        {
            IsRunning = true;
            ended = false;
            hp = maxHp;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
            if (endPanel != null) endPanel.SetActive(false);
            if (player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
            ShowChat("CAIRO BOYS GC", "bro we landed in cairo lol... good luck in frankfurt", Palette.PropTealLight);
            RefreshChecklist();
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
                    ShowChat("PETER #1 (DRIP)", "found a charger cable! find the glowing green outlet!", Palette.PropTealLight);
                    break;
                case NightKeyItem.RedKeycard:
                    HasKeycard = true;
                    if (keycardViewmodel != null) keycardViewmodel.SetActive(true);
                    ShowChat("PETER #2 (KEFFIYEH)", "RED KEYCARD! unlock the Baggage Claim room!", Palette.HazardOrange);
                    break;
                case NightKeyItem.LostBag:
                    BagsCollected++;
                    ShowChat("CASPER", $"oh sick u found {label} ({BagsCollected}/{totalBags})!! throw em in the cargo hold!", Palette.AccentGold);
                    break;
                case NightKeyItem.EnergySnack:
                    hp = Mathf.Min(maxHp, hp + 35f);
                    ShowBanner("+35 HP SANDWICH", Palette.PropTealLight);
                    ShowChat("PETER #1 (DRIP)", "+35 HP! airport sandwich saved my life", Palette.PropTealLight);
                    break;
                case NightKeyItem.Battery:
                    tools?.RechargeBattery(65f);
                    ShowBanner("+65% BATTERY", Palette.AccentGold);
                    ShowChat("PETER #2 (KEFFIYEH)", "battery secured! flashlight back online", Palette.AccentGold);
                    break;
            }
            RefreshChecklist();
        }

        public void ChargePhone()
        {
            PhoneCharged = true;
            tools?.RechargeBattery(100f);
            ShowBanner("PHONE & LIGHT 100%!", Palette.PropTealLight);
            ShowChat("YOU (IN CAIRO)", "FINALLY! Cargo hatch is open at Gate B42 — NO TICKET NEEDED!", Palette.PropTealLight);
            RefreshChecklist();
        }

        public void DisableAllCameras()
        {
            if (CamerasDisabled) return;
            CamerasDisabled = true;
            AirportAudio.Instance?.PlayKeycard();
            var cams = FindObjectsByType<SecurityCamera>();
            foreach (var c in cams) c.DisableCamera();
            ShowBanner("CAMERAS OFFLINE!", Palette.PropTealLight);
            ShowChat("PETER #1 (DRIP)", "OH SICK! All CCTV cameras shut down! Stealth mode engaged!", Palette.PropTealLight);
            RefreshChecklist();
        }

        public void TriggerCameraAlarm(Vector3 spotPos, float radius)
        {
            if (!IsRunning || ended) return;
            AirportAudio.Instance?.PlayDoorLocked();
            damageFlashAlpha = Mathf.Max(damageFlashAlpha, 0.42f);
            ShowBanner("CAMERA ALARM!!", Palette.HazardRed);
            ShowChat("CCTV", "INTRUDER DETECTED — DISPATCHING ALL NEARBY UNITS!", Palette.HazardRed);
            var guards = FindObjectsByType<SecurityGuardAI>();
            foreach (var g in guards)
            {
                if (g == null || g.IsDead) continue;
                if (Vector3.Distance(g.transform.position, spotPos) <= radius)
                    g.Investigate(spotPos);
            }
        }

        public void ShowBanner(string text, Color col)
        {
            if (bannerText == null) return;
            bannerText.text = text;
            bannerText.color = col;
            bannerText.gameObject.SetActive(true);
            bannerTimer = 2.1f;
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
            {
                OnPickupCollected(NightKeyItem.RedKeycard, "RED KEYCARD");
            }
            RefreshChecklist();
        }

        public void DamagePeter(float dmg)
        {
            if (!IsRunning || ended) return;
            hp = Mathf.Max(0f, hp - dmg);
            damageFlashAlpha = 0.55f;
            ShowBanner($"-{Mathf.RoundToInt(dmg)} HP", Palette.HazardRed);
            ShowChat("GUARD", "STOP!! DO NOT RUN INTO THE CARGO BAY!!", Palette.HazardRed);
            if (hp <= 0f) Finish(false);
        }

        public void EscapeInCargoHold()
        {
            Finish(true);
        }

        public void HintLockedDoor() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", "LOCKED — KO the Security Chief Guard or find the RED KEYCARD!", Palette.HazardRed); } }
        public void HintNeedCharger() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", "Phone dead! Find the CHARGER CABLE first!", Palette.AccentGold); } }
        public void HintNeedBags() { if (hintCooldown <= 0f) { hintCooldown = 3f; ShowChat("SYSTEM", $"Need all {totalBags} friend bags first! ({BagsCollected}/{totalBags})", Palette.HazardOrange); } }

        public void ShowChat(string sender, string msg, Color col)
        {
            if (chatBubble == null) return;
            chatBubble.SetActive(true);
            chatTimer = 4.2f;
            if (chatSenderText != null) { chatSenderText.text = sender; chatSenderText.color = col; }
            if (chatMessageText != null) chatMessageText.text = msg;
            if (chatAccent != null) chatAccent.color = col;
        }

        private void RefreshChecklist()
        {
            if (checklistText != null)
            {
                string c1 = HasWeapon ? "[X]" : "[ ]";
                string c2 = PhoneCharged ? "[X]" : (HasCharger ? "[~]" : "[ ]");
                string c3 = HasKeycard ? "[X]" : "[ ]";
                string c4 = BaggageUnlocked ? "[X]" : "[ ]";
                string c5 = BagsCollected >= totalBags ? "[X]" : "[ ]";
                string cCam = CamerasDisabled ? "[X]" : "[ ]";
                checklistText.text =
                    $"3:00 AM OBJECTIVES (8 ROOMS)\n" +
                    $"{c1} Grab Duty Free Bottle (Weapon)\n" +
                    $"{c2} Charger -> Charge Phone\n" +
                    $"{c3} Get Red Keycard (Chief Guard)\n" +
                    $"{c4} Unlock Baggage Room\n" +
                    $"{c5} Grab Friends' Bags ({BagsCollected}/{totalBags})\n" +
                    $"{cCam} (Opt) Flip CCTV Breaker\n" +
                    $"[ ] Cargo Hatch -> CAIRO!";
            }
            if (hotbarHintText != null)
            {
                hotbarHintText.text = HasWeapon
                    ? "LMB: BONK  •  RMB: TOSS CAN  •  E: DOORS  •  CTRL/C: CROUCH  •  F: LIGHT"
                    : "E: DOORS  •  RMB: TOSS CAN  •  CTRL/C: CROUCH  •  F: LIGHT  •  FIND BOTTLE!";
            }
        }

        private void Finish(bool won)
        {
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
                    ? $"Peter stuffed himself & all {totalBags}/{totalBags} suitcases into the luggage compartment!\nGuards BONK'd: {GuardsBonked}  •  NEXT: LEVEL 3 — CAIRO REUNION!"
                    : "Security locked all 3 Peter braincells in Lost & Found.\nPress R or click TRY AGAIN.";
            }
        }

        private void Update()
        {
            if (menuKey != null && menuKey.WasPressedThisFrame())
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
