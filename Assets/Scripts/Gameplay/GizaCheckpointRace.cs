using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// 45-second Giza Checkpoint Dash minigame!
    /// Walk up (or drive Taxi / ride Camel!) to the Race Start Arch on Al Mansoureya Rd and press [E].
    /// Pass through all 5 glowing golden rings down the boulevard toward the Pyramids for +$35 USD + Patience!
    /// </summary>
    public class GizaCheckpointRace : MonoBehaviour
    {
        public GameObject[] rings;
        public float timeLimit = 45f;
        public float triggerRadius = 6.0f;
        public float passRadius = 6.5f;
        public TextMeshProUGUI raceHudText;

        public bool IsRacing { get; private set; }
        public bool CompletedOnce { get; private set; }

        private int currentRing;
        private float timer;
        private InputAction eKey;

        private void Awake() => eKey = new InputAction("StartRace", InputActionType.Button, "<Keyboard>/e");
        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Start()
        {
            SetAllRings(false);
            if (raceHudText != null) raceHudText.gameObject.SetActive(false);
        }

        private void SetAllRings(bool active)
        {
            if (rings == null) return;
            foreach (var r in rings) if (r != null) r.SetActive(active);
        }

        public void StartRace()
        {
            if (rings == null || rings.Length == 0) return;
            IsRacing = true;
            currentRing = 0;
            timer = timeLimit;
            SetAllRings(false);
            rings[0].SetActive(true);
            if (raceHudText != null) raceHudText.gameObject.SetActive(true);
            AirportAudio.Instance?.PlayKeycard();
            CairoDirector.Instance?.ShowBanner("DASH STARTED! HIT ALL 5 RINGS!", Palette.AccentGold);
        }

        private void EndRace(bool won)
        {
            IsRacing = false;
            SetAllRings(false);
            if (raceHudText != null) raceHudText.gameObject.SetActive(false);
            var dir = CairoDirector.Instance;
            if (won && dir != null)
            {
                CompletedOnce = true;
                dir.AddPhotoBonus(35, "PYRAMID DASH WIN");
                FriendsPatienceHUD.Instance?.AddPatience(15f, "Pyramid Dash champion!");
                dir.ShowBanner("RACE WON!! +$35 USD + PATIENCE!", Palette.PropTealLight);
                dir.ShowChat("CASPER", "NO WAY YOU ACTUALLY BEAT THE GIZA DASH!!", Palette.AccentGold);
            }
            else if (dir != null)
            {
                dir.ShowBanner("TIME'S UP! TRY WITH TAXI/CAMEL!", Palette.HazardRed);
            }
        }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (!IsRacing)
            {
                if (!dir.IsModalOpen && Vector3.Distance(dir.player.transform.position, transform.position) <= triggerRadius && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
                    StartRace();
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f) { EndRace(false); return; }

            var ring = rings[currentRing];
            if (raceHudText != null)
                raceHudText.text = $"RING {currentRing + 1}/{rings.Length}  •  {timer:0.0}s LEFT";

            if (ring != null && Vector3.Distance(dir.player.transform.position, ring.transform.position) <= passRadius)
            {
                ring.SetActive(false);
                AirportAudio.Instance?.PlayPickup();
                currentRing++;
                if (currentRing >= rings.Length) EndRace(true);
                else if (rings[currentRing] != null) rings[currentRing].SetActive(true);
            }
        }
    }
}
