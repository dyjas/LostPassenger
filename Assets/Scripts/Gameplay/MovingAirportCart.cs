using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Sweeping airport baggage tug / cleaning cart that patrols across lanes in Level 1.
    /// Getting clipped knocks you sideways, stuns you briefly, and costs precious seconds!
    /// </summary>
    public class MovingAirportCart : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 5.4f;
        public float hitRadius = 1.65f;
        public float knockbackForce = 11.5f;
        public float timePenalty = 1.5f;
        public Transform beaconLight;

        private bool goingToB = true;
        private float hitCooldown;
        private float peterHitCooldown;

        private void Awake()
        {
            if (pointA == Vector3.zero && pointB == Vector3.zero)
            {
                pointA = transform.position + Vector3.left * 6f;
                pointB = transform.position + Vector3.right * 6f;
            }
        }

        private void Update()
        {
            if (hitCooldown > 0f) hitCooldown -= Time.deltaTime;
            if (peterHitCooldown > 0f) peterHitCooldown -= Time.deltaTime;

            Vector3 target = goingToB ? pointB : pointA;
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude < 0.25f)
            {
                goingToB = !goingToB;
            }
            else
            {
                Vector3 dirVec = toTarget.normalized;
                transform.position += dirVec * (speed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirVec), Time.deltaTime * 10f);
            }

            if (beaconLight != null)
            {
                beaconLight.Rotate(Vector3.up, 340f * Time.deltaTime, Space.Self);
            }

            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            if (dir.player != null && hitCooldown <= 0f)
            {
                Vector3 diff = dir.player.transform.position - transform.position;
                diff.y = 0f;
                if (diff.magnitude < hitRadius)
                {
                    hitCooldown = 1.35f;
                    Vector3 push = diff.sqrMagnitude > 0.01f ? diff.normalized : Vector3.back;
                    push.y = 0.22f;
                    dir.player.ApplyKnockback(push.normalized * knockbackForce, 0.55f);
                    AirportAudio.Instance?.PlayBonk();
                    dir.PenalizeTime(timePenalty, $"CART HIT!  -{timePenalty:0.#}s");
                    dir.FlashDamage(0.45f);
                }
            }

            if (dir.peter != null && peterHitCooldown <= 0f)
            {
                Vector3 pdiff = dir.peter.transform.position - transform.position;
                pdiff.y = 0f;
                if (pdiff.magnitude < hitRadius * 0.9f)
                {
                    peterHitCooldown = 4.5f;
                    dir.ShowChat("PETER", "BEEP BEEP?! bro that cart nearly got me!", Palette.HazardOrange);
                }
            }
        }
    }
}
