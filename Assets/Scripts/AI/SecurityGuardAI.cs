using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Patrolling Night Security Guard with sweeping flashlight cone!
    /// Spots Peter, chases him down, deals damage on contact — and CAN BE BONKED/KO'd
    /// once you grab the Duty Free Bottle weapon!
    /// </summary>
    public class SecurityGuardAI : MonoBehaviour
    {
        public Transform[] waypoints;
        public Light flashlight;
        public float patrolSpeed = 2.9f;
        public float chaseSpeed = 5.2f;
        public float spotDistance = 12f;
        public float maxHp = 60f;
        public float damage = 16f;
        public bool dropsKeycardOnKo;
        public GameObject keycardDropPrefab;

        public bool IsDead { get; private set; }

        private int wpIndex;
        private float hp;
        private float attackCooldown;
        private float hitFlashTimer;
        private float investigateTimer;
        private Vector3 investigatePos;
        private Vector3 knockVel;
        private Renderer[] renderers;
        private Color[] baseColors;

        public void Investigate(Vector3 noisePos)
        {
            if (IsDead) return;
            investigatePos = new Vector3(noisePos.x, 0.02f, noisePos.z);
            investigateTimer = 5.5f;
        }

        private void Awake()
        {
            hp = maxHp;
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                baseColors[i] = renderers[i].sharedMaterial != null && renderers[i].sharedMaterial.HasProperty("_BaseColor")
                    ? renderers[i].sharedMaterial.GetColor("_BaseColor")
                    : Color.white;
        }

        public void TakeBonk(float dmg, Vector3 attackerPos)
        {
            if (IsDead) return;
            hp -= dmg;
            Vector3 away = transform.position - attackerPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            knockVel = away.normalized * 9f;
            hitFlashTimer = 0.14f;
            AirportAudio.Instance?.PlayBonk();

            if (hp <= 0f)
            {
                IsDead = true;
                if (flashlight != null) flashlight.enabled = false;
                transform.localRotation = Quaternion.Euler(88f, transform.localEulerAngles.y, 0f);
                var p = transform.position; p.y = 0.35f; transform.position = p;
                NightAirportDirector.Instance?.OnGuardDefeated(this);
            }
            else
            {
                NightAirportDirector.Instance?.ShowChat("GUARD", "HEY!! PUT THAT BOTTLE DOWN!!", Core.Palette.HazardRed);
            }
        }

        private void Update()
        {
            if (IsDead) return;
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                transform.localScale = Vector3.one * (1f + Mathf.Sin(hitFlashTimer * 40f) * 0.08f);
                if (hitFlashTimer <= 0f) transform.localScale = Vector3.one;
            }

            if (knockVel.sqrMagnitude > 0.05f)
            {
                transform.position += knockVel * Time.deltaTime;
                knockVel = Vector3.Lerp(knockVel, Vector3.zero, Time.deltaTime * 8f);
                return;
            }

            Vector3 toPlayer = dir.player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            bool crouching = dir.player.IsCrouching;
            float detectRange = crouching ? spotDistance * 0.50f : spotDistance;
            float nearRange = crouching ? 2.4f : 4.5f;
            bool seesPlayer = dist < detectRange && (angle < 58f || dist < nearRange);

            if (seesPlayer)
            {
                investigateTimer = 0f;
                if (flashlight != null) flashlight.color = Core.Palette.HazardRed;
                Vector3 step = toPlayer.normalized * (chaseSpeed * Time.deltaTime);
                transform.position += step;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * 9f);
                if (dist < 1.9f && attackCooldown <= 0f)
                {
                    attackCooldown = 1.0f;
                    dir.DamagePeter(damage);
                }
            }
            else if (investigateTimer > 0f)
            {
                investigateTimer -= Time.deltaTime;
                if (flashlight != null) flashlight.color = Core.Palette.PropTealLight;
                Vector3 toNoise = investigatePos - transform.position;
                toNoise.y = 0f;
                if (toNoise.magnitude > 1.4f)
                {
                    transform.position += toNoise.normalized * (patrolSpeed * 1.25f * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toNoise.normalized), Time.deltaTime * 6f);
                }
                else
                {
                    transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 60f * Time.deltaTime);
                }
            }
            else
            {
                if (flashlight != null) flashlight.color = Core.Palette.AccentGold;
                if (waypoints != null && waypoints.Length > 0)
                {
                    Transform wp = waypoints[wpIndex];
                    Vector3 toWp = wp.position - transform.position;
                    toWp.y = 0f;
                    if (toWp.magnitude < 1.2f)
                    {
                        wpIndex = (wpIndex + 1) % waypoints.Length;
                    }
                    else
                    {
                        transform.position += toWp.normalized * (patrolSpeed * Time.deltaTime);
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toWp.normalized), Time.deltaTime * 5f);
                    }
                }
            }

            var pos = transform.position; pos.y = 0.02f; transform.position = pos;
        }
    }
}
