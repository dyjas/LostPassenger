using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Director for Level 1: Frankfurt Last Call (First-Person Story Game).
    /// Goal: Grab 3 friends' lost bags, stop clueless AI Peter from hiding in the toilets or Duty Free,
    /// and BOTH reach Gate B42 with your Boarding Pass before the plane takes off!
    /// </summary>
    public class FrankfurtDirector : MonoBehaviour
    {
        public static FrankfurtDirector Instance { get; private set; }

        public FPPlayerController player;
        public PeterFollower peter;
        public Transform gateTarget;
        public float timeLimit = 95f;
        public int totalBags = 3;

        [Header("UI")]
        public GameObject titlePanel;
        public GameObject hudPanel;
        public GameObject endPanel;
        public Button playButton;
        public Button restartButton;
        public Button nextLevelButton;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI objectiveText;
        public TextMeshProUGUI peterStatusText;
        public GameObject chatBubble;
        public TextMeshProUGUI chatSenderText;
        public TextMeshProUGUI chatMessageText;
        public Image chatAccent;
        public TextMeshProUGUI endTitleText;
        public TextMeshProUGUI endSubText;

        public bool IsRunning { get; private set; }
        public int BagsCollected { get; private set; }

        private float timeLeft;
        private float chatTimer;
        private bool ended;
        private InputAction restartKey;
        private InputAction menuKey;

        private void Awake()
        {
            Instance = this;
            restartKey = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            menuKey = new InputAction("Menu", InputActionType.Button, "<Keyboard>/m");
        }

        private void OnEnable() { restartKey?.Enable(); menuKey?.Enable(); }
        private void OnDisable() { restartKey?.Disable(); menuKey?.Disable(); }
        private void OnDestroy() { restartKey?.Dispose(); menuKey?.Dispose(); if (Instance == this) Instance = null; }

        private void Start()
        {
            if (playButton != null) playButton.onClick.AddListener(StartLevel);
            if (restartButton != null) restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex));
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(() => SceneManager.LoadScene("Level2_FrankfurtNight"));

            timeLeft = timeLimit;
            IsRunning = false;
            ended = false;
            if (titlePanel != null) titlePanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(false);
            if (chatBubble != null) chatBubble.SetActive(false);
            if (player != null) { player.ControlsActive = false; player.SetCursorLocked(false); }
        }

        public void StartLevel()
        {
            IsRunning = true;
            ended = false;
            BagsCollected = 0;
            timeLeft = timeLimit;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
            if (endPanel != null) endPanel.SetActive(false);
            if (player != null) { player.ControlsActive = true; player.SetCursorLocked(true); }
            ShowChat("YOU", "krakow flight delayed!! grab the 3 bags & drag Peter to Gate B42!", Palette.PropTealLight);
        }

        public void CollectBag(string label)
        {
            BagsCollected++;
            ShowChat("CASPER", $"nice! grabbed {label} ({BagsCollected}/{totalBags})", Palette.AccentGold);
        }

        public void ShowChat(string sender, string msg, Color color)
        {
            if (chatBubble == null) return;
            chatBubble.SetActive(true);
            chatTimer = 4.2f;
            if (chatSenderText != null) { chatSenderText.text = sender; chatSenderText.color = color; }
            if (chatMessageText != null) chatMessageText.text = msg;
            if (chatAccent != null) chatAccent.color = color;
        }

        public void TryBoardAtGate()
        {
            if (!IsRunning || ended || gateTarget == null || player == null || peter == null) return;
            float pDist = Vector3.Distance(player.transform.position, gateTarget.position);
            if (pDist > 7.5f)
            {
                ShowChat("GATE AGENT", "Walk up to GATE B42 to scan your boarding pass!", Palette.LightText);
                return;
            }
            if (BagsCollected < totalBags)
            {
                ShowChat("CASPER", $"WAIT — we're still missing {totalBags - BagsCollected} bag(s)!!", Palette.HazardOrange);
                return;
            }
            float petDist = Vector3.Distance(peter.transform.position, gateTarget.position);
            if (petDist > 8.5f)
            {
                ShowChat("PETER", "which gate to go to?? (drag him here!)", Palette.HazardRed);
                return;
            }
            Finish(true);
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
                endTitleText.text = won ? "WAIT... WHERE'S PETER?!" : "MISSED THE FLIGHT";
                endTitleText.color = won ? Palette.AccentGold : Palette.HazardRed;
            }
            if (endSubText != null)
            {
                endSubText.text = won
                    ? "The doors slammed shut. The plane took off.\nYour phone buzzed: \"which gate to go to?\"\n\nLEVEL 2: PETER'S 3:00 AM NIGHT AT FRANKFURT AIRPORT"
                    : "Just as the plane took off, Peter texted: \"which gate to go to?\"\nPress R or click TRY AGAIN.";
            }
            if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(won);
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

            if (chatTimer > 0f)
            {
                chatTimer -= Time.deltaTime;
                if (chatTimer <= 0f && chatBubble != null) chatBubble.SetActive(false);
            }

            if (!IsRunning || ended) return;

            timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
            if (timeLeft <= 0f) { Finish(false); return; }

            // Auto-board if player walks into Gate B42 with bags & Peter right behind them!
            if (gateTarget != null && BagsCollected >= totalBags &&
                Vector3.Distance(player.transform.position, gateTarget.position) < 4.5f &&
                Vector3.Distance(peter.transform.position, gateTarget.position) < 6.5f)
            {
                Finish(true);
                return;
            }

            if (timerText != null)
                timerText.text = $"GATE CLOSES  {Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";

            if (objectiveText != null)
                objectiveText.text = $"BAGS {BagsCollected}/{totalBags}   •   GET PETER TO GATE B42";

            if (peterStatusText != null && peter != null)
            {
                float d = Vector3.Distance(player.transform.position, peter.transform.position);
                string s = peter.State switch
                {
                    PeterState.SneakingToToilet => $"PETER: SNEAKING TO TOILETS! ({d:0}m)",
                    PeterState.SneakingToDutyFree => $"PETER: RAIDING DUTY FREE! ({d:0}m)",
                    PeterState.LuredByPita => $"PETER: CHASING FREE PITA ({d:0}m)",
                    PeterState.AtGate => "PETER: AT GATE B42!",
                    _ => $"PETER: FOLLOWING ({d:0}m)"
                };
                peterStatusText.text = s;
                peterStatusText.color = (peter.State == PeterState.SneakingToToilet || peter.State == PeterState.SneakingToDutyFree)
                    ? Palette.HazardRed
                    : Palette.PropTealLight;
            }
        }
    }
}
