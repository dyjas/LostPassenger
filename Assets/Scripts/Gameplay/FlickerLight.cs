using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Subtle buzzing 3:00 AM fluorescent flicker for empty airport hallways!
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        public float baseIntensity = 3.2f;
        public float flickerStrength = 0.65f;
        public float speed = 7f;

        private Light target;
        private float seed;

        private void Awake()
        {
            target = GetComponent<Light>();
            seed = Random.Range(0f, 100f);
            if (target != null && baseIntensity <= 0f) baseIntensity = target.intensity;
        }

        private void Update()
        {
            if (target == null) return;
            float n = Mathf.PerlinNoise(seed, Time.time * speed);
            float dip = n > 0.78f ? 0.3f : 1f;
            target.intensity = baseIntensity * dip * (1f - flickerStrength * 0.15f + n * flickerStrength * 0.2f);
        }
    }
}
