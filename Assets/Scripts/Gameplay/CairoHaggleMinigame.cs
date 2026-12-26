using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Interactive Cairo Bazaar Haggle Timing Minigame!
    /// Walk up to the Haggle Challenge stall on Al Mansoureya Rd (press [E]) to test your
    /// "2 Zilla" bargaining reflexes: hit [SPACE] when the gold needle crosses the green sweet spot!
    /// Win 3 rounds for +$20 USD + +12% Squad Patience!
    /// </summary>
    public class CairoHaggleMinigame : MonoBehaviour
    {
        public static CairoHaggleMinigame Instance { get; private set; }

        public float interactRadius = 4.6f;
        public GameObject modal;
        public RectTransform barArea;
        public RectTransform sweetSpot;
        public RectTransform needle;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI statusText;
        public Button closeBtn;

        public bool IsPlaying { get; private set; }

        private InputAction eKey;
        private InputAction spaceKey;
        private int round;
        private int wins;
        private float cursor = 0.5f;
        private float dirSign = 1f;
        private float speed = 1.05f;
        private float sweetCenter = 0.5f;
        private float sweetHalfWidth = 0.13f;
        private float cooldown;

        private void Awake()
        {
            Instance = this;
            eKey = new InputAction("HaggleE", InputActionType.Button, "<Keyboard>/e");
            spaceKey = new InputAction("HaggleSpace", InputActionType.Button, "<Keyboard>/space");
        }

        private void Start()
        {
            if (closeBtn != null) closeBtn.onClick.AddListener(Close);
            if (modal != null) modal.SetActive(false);
        }

        private void OnEnable() { eKey?.Enable(); spaceKey?.Enable(); }
        private void OnDisable() { eKey?.Disable(); spaceKey?.Disable(); }
        private void OnDestroy() { eKey?.Dispose(); spaceKey?.Dispose(); if (Instance == this) Instance = null; }

        public void Open()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;
            IsPlaying = true;
            round = 1;
            wins = 0;
            SetupRound();
            if (modal != null) modal.SetActive(true);
            dir.SetJournalOpenState(true);
            if (dir.player != null) { dir.player.ControlsActive = false; dir.player.SetCursorLocked(false); }
        }

        public void Close()
        {
            IsPlaying = false;
            cooldown = 0.6f;
            if (modal != null) modal.SetActive(false);
            var dir = CairoDirector.Instance;
            if (dir != null)
            {
                dir.SetJournalOpenState(false);
                if (dir.IsRunning && dir.player != null) { dir.player.ControlsActive = true; dir.player.SetCursorLocked(true); }
            }
        }

        private void SetupRound()
        {
            cursor = 0.08f;
            dirSign = 1f;
            speed = 0.95f + (round - 1) * 0.42f;
            sweetCenter = Random.Range(0.28f, 0.72f);
            sweetHalfWidth = Mathf.Lerp(0.14f, 0.085f, (round - 1) / 2f);
            if (titleText != null) titleText.text = $"2 ZILLA HAGGLE MINIGAME  •  ROUND {round}/3";
            if (statusText != null) statusText.text = "HIT [SPACE] IN THE GREEN SWEET SPOT!";
            UpdateBarVisuals();
        }

        private void UpdateBarVisuals()
        {
            float width = barArea != null ? barArea.rect.width : 420f;
            if (sweetSpot != null)
            {
                sweetSpot.anchoredPosition = new Vector2((sweetCenter - 0.5f) * width, 0f);
                sweetSpot.sizeDelta = new Vector2(sweetHalfWidth * 2f * width, sweetSpot.sizeDelta.y);
            }
            if (needle != null)
                needle.anchoredPosition = new Vector2((cursor - 0.5f) * width, 0f);
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            if (!IsPlaying)
            {
                if (!dir.IsModalOpen && cooldown <= 0f && dir.player != null &&
                    Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius &&
                    eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
                {
                    Open();
                }
                return;
            }

            cursor += dirSign * speed * Time.deltaTime;
            if (cursor >= 1f) { cursor = 1f; dirSign = -1f; }
            else if (cursor <= 0f) { cursor = 0f; dirSign = 1f; }
            UpdateBarVisuals();

            if (spaceKey.WasPressedThisFrame())
            {
                bool hit = Mathf.Abs(cursor - sweetCenter) <= sweetHalfWidth;
                if (hit)
                {
                    wins++;
                    AirportAudio.Instance?.PlayCanClink();
                    if (statusText != null) statusText.text = $"PERFECT HAGGLE!! ({wins}/3)";
                }
                else
                {
                    AirportAudio.Instance?.PlayBonk();
                    if (statusText != null) statusText.text = "MISSED! MERCHANT LAUGHS!";
                }

                round++;
                if (round > 3)
                {
                    if (wins >= 2)
                    {
                        dir.AddPhotoBonus(wins == 3 ? 25 : 15, "2 ZILLA HAGGLE WIN");
                        FriendsPatienceHUD.Instance?.AddPatience(12f, "Haggling legend!");
                        dir.ShowBanner(wins == 3 ? "PERFECT 3/3! +$25 USD!" : "WON HAGGLE! +$15 USD!", Palette.AccentGold);
                        dir.ShowChat("MERCHANT", "OK MY FRIEND YOU WIN — TAKE MY MONEY!!", Palette.PropTealLight);
                    }
                    else
                    {
                        dir.Spend(3);
                        dir.ShowBanner("OUT-HAGGLED! -$3 USD", Palette.HazardRed);
                        dir.ShowChat("CASPER", "bro really lost a 2 zilla negotiation lol", Palette.HazardRed);
                    }
                    Close();
                }
                else
                {
                    SetupRound();
                }
            }
        }
    }
}
