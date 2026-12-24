using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Noisy thrown soda can / distraction object (Right-Click in Level 2!).
    /// Bounces on the airport floor and lures nearby Security Guards away from doors!
    /// </summary>
    public class DistractionCan : MonoBehaviour
    {
        public Vector3 velocity;
        public float gravity = 18f;
        public float lureRadius = 19f;
        public float life = 7f;

        private bool alerted;

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }

            if (!alerted)
            {
                velocity += Vector3.down * gravity * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;
                transform.Rotate(new Vector3(540f, 240f, 0f) * Time.deltaTime);

                if (transform.position.y <= 0.16f)
                {
                    var p = transform.position; p.y = 0.16f; transform.position = p;
                    velocity = Vector3.zero;
                    alerted = true;
                    AirportAudio.Instance?.PlayCanClink();
                    var guards = FindObjectsByType<SecurityGuardAI>();
                    int lured = 0;
                    foreach (var g in guards)
                    {
                        if (g == null || g.IsDead) continue;
                        if (Vector3.Distance(g.transform.position, transform.position) <= lureRadius)
                        {
                            g.Investigate(transform.position);
                            lured++;
                        }
                    }
                    if (lured > 0)
                        NightAirportDirector.Instance?.ShowChat("GUARD", "huh?! what was that noise??", Core.Palette.AccentGold);
                }
            }
        }
    }
}
