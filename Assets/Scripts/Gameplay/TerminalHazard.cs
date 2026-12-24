using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    public enum TerminalHazardType
    {
        SlowSpill,
        SpeedWalkway,
        FloorPit,
        EspressoBoost
    }

    /// <summary>
    /// Interactive Level 1 airport obstacle/booster: wet-floor spills that slow you down,
    /// moving walkway strips that launch you forward, real open maintenance pits that drop
    /// and penalize you if you miss the jump, and Espresso pickups for full stamina + speed burst.
    /// </summary>
    public class TerminalHazard : MonoBehaviour
    {
        public TerminalHazardType hazardType = TerminalHazardType.SlowSpill;
        public float speedMultiplier = 0.42f;
        public float walkwaySpeed = 5.6f;
        public float pitTimePenalty = 2.0f;
        public float boostDuration = 3.8f;
        public Vector3 safeRespawnOffset = new Vector3(0f, 0.2f, -3.5f);
        public Vector3 safeRespawnWorldPos;
        public bool useWorldRespawn;
        public string popupMessage = "SLIPPERY!";
        public float triggerCooldown = 1.2f;

        private float cooldownTimer;
        private float msgCooldown;
        private bool consumed;
        private Vector3 startPos;
        private float bobOffset;

        private void Awake()
        {
            startPos = transform.position;
            bobOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
            if (msgCooldown > 0f) msgCooldown -= Time.deltaTime;

            if (hazardType == TerminalHazardType.EspressoBoost && !consumed)
            {
                transform.position = startPos + new Vector3(0f, Mathf.Sin(Time.time * 3.4f + bobOffset) * 0.14f, 0f);
                transform.Rotate(Vector3.up, 72f * Time.deltaTime, Space.World);

                var dir = FrankfurtDirector.Instance;
                if (dir != null && dir.IsRunning && dir.player != null)
                {
                    if (Vector3.Distance(dir.player.transform.position, transform.position) <= 1.85f)
                    {
                        consumed = true;
                        dir.player.RefillStamina();
                        dir.player.ApplySpeedBoost(1.36f, boostDuration);
                        AirportAudio.Instance?.PlayPickup();
                        dir.ShowAlert("ESPRESSO BOOST! +STAMINA", Palette.PropTealLight, 2.0f);
                        dir.ShowChat("CASPER", "BRO YOU'RE FLYING! DON'T LEAVE PETER!", Palette.PropTealLight);
                        gameObject.SetActive(false);
                    }
                }
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (consumed) return;
            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            var fp = other.GetComponent<FPPlayerController>();
            if (fp != null)
            {
                ApplyToPlayer(fp, dir);
                return;
            }

            if (hazardType == TerminalHazardType.SlowSpill && msgCooldown <= 0f)
            {
                var pf = other.GetComponent<PeterFollower>();
                if (pf != null)
                {
                    msgCooldown = 5.5f;
                    dir.ShowChat("PETER", "whoa whoa wet floor bro!!", Palette.HazardOrange);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (consumed) return;
            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            var fp = other.GetComponent<FPPlayerController>();
            if (fp != null) ApplyToPlayer(fp, dir);
        }

        private void ApplyToPlayer(FPPlayerController fp, FrankfurtDirector dir)
        {
            switch (hazardType)
            {
                case TerminalHazardType.SlowSpill:
                    fp.ApplyExternalSlow(speedMultiplier, 0.22f);
                    if (msgCooldown <= 0f)
                    {
                        msgCooldown = 1.6f;
                        AirportAudio.Instance?.PlayDoorLocked();
                        dir.ShowAlert(string.IsNullOrEmpty(popupMessage) ? "WET FLOOR — SLOWED!" : popupMessage, Palette.HazardOrange, 0.9f);
                    }
                    break;

                case TerminalHazardType.SpeedWalkway:
                    fp.AddFrameConveyor(transform.forward * walkwaySpeed);
                    if (msgCooldown <= 0f)
                    {
                        msgCooldown = 2.4f;
                        dir.ShowAlert("MOVING WALKWAY  >>", Palette.PropTealLight, 0.8f);
                    }
                    break;

                case TerminalHazardType.FloorPit:
                    if (cooldownTimer > 0f) return;
                    cooldownTimer = triggerCooldown;
                    AirportAudio.Instance?.PlayBonk();
                    Vector3 target = useWorldRespawn ? safeRespawnWorldPos : (transform.position + safeRespawnOffset);
                    fp.TeleportTo(target);
                    fp.ApplyStun(0.55f);
                    dir.PenalizeTime(pitTimePenalty, $"FELL IN HOLE!  -{pitTimePenalty:0.#}s");
                    dir.FlashDamage(0.55f);
                    dir.ShowChat("CASPER", "BRO WATCH THE HOLE!! WE'RE LATE!", Palette.HazardRed);
                    break;
            }
        }
    }
}
