using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Playable betting controller for Nile Gold Casino in Level 3: Giza Open World!
    /// Includes 3 full games using your real $ USD wallet:
    ///  1) Pharaoh Slots (3 animated spinning reels: 2-match 2x, 3-match 5x, triple 7 jackpot 10x!)
    ///  2) Cairo Roulette (European 0..36 wheel spin: Red 2x, Black 2x, Green 0 pays 14x!)
    ///  3) Blackjack 21 (real card values, soft Aces, Hit/Stand, Dealer draws to 17, Blackjack 2.5x!)
    /// </summary>
    public class CairoCasino : MonoBehaviour
    {
        public static CairoCasino Instance { get; private set; }

        [Header("Shared Modal Shell")]
        public GameObject casinoModal;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI walletText;
        public TextMeshProUGUI statusText;
        public TextMeshProUGUI betLabelText;
        public Button bet5Btn;
        public Button bet10Btn;
        public Button bet25Btn;
        public Button tabSlotsBtn;
        public Button tabRouletteBtn;
        public Button tabBlackjackBtn;
        public Button closeBtn;

        [Header("Slots Panel")]
        public GameObject slotsPanel;
        public TextMeshProUGUI[] slotReelTexts; // 3 reels
        public Button spinSlotsBtn;

        [Header("Roulette Panel")]
        public GameObject roulettePanel;
        public Image rouletteBadgeBg;
        public TextMeshProUGUI rouletteNumberText;
        public Button betRedBtn;
        public Button betBlackBtn;
        public Button betGreenBtn;

        [Header("Blackjack Panel")]
        public GameObject blackjackPanel;
        public TextMeshProUGUI dealerHandText;
        public TextMeshProUGUI playerHandText;
        public Button dealBtn;
        public Button hitBtn;
        public Button standBtn;

        public bool IsOpen { get; private set; }
        public int CurrentBet { get; private set; } = 10;
        public CasinoGameKind ActiveGame { get; private set; } = CasinoGameKind.Slots;

        private bool busySpinning;

        // Slots state
        private static readonly string[] SlotSymbols = { "7", "♦", "★", "♣", "Ψ", "♠" };
        private float slotTimer;
        private float slotTickTimer;
        private int[] slotTargets = new int[3];
        private int slotBetLocked;

        // Roulette state
        private static readonly HashSet<int> RedNumbers = new()
        {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };
        private bool rouletteSpinning;
        private float rouletteTimer;
        private float rouletteTickTimer;
        private int rouletteTarget;
        private int roulettePick; // 0 = red, 1 = black, 2 = green
        private int rouletteBetLocked;

        // Blackjack state
        private bool bjInRound;
        private int bjBetLocked;
        private readonly List<int> bjPlayer = new(); // values 1..13 (1=A, 11=J, 12=Q, 13=K)
        private readonly List<int> bjDealer = new();
        private bool bjRevealDealer;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (bet5Btn != null) bet5Btn.onClick.AddListener(() => SetBet(5));
            if (bet10Btn != null) bet10Btn.onClick.AddListener(() => SetBet(10));
            if (bet25Btn != null) bet25Btn.onClick.AddListener(() => SetBet(25));
            if (tabSlotsBtn != null) tabSlotsBtn.onClick.AddListener(() => SwitchGame(CasinoGameKind.Slots));
            if (tabRouletteBtn != null) tabRouletteBtn.onClick.AddListener(() => SwitchGame(CasinoGameKind.Roulette));
            if (tabBlackjackBtn != null) tabBlackjackBtn.onClick.AddListener(() => SwitchGame(CasinoGameKind.Blackjack));
            if (closeBtn != null) closeBtn.onClick.AddListener(Close);

            if (spinSlotsBtn != null) spinSlotsBtn.onClick.AddListener(StartSlotsSpin);
            if (betRedBtn != null) betRedBtn.onClick.AddListener(() => StartRouletteSpin(0));
            if (betBlackBtn != null) betBlackBtn.onClick.AddListener(() => StartRouletteSpin(1));
            if (betGreenBtn != null) betGreenBtn.onClick.AddListener(() => StartRouletteSpin(2));

            if (dealBtn != null) dealBtn.onClick.AddListener(StartBlackjackDeal);
            if (hitBtn != null) hitBtn.onClick.AddListener(BlackjackHit);
            if (standBtn != null) standBtn.onClick.AddListener(BlackjackStand);

            if (casinoModal != null) casinoModal.SetActive(false);
            RefreshBlackjackUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open(CasinoGameKind game)
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;
            IsOpen = true;
            if (casinoModal != null) casinoModal.SetActive(true);
            dir.SetJournalOpenState(true);
            if (dir.player != null) { dir.player.ControlsActive = false; dir.player.SetCursorLocked(false); }
            SwitchGame(game);
            RefreshWalletAndBet();
            SetStatus("PICK A BET ($5 / $10 / $25) & PLAY!", Color.white);
        }

        public void Close()
        {
            if (busySpinning || rouletteSpinning) return;
            IsOpen = false;
            if (casinoModal != null) casinoModal.SetActive(false);
            var dir = CairoDirector.Instance;
            if (dir != null)
            {
                dir.SetJournalOpenState(false);
                if (dir.IsRunning && dir.player != null) { dir.player.ControlsActive = true; dir.player.SetCursorLocked(true); }
            }
        }

        public void ForceClose()
        {
            busySpinning = false;
            rouletteSpinning = false;
            IsOpen = false;
            if (casinoModal != null) casinoModal.SetActive(false);
        }

        private void SetBet(int amount)
        {
            if (busySpinning || rouletteSpinning || bjInRound) return;
            CurrentBet = amount;
            RefreshWalletAndBet();
        }

        public void SwitchGame(CasinoGameKind game)
        {
            if (busySpinning || rouletteSpinning) return;
            ActiveGame = game;
            if (slotsPanel != null) slotsPanel.SetActive(game == CasinoGameKind.Slots);
            if (roulettePanel != null) roulettePanel.SetActive(game == CasinoGameKind.Roulette);
            if (blackjackPanel != null) blackjackPanel.SetActive(game == CasinoGameKind.Blackjack);
            if (titleText != null)
            {
                titleText.text = game == CasinoGameKind.Slots ? "NILE GOLD CASINO  •  PHARAOH SLOTS"
                    : (game == CasinoGameKind.Roulette ? "NILE GOLD CASINO  •  CAIRO ROULETTE"
                    : "NILE GOLD CASINO  •  BLACKJACK 21");
            }
            RefreshWalletAndBet();
            if (game == CasinoGameKind.Blackjack) RefreshBlackjackUI();
            if (!bjInRound)
            {
                string hint = game == CasinoGameKind.Slots ? "PICK A BET ($5 / $10 / $25) & SPIN!"
                    : (game == CasinoGameKind.Roulette ? "BET RED (2x), BLACK (2x), OR GREEN 0 (14x)!"
                    : "PICK A BET & HIT DEAL!");
                SetStatus(hint, Color.white);
            }
        }

        private void RefreshWalletAndBet()
        {
            var dir = CairoDirector.Instance;
            int cash = dir != null ? dir.Dollars : 0;
            if (walletText != null)
            {
                walletText.text = $"WALLET: ${cash} USD";
                walletText.color = cash >= 15 ? Palette.AccentGold : Palette.HazardRed;
            }
            if (betLabelText != null)
                betLabelText.text = $"CURRENT BET: ${CurrentBet} USD";
            SetInteractable();
        }

        private void SetInteractable()
        {
            bool free = !busySpinning && !rouletteSpinning && !bjInRound;
            if (bet5Btn != null) bet5Btn.interactable = free;
            if (bet10Btn != null) bet10Btn.interactable = free;
            if (bet25Btn != null) bet25Btn.interactable = free;
            if (tabSlotsBtn != null) tabSlotsBtn.interactable = !busySpinning && !rouletteSpinning;
            if (tabRouletteBtn != null) tabRouletteBtn.interactable = !busySpinning && !rouletteSpinning;
            if (tabBlackjackBtn != null) tabBlackjackBtn.interactable = !busySpinning && !rouletteSpinning;
            if (closeBtn != null) closeBtn.interactable = !busySpinning && !rouletteSpinning;

            if (spinSlotsBtn != null) spinSlotsBtn.interactable = !busySpinning;
            if (betRedBtn != null) betRedBtn.interactable = !rouletteSpinning;
            if (betBlackBtn != null) betBlackBtn.interactable = !rouletteSpinning;
            if (betGreenBtn != null) betGreenBtn.interactable = !rouletteSpinning;

            if (dealBtn != null) dealBtn.interactable = !bjInRound;
            if (hitBtn != null) hitBtn.interactable = bjInRound;
            if (standBtn != null) standBtn.interactable = bjInRound;
        }

        private void SetStatus(string msg, Color col)
        {
            if (statusText != null) { statusText.text = msg; statusText.color = col; }
        }

        private bool TryPlaceBet(int bet)
        {
            var dir = CairoDirector.Instance;
            if (dir == null) return false;
            if (!dir.TrySpend(bet))
            {
                AirportAudio.Instance?.PlayBonk();
                SetStatus($"NOT ENOUGH CASH FOR ${bet}! (NEED ${bet} USD)", Palette.HazardRed);
                dir.ShowChat("CASPER", "bro you're literally broke — go pawn loot or haggle!", Palette.HazardRed);
                return false;
            }
            RefreshWalletAndBet();
            return true;
        }

        private void ReportWin(int payout, string msg, bool huge = false)
        {
            var dir = CairoDirector.Instance;
            dir?.AddDollars(payout);
            if (huge)
            {
                AirportAudio.Instance?.PlayCashRegister();
                AirportAudio.Instance?.PlaySlotWin();
            }
            else if (payout >= 20)
            {
                AirportAudio.Instance?.PlayCashRegister();
            }
            else
            {
                AirportAudio.Instance?.PlaySlotWin();
            }
            SetStatus(msg, Palette.PropTealLight);
            if (huge)
            {
                FriendsPatienceHUD.Instance?.AddPatience(10f, "CASINO JACKPOT!!");
                dir?.ShowChat("PETER", $"NO WAY!! I JUST WON ${payout} USD AT THE CASINO!!", Palette.AccentGold);
                dir?.ShowBanner($"JACKPOT +${payout} USD!!", Palette.AccentGold);
            }
            else if (payout >= 20)
            {
                FriendsPatienceHUD.Instance?.AddPatience(4f, "Nice casino win!");
            }
            RefreshWalletAndBet();
        }

        private void ReportLoss(int bet, string msg)
        {
            var dir = CairoDirector.Instance;
            AirportAudio.Instance?.PlayBonk();
            SetStatus(msg, Palette.HazardRed);
            if (bet >= 10)
            {
                FriendsPatienceHUD.Instance?.AddPatience(-4f, "Gambling loss...");
                dir?.ShowChat("MATEUSZ", $"bro just lost ${bet} USD in Giza casino...", Palette.HazardRed);
            }
            RefreshWalletAndBet();
        }

        // ---------------- 1) PHARAOH SLOTS ----------------
        private void StartSlotsSpin()
        {
            if (busySpinning || !TryPlaceBet(CurrentBet)) return;
            slotBetLocked = CurrentBet;
            busySpinning = true;
            slotTimer = 1.5f;
            slotTickTimer = 0f;
            for (int i = 0; i < 3; i++) slotTargets[i] = Random.Range(0, SlotSymbols.Length);
            SetStatus("SPINNING...", Palette.AccentGold);
            SetInteractable();
        }

        private void FinishSlotsSpin()
        {
            busySpinning = false;
            if (slotReelTexts != null)
            {
                for (int i = 0; i < 3 && i < slotReelTexts.Length; i++)
                    if (slotReelTexts[i] != null) slotReelTexts[i].text = SlotSymbols[slotTargets[i]];
            }

            int a = slotTargets[0], b = slotTargets[1], c = slotTargets[2];
            if (a == b && b == c)
            {
                int mult = a == 0 ? 10 : 5;
                int pay = slotBetLocked * mult;
                ReportWin(pay, a == 0 ? $"TRIPLE 7 JACKPOT!! +${pay} USD (10x)!" : $"TRIPLE MATCH!! +${pay} USD (5x)!", huge: true);
            }
            else if (a == b || b == c || a == c)
            {
                int pay = slotBetLocked * 2;
                ReportWin(pay, $"PAIR MATCH! +${pay} USD (2x)!");
            }
            else
            {
                ReportLoss(slotBetLocked, $"NO MATCH — LOST ${slotBetLocked} USD");
            }
            SetInteractable();
        }

        // ---------------- 2) CAIRO ROULETTE ----------------
        private void StartRouletteSpin(int pick)
        {
            if (rouletteSpinning || !TryPlaceBet(CurrentBet)) return;
            rouletteBetLocked = CurrentBet;
            roulettePick = pick;
            rouletteTarget = Random.Range(0, 37);
            rouletteSpinning = true;
            rouletteTimer = 1.8f;
            rouletteTickTimer = 0f;
            string pName = pick == 0 ? "RED" : (pick == 1 ? "BLACK" : "GREEN 0");
            SetStatus($"SPINNING WHEEL (BET: {pName})...", Palette.AccentGold);
            SetInteractable();
        }

        private void ShowRouletteNumber(int n)
        {
            if (rouletteNumberText != null) rouletteNumberText.text = n.ToString();
            if (rouletteBadgeBg != null)
            {
                rouletteBadgeBg.color = n == 0 ? new Color(0.10f, 0.62f, 0.30f, 1f)
                    : (RedNumbers.Contains(n) ? new Color(0.76f, 0.16f, 0.16f, 1f)
                    : new Color(0.12f, 0.13f, 0.16f, 1f));
            }
        }

        private void FinishRouletteSpin()
        {
            rouletteSpinning = false;
            ShowRouletteNumber(rouletteTarget);
            int landed = rouletteTarget == 0 ? 2 : (RedNumbers.Contains(rouletteTarget) ? 0 : 1);
            string colorStr = landed == 0 ? "RED" : (landed == 1 ? "BLACK" : "GREEN 0");

            if (landed == roulettePick)
            {
                int mult = landed == 2 ? 14 : 2;
                int pay = rouletteBetLocked * mult;
                ReportWin(pay, $"LANDED {rouletteTarget} {colorStr}! +${pay} USD ({mult}x)!", huge: landed == 2);
            }
            else
            {
                ReportLoss(rouletteBetLocked, $"LANDED {rouletteTarget} {colorStr} — LOST ${rouletteBetLocked}");
            }
            SetInteractable();
        }

        // ---------------- 3) BLACKJACK 21 ----------------
        private int DrawCard() => Random.Range(1, 14);

        private static string CardLabel(int v) => v == 1 ? "A" : (v == 11 ? "J" : (v == 12 ? "Q" : (v == 13 ? "K" : v.ToString())));

        private static int HandValue(List<int> hand)
        {
            int total = 0, aces = 0;
            foreach (var c in hand)
            {
                if (c == 1) { total += 11; aces++; }
                else if (c >= 10) total += 10;
                else total += c;
            }
            while (total > 21 && aces > 0) { total -= 10; aces--; }
            return total;
        }

        private string FormatHand(List<int> hand, bool hideSecond)
        {
            if (hand.Count == 0) return "--";
            if (hideSecond && hand.Count >= 2)
                return $"{CardLabel(hand[0])}  [?]";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < hand.Count; i++)
            {
                if (i > 0) sb.Append("  ");
                sb.Append(CardLabel(hand[i]));
            }
            sb.Append($"   (={HandValue(hand)})");
            return sb.ToString();
        }

        private void RefreshBlackjackUI()
        {
            if (dealerHandText != null)
                dealerHandText.text = $"DEALER:  {FormatHand(bjDealer, bjInRound && !bjRevealDealer)}";
            if (playerHandText != null)
                playerHandText.text = $"YOU:  {FormatHand(bjPlayer, false)}";
        }

        private void StartBlackjackDeal()
        {
            if (bjInRound || !TryPlaceBet(CurrentBet)) return;
            bjBetLocked = CurrentBet;
            bjPlayer.Clear();
            bjDealer.Clear();
            bjPlayer.Add(DrawCard()); bjDealer.Add(DrawCard());
            bjPlayer.Add(DrawCard()); bjDealer.Add(DrawCard());
            bjInRound = true;
            bjRevealDealer = false;
            AirportAudio.Instance?.PlayCardFlip();
            RefreshBlackjackUI();

            if (HandValue(bjPlayer) == 21)
            {
                bjRevealDealer = true;
                bjInRound = false;
                RefreshBlackjackUI();
                int pay = Mathf.CeilToInt(bjBetLocked * 2.5f);
                ReportWin(pay, $"BLACKJACK 21!! +${pay} USD (2.5x)!", huge: true);
            }
            else
            {
                SetStatus("HIT OR STAND?", Palette.AccentGold);
            }
            SetInteractable();
        }

        private void BlackjackHit()
        {
            if (!bjInRound) return;
            bjPlayer.Add(DrawCard());
            AirportAudio.Instance?.PlayCardFlip();
            RefreshBlackjackUI();

            int pv = HandValue(bjPlayer);
            if (pv > 21)
            {
                bjRevealDealer = true;
                bjInRound = false;
                RefreshBlackjackUI();
                ReportLoss(bjBetLocked, $"BUST ({pv})! LOST ${bjBetLocked} USD");
                SetInteractable();
            }
            else if (pv == 21)
            {
                BlackjackStand();
            }
        }

        private void BlackjackStand()
        {
            if (!bjInRound) return;
            bjRevealDealer = true;
            AirportAudio.Instance?.PlayCardFlip();
            while (HandValue(bjDealer) < 17) bjDealer.Add(DrawCard());
            bjInRound = false;
            RefreshBlackjackUI();

            int pv = HandValue(bjPlayer);
            int dv = HandValue(bjDealer);
            if (dv > 21 || pv > dv)
            {
                int pay = bjBetLocked * 2;
                ReportWin(pay, dv > 21 ? $"DEALER BUSTS ({dv})! +${pay} USD!" : $"YOU WIN {pv} vs {dv}! +${pay} USD!");
            }
            else if (pv == dv)
            {
                CairoDirector.Instance?.AddDollars(bjBetLocked);
                SetStatus($"PUSH ({pv} vs {dv}) — ${bjBetLocked} REFUNDED", Palette.AccentGold);
                RefreshWalletAndBet();
            }
            else
            {
                ReportLoss(bjBetLocked, $"DEALER WINS {dv} vs {pv} — LOST ${bjBetLocked}");
            }
            SetInteractable();
        }

        private void Update()
        {
            if (busySpinning)
            {
                slotTimer -= Time.deltaTime;
                slotTickTimer -= Time.deltaTime;
                if (slotTickTimer <= 0f)
                {
                    slotTickTimer = 0.06f;
                    AirportAudio.Instance?.PlaySlotTick();
                    if (slotReelTexts != null)
                    {
                        for (int i = 0; i < 3 && i < slotReelTexts.Length; i++)
                        {
                            if (slotReelTexts[i] == null) continue;
                            float lockAt = (2 - i) * 0.42f;
                            int idx = slotTimer > lockAt ? Random.Range(0, SlotSymbols.Length) : slotTargets[i];
                            slotReelTexts[i].text = SlotSymbols[idx];
                        }
                    }
                }
                if (slotTimer <= 0f) FinishSlotsSpin();
            }

            if (rouletteSpinning)
            {
                rouletteTimer -= Time.deltaTime;
                rouletteTickTimer -= Time.deltaTime;
                if (rouletteTickTimer <= 0f)
                {
                    float progress = 1f - Mathf.Clamp01(rouletteTimer / 1.8f);
                    rouletteTickTimer = Mathf.Lerp(0.04f, 0.22f, progress * progress);
                    AirportAudio.Instance?.PlaySlotTick();
                    ShowRouletteNumber(Random.Range(0, 37));
                }
                if (rouletteTimer <= 0f) FinishRouletteSpin();
            }
        }
    }
}
