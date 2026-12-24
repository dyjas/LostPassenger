using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Solid, anti-noclip Resident Evil Security Guard AI:
    /// - Moves via CharacterController so guards NEVER clip through walls or closed doors!
    /// - Real Physics.Raycast line-of-sight check (crouching behind desks/doors breaks LOS!).
    /// - Radio-alerts nearby guards when spotting Peter!
    /// - Supports 2x Sneak Backstab BONKs & soda-can distraction investigations!
    /// </summary>
    public class SecurityGuardAI : MonoBehaviour
    {
        public Transform[] waypoints;
        public Light flashlight;
        public float patrolSpeed = 3.1f;
        public float chaseSpeed = 5.6f;
        public float spotDistance = 13.5f;
        public float maxHp = 65f;
        public float damage = 18f;
        public bool dropsKeycardOnKo;
        public bool isChief;

        public bool IsDead { get; private set; }
        public bool IsAlerted { get; private set; }

        private CharacterController cc;
        private int wpIndex;
        private float hp;
        private float attackCooldown;
        private float alertShoutCooldown;
        private float hitFlashTimer;
        private float investigateTimer;
        private float lastSeenTimer;
        private Vector3 investigatePos;
        private Vector3 knockVel;

        private void Awake()
        {
            hp = maxHp;
            cc = GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = gameObject.AddComponent<CharacterController>();
                cc.height = 1.9f;
                cc.radius = 0.45f;
                cc.center = new Vector3(0f, 0.95f, 0f);
                cc.slopeLimit = 35f;
                cc.stepOffset = 0.25f;
            }
        }

        public void Investigate(Vector3 noisePos)
        {
            if (IsDead) return;
            investigatePos = new Vector3(noisePos.x, 0f, noisePos.z);
            investigateTimer = 6.0f;
        }

        public void TakeBonk(float dmg, Vector3 attackerPos, bool isBackstab = false)
        {
            if (IsDead) return;
            hp -= dmg;
            Vector3 away = transform.position - attackerPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            knockVel = away.normalized * (isBackstab ? 12f : 8.5f);
            hitFlashTimer = 0.16f;
            AirportAudio.Instance?.PlayBonk();

            if (hp <= 0f)
            {
                IsDead = true;
                IsAlerted = false;
                if (flashlight != null) flashlight.enabled = false;
                if (cc != null) cc.enabled = false;
                transform.localRotation = Quaternion.Euler(88f, transform.localEulerAngles.y, 0f);
                var p = transform.position; p.y = 0.35f; transform.position = p;
                NightAirportDirector.Instance?.OnGuardDefeated(this, isBackstab);
            }
            else
            {
                // Fight back immediately!
                investigatePos = attackerPos;
                investigateTimer = 4f;
                NightAirportDirector.Instance?.ShowBanner(isBackstab ? "BACKSTAB CRIT!" : "BONK!", isBackstab ? Core.Palette.AccentGold : Core.Palette.HazardOrange);
                NightAirportDirector.Instance?.ShowChat("GUARD", isBackstab ? "MY HEAD!! SOUND THE ALARM!" : "HEY!! PUT THAT BOTTLE DOWN!!", Core.Palette.HazardRed);
            }
        }

        private void MoveSolid(Vector3 delta)
        {
            delta.y = -4f * Time.deltaTime;
            if (cc != null && cc.enabled) cc.Move(delta);
            else transform.position += new Vector3(delta.x, 0f, delta.z);
        }

        private bool HasLineOfSight(Transform target, float maxDist)
        {
            Vector3 eye = transform.position + Vector3.up * 1.55f;
            Vector3 dest = target.position + Vector3.up * (NightAirportDirector.Instance.player.IsCrouching ? 0.72f : 1.25f);
            Vector3 dir = dest - eye;
            float d = dir.magnitude;
            if (d > maxDist) return false;
            if (Physics.Raycast(eye, dir.normalized, out RaycastHit hit, d))
            {
                // Blocked by a wall, closed door, desk, or crate!
                if (hit.collider.transform != target && !hit.collider.transform.IsChildOf(target))
                    return false;
            }
            return true;
        }

        private void AlertNearbyGuards(Vector3 playerPos)
        {
            var all = FindObjectsByType<SecurityGuardAI>();
            foreach (var g in all)
            {
                if (g == null || g == this || g.IsDead) continue;
                if (Vector3.Distance(g.transform.position, transform.position) <= 22f)
                    g.Investigate(playerPos);
            }
        }

        private void Update()
        {
            if (IsDead) return;
            var dir = NightAirportDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null) return;

            if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
            if (alertShoutCooldown > 0f) alertShoutCooldown -= Time.deltaTime;
            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                transform.localScale = Vector3.one * (1f + Mathf.Sin(hitFlashTimer * 42f) * 0.08f);
                if (hitFlashTimer <= 0f) transform.localScale = Vector3.one;
            }

            if (knockVel.sqrMagnitude > 0.08f)
            {
                MoveSolid(knockVel * Time.deltaTime);
                knockVel = Vector3.Lerp(knockVel, Vector3.zero, Time.deltaTime * 8f);
                return;
            }

            Vector3 toPlayer = dir.player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            float angle = Vector3.Angle(transform.forward, toPlayer.normalized);
            bool crouching = dir.player.IsCrouching;
            float detectRange = crouching ? spotDistance * 0.52f : spotDistance;
            float nearRange = crouching ? 2.6f : 4.8f;

            bool hidden = dir.IsPlayerHidden;
            bool seesPlayer = !hidden && dist < detectRange && (angle < 60f || dist < nearRange) && HasLineOfSight(dir.player.transform, detectRange);

            if (seesPlayer)
            {
                if (!IsAlerted && alertShoutCooldown <= 0f)
                {
                    alertShoutCooldown = 7f;
                    AlertNearbyGuards(dir.player.transform.position);
                    dir.ShowBanner("SPOTTED!", Core.Palette.HazardRed);
                }
                IsAlerted = true;
                lastSeenTimer = 3.2f;
                investigatePos = dir.player.transform.position;
            }
            else if (lastSeenTimer > 0f)
            {
                lastSeenTimer -= Time.deltaTime;
                if (lastSeenTimer <= 0f) IsAlerted = false;
            }

            if (IsAlerted)
            {
                if (flashlight != null) flashlight.color = Core.Palette.HazardRed;
                Vector3 chaseTarget = seesPlayer ? dir.player.transform.position : investigatePos;
                Vector3 dVec = chaseTarget - transform.position; dVec.y = 0f;
                if (dVec.magnitude > 0.5f)
                {
                    MoveSolid(dVec.normalized * (chaseSpeed * Time.deltaTime));
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dVec.normalized), Time.deltaTime * 10f);
                }
                if (dist < 1.95f && attackCooldown <= 0f)
                {
                    attackCooldown = 0.95f;
                    dir.DamagePeter(damage);
                }
            }
            else if (investigateTimer > 0f)
            {
                investigateTimer -= Time.deltaTime;
                if (flashlight != null) flashlight.color = Core.Palette.PropTealLight;
                Vector3 toNoise = investigatePos - transform.position; toNoise.y = 0f;
                if (toNoise.magnitude > 1.5f)
                {
                    MoveSolid(toNoise.normalized * (patrolSpeed * 1.25f * Time.deltaTime));
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toNoise.normalized), Time.deltaTime * 6f);
                }
                else
                {
                    transform.Rotate(Vector3.up, Mathf.Sin(Time.time * 2.5f) * 65f * Time.deltaTime);
                }
            }
            else
            {
                if (flashlight != null) flashlight.color = Core.Palette.AccentGold;
                if (waypoints != null && waypoints.Length > 0)
                {
                    Transform wp = waypoints[wpIndex];
                    Vector3 toWp = wp.position - transform.position; toWp.y = 0f;
                    if (toWp.magnitude < 1.3f) wpIndex = (wpIndex + 1) % waypoints.Length;
                    else
                    {
                        MoveSolid(toWp.normalized * (patrolSpeed * Time.deltaTime));
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toWp.normalized), Time.deltaTime * 5f);
                    }
                }
            }
        }
    }
}
