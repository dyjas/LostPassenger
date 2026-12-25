using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Smoothly cruising Cairo ring-road taxi traffic following a rectangular waypoint loop!
    /// Makes the Giza road feel alive day and night (headlights shine onto the asphalt!).
    /// </summary>
    public class CairoTrafficCar : MonoBehaviour
    {
        public Vector3[] loopPoints;
        public float speed = 11.5f;
        private int wpIndex;

        private void Update()
        {
            if (loopPoints == null || loopPoints.Length < 2) return;
            Vector3 tgt = loopPoints[wpIndex];
            Vector3 delta = tgt - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 1.8f)
            {
                wpIndex = (wpIndex + 1) % loopPoints.Length;
            }
            else
            {
                transform.position += delta.normalized * (speed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 6f);
            }
        }
    }
}
