using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Lightweight procedural SFX generator for Lost Passenger (doors, keycard beeps,
    /// bottle BONK, soda can clink, pickups, locked rattle, and soft airport room hum).
    /// Zero external audio assets required; plays cleanly in builds.
    /// </summary>
    public class AirportAudio : MonoBehaviour
    {
        public static AirportAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioClip doorOpenClip;
        private AudioClip doorLockedClip;
        private AudioClip keycardClip;
        private AudioClip bonkClip;
        private AudioClip canClinkClip;
        private AudioClip pickupClip;
        private AudioClip flashlightClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            doorOpenClip = MakeNoiseBurst("DoorSlide", 0.34f, 0.25f, 380f, false);
            doorLockedClip = MakeTonePair("Locked", 150f, 110f, 0.08f, 0.3f);
            keycardClip = MakeTonePair("Keycard", 880f, 1320f, 0.09f, 0.28f);
            bonkClip = MakeBonk("Bonk", 0.22f);
            canClinkClip = MakeTonePair("CanClink", 1900f, 1450f, 0.05f, 0.22f);
            pickupClip = MakeTonePair("Pickup", 560f, 840f, 0.08f, 0.25f);
            flashlightClip = MakeNoiseBurst("Click", 0.04f, 0.18f, 1800f, false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void PlayDoorOpen() => Play(doorOpenClip, 0.55f);
        public void PlayDoorLocked() => Play(doorLockedClip, 0.6f);
        public void PlayKeycard() => Play(keycardClip, 0.65f);
        public void PlayBonk() => Play(bonkClip, 0.78f);
        public void PlayCanClink() => Play(canClinkClip, 0.55f);
        public void PlayPickup() => Play(pickupClip, 0.55f);
        public void PlayFlashlight() => Play(flashlightClip, 0.45f);

        private void Play(AudioClip clip, float vol)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, vol);
        }

        private static AudioClip MakeTonePair(string name, float f1, float f2, float segDur, float vol)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * segDur * 2f);
            var data = new float[n];
            int half = n / 2;
            for (int i = 0; i < n; i++)
            {
                float f = i < half ? f1 : f2;
                float t = i / (float)sr;
                float env = 1f - ((i % half) / (float)half);
                data[i] = Mathf.Sin(t * Mathf.PI * 2f * f) * env * vol;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeBonk(string name, float dur)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float freq = Mathf.Lerp(260f, 68f, u);
                float env = (1f - u) * (1f - u);
                float noise = (Random.value * 2f - 1f) * 0.25f * (1f - u);
                data[i] = (Mathf.Sin(u * dur * Mathf.PI * 2f * freq) + noise) * env * 0.55f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeNoiseBurst(string name, float dur, float vol, float toneHz, bool rising)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI);
                float raw = Random.value * 2f - 1f;
                smooth = Mathf.Lerp(smooth, raw, 0.14f);
                float hum = Mathf.Sin(u * dur * Mathf.PI * 2f * (rising ? toneHz * (1f + u) : toneHz * 0.5f)) * 0.12f;
                data[i] = (smooth * 0.85f + hum) * env * vol;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
