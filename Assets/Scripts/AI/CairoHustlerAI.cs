using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Roaming Cairo Bazaar street hustler ("$2 math trick! / Camel only!").
    /// Patrols smoothly and tries to pinch USD from Peter's wallet if you bump into him.
    /// Responds to usable items: 2-Zilla Coin distracts him; Siri's Perfume repels him!
    /// </summary>
    public class CairoHustlerAI : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 3.6f;
        public float scamRadius = 2.0f;
        public int scamDollars = 3;
        public string scamLine = "my friend! quick $2 math trick — oops you owe me $3!";

        private bool goingToB = true;
        private float cooldown;
        private float distractTimer;
        private Vector3 distractPoint;
        private float stunTimer;
        private Vector3 fleeDir;

        public void DistractTo(Vector3 pos, float duration)
        {
            distractPoint = pos;
            distractTimer = Mathf.Max(distractTimer, duration);
            cooldown = Mathf.Max(cooldown, duration + 1f);
        }

        public void RepelFrom(Vector3 origin, float duration)
        {
            Vector3 away = transform.position - origin;
            away.y = 0f;
            fleeDir = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            stunTimer = Mathf.Max(stunTimer, duration);
            cooldown = Mathf.Max(cooldown, duration + 1.5f);
        }

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;

            float minX = Mathf.Min(pointA.x, pointB.x) - 14f;
            float maxX = Mathf.Max(pointA.x, pointB.x) + 14f;
            float minZ = Mathf.Min(pointA.z, pointB.z) - 14f;
            float maxZ = Mathf.Max(pointA.z, pointB.z) + 14f;

            if (stunTimer > 0f)
            {
                stunTimer -= Time.deltaTime;
                Vector3 nextFlee = transform.position + fleeDir * (speed * 0.9f * Time.deltaTime);
                nextFlee.x = Mathf.Clamp(nextFlee.x, minX, maxX);
                nextFlee.z = Mathf.Clamp(nextFlee.z, minZ, maxZ);
                transform.position = nextFlee;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fleeDir), Time.deltaTime * 10f);
                return;
            }

            if (distractTimer > 0f)
            {
                distractTimer -= Time.deltaTime;
                Vector3 toCoin = distractPoint - transform.position;
                toCoin.y = 0f;
                if (toCoin.magnitude > 0.85f)
                {
                    Vector3 nextCoin = transform.position + toCoin.normalized * (speed * 1.15f * Time.deltaTime);
                    nextCoin.x = Mathf.Clamp(nextCoin.x, minX, maxX);
                    nextCoin.z = Mathf.Clamp(nextCoin.z, minZ, maxZ);
                    transform.position = nextCoin;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toCoin.normalized), Time.deltaTime * 10f);
                }
                else
                {
                    transform.Rotate(Vector3.up, 35f * Time.deltaTime);
                }
                return;
            }

            float activeSpeed = dir.ParanoiaActive ? speed * 1.45f : speed;
            Vector3 target = goingToB ? pointB : pointA;
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.35f) goingToB = !goingToB;
            else
            {
                transform.position += delta.normalized * (activeSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 8f);
            }

            if (cooldown <= 0f && dir.player != null && !dir.IsModalOpen && dir.ActiveVehicle == null)
            {
                Vector3 pd = dir.player.transform.position - transform.position;
                pd.y = 0f;
                if (pd.magnitude < scamRadius)
                {
                    cooldown = 5.5f;
                    dir.GetHustled(scamDollars, scamLine);
                }
            }
        }
    }
}
