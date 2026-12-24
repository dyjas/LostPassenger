using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Physical thrown Free Pita! Flies forward, spins, bounces on the terminal floor,
    /// and lures distracted AI Peter straight to it!
    /// </summary>
    public class ThrownPita : MonoBehaviour
    {
        public Vector3 velocity;
        public float gravity = 18f;
        public float life = 7f;
        private bool landed;

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }

            if (!landed)
            {
                velocity += Vector3.down * gravity * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;
                transform.Rotate(new Vector3(420f, 180f, 0f) * Time.deltaTime);

                if (transform.position.y <= 0.14f)
                {
                    var p = transform.position; p.y = 0.14f; transform.position = p;
                    landed = true;
                    velocity = Vector3.zero;
                    transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    var peter = FindAnyObjectByType<PeterFollower>();
                    if (peter != null) peter.LureTo(transform.position);
                    FrankfurtDirector.Instance?.ShowChat("PETER", "WAIT... IS THAT FREE PITA?!", Core.Palette.AccentGold);
                }
            }
        }
    }
}
