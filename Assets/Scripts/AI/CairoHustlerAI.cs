using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Roaming Cairo Bazaar street hustler ("$2 math trick! / Camel only!").
    /// Patrols smoothly and tries to pinch $3 USD from Peter's wallet if you bump right into him!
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

        private void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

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
