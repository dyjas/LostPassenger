using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Lightweight procedural SFX generator for Lost Passenger (doors, keycard beeps,
    /// bottle BONK, soda can clink, pickups, locked rattle, bus engine/chime, casino
    /// slot spin / card flip / cash register, and sand vs marble footsteps).
    /// Zero external audio assets required; plays cleanly in builds.
    /// </summary>
    public class AirportAudio : MonoBehaviour
    {
        public static AirportAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource stepSource;
        private AudioClip doorOpenClip;
        private AudioClip doorLockedClip;
        private AudioClip keycardClip;
        private AudioClip bonkClip;
        private AudioClip canClinkClip;
        private AudioClip pickupClip;
        private AudioClip flashlightClip;

        // Level 3 polish clips
        private AudioClip busEngineClip;
        private AudioClip busChimeClip;
        private AudioClip slotTickClip;
        private AudioClip slotWinClip;
        private AudioClip cardFlipClip;
        private AudioClip cashRegisterClip;
        private AudioClip footstepSandClip;
        private AudioClip footstepMarbleClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            stepSource = gameObject.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.spatialBlend = 0f;

            doorOpenClip = MakeNoiseBurst("DoorSlide", 0.34f, 0.25f, 380f, false);
            doorLockedClip = MakeTonePair("Locked", 150f, 110f, 0.08f, 0.3f);
            keycardClip = MakeTonePair("Keycard", 880f, 1320f, 0.09f, 0.28f);
            bonkClip = MakeBonk("Bonk", 0.22f);
            canClinkClip = MakeTonePair("CanClink", 1900f, 1450f, 0.05f, 0.22f);
            pickupClip = MakeTonePair("Pickup", 560f, 840f, 0.08f, 0.25f);
            flashlightClip = MakeNoiseBurst("Click", 0.04f, 0.18f, 1800f, false);

            busEngineClip = MakeBusEngine("BusEngine", 1.25f);
            busChimeClip = MakeBusDoorChime("BusChime");
            slotTickClip = MakeSlotTick("SlotTick");
            slotWinClip = MakeSlotWin("SlotWin");
            cardFlipClip = MakeCardFlip("CardFlip");
            cashRegisterClip = MakeCashRegister("CashRegister");
            footstepSandClip = MakeFootstepSand("StepSand");
            footstepMarbleClip = MakeFootstepMarble("StepMarble");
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

        public void PlayBusEngine() => Play(busEngineClip, 0.48f);
        public void PlayBusDoorChime() => Play(busChimeClip, 0.42f);
        public void PlaySlotTick() => PlayPitched(slotTickClip, 0.24f, Random.Range(0.95f, 1.08f));
        public void PlaySlotWin() => Play(slotWinClip, 0.52f);
        public void PlayCardFlip() => PlayPitched(cardFlipClip, 0.42f, Random.Range(0.92f, 1.12f));
        public void PlayCashRegister() => Play(cashRegisterClip, 0.52f);
        public void PlayFootstepSand(float vol = 0.28f) => PlayPitched(footstepSandClip, vol, Random.Range(0.88f, 1.14f));
        public void PlayFootstepMarble(float vol = 0.28f) => PlayPitched(footstepMarbleClip, vol, Random.Range(0.92f, 1.10f));

        private void Play(AudioClip clip, float vol)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, vol);
        }

        private void PlayPitched(AudioClip clip, float vol, float pitch)
        {
            if (clip == null || stepSource == null) return;
            stepSource.pitch = pitch;
            stepSource.PlayOneShot(clip, vol);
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

        private static AudioClip MakeBusEngine(string name, float dur)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI);
                float rpm = Mathf.Lerp(48f, 88f, Mathf.Sin(u * Mathf.PI));
                phase += (rpm / sr) * Mathf.PI * 2f;
                float chug = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2.0f) * 0.25f + Mathf.Sin(phase * 0.5f) * 0.2f;
                smooth = Mathf.Lerp(smooth, Random.value * 2f - 1f, 0.08f);
                data[i] = (chug * 0.65f + smooth * 0.28f) * env * 0.36f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeBusDoorChime(string name)
        {
            const int sr = 22050;
            const float dur = 0.56f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float note1 = t < 0.26f ? Mathf.Sin(t * Mathf.PI * 2f * 659f) * Mathf.Exp(-t * 9f) : 0f;
                float t2 = t - 0.18f;
                float note2 = t2 >= 0f ? Mathf.Sin(t2 * Mathf.PI * 2f * 523f) * Mathf.Exp(-t2 * 8f) : 0f;
                float airEnv = (t > 0.28f) ? Mathf.Sin(((t - 0.28f) / 0.28f) * Mathf.PI) : 0f;
                smooth = Mathf.Lerp(smooth, Random.value * 2f - 1f, 0.25f);
                data[i] = (note1 * 0.42f + note2 * 0.42f + smooth * airEnv * 0.16f) * 0.62f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeSlotTick(string name)
        {
            const int sr = 22050;
            const float dur = 0.032f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = 1f - u;
                float t = i / (float)sr;
                data[i] = (Mathf.Sin(t * Mathf.PI * 2f * 1180f) * 0.6f + (Random.value * 2f - 1f) * 0.4f) * env * env * 0.42f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeSlotWin(string name)
        {
            const int sr = 22050;
            float[] notes = { 523f, 659f, 784f, 1046f };
            int seg = Mathf.RoundToInt(sr * 0.095f);
            var data = new float[seg * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            {
                for (int i = 0; i < seg; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t * 10f);
                    data[k * seg + i] = (Mathf.Sin(t * Mathf.PI * 2f * notes[k]) * 0.75f + Mathf.Sin(t * Mathf.PI * 2f * notes[k] * 2f) * 0.2f) * env * 0.34f;
                }
            }
            var c = AudioClip.Create(name, data.Length, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeCardFlip(string name)
        {
            const int sr = 22050;
            const float dur = 0.085f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI);
                float raw = Random.value * 2f - 1f;
                smooth = Mathf.Lerp(smooth, raw, 0.35f);
                float snap = (raw - smooth) * 0.9f;
                data[i] = snap * env * 0.55f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeCashRegister(string name)
        {
            const int sr = 22050;
            const float dur = 0.55f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                // Mechanical drawer click at start
                float click = t < 0.06f ? (Random.value * 2f - 1f) * Mathf.Exp(-t * 55f) * 0.45f : 0f;
                // Classic bright dual-partial cha-ching bell
                float tb = t - 0.05f;
                float bell = 0f;
                if (tb >= 0f)
                {
                    bell = (Mathf.Sin(tb * Mathf.PI * 2f * 1760f) * 0.55f
                          + Mathf.Sin(tb * Mathf.PI * 2f * 2637f) * 0.32f
                          + Mathf.Sin(tb * Mathf.PI * 2f * 3520f) * 0.13f) * Mathf.Exp(-tb * 7.2f);
                }
                smooth = Mathf.Lerp(smooth, click, 0.6f);
                data[i] = (smooth + bell * 0.55f) * 0.52f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeFootstepSand(string name)
        {
            const int sr = 22050;
            const float dur = 0.16f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float smooth = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float env = Mathf.Sin(u * Mathf.PI) * (1f - u * 0.4f);
                smooth = Mathf.Lerp(smooth, Random.value * 2f - 1f, 0.18f);
                float thud = Mathf.Sin(u * dur * Mathf.PI * 2f * 95f) * Mathf.Exp(-u * 12f) * 0.28f;
                data[i] = (smooth * 0.68f + thud) * env * 0.42f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeFootstepMarble(string name)
        {
            const int sr = 22050;
            const float dur = 0.095f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float t = i / (float)sr;
                float tap = (Mathf.Sin(t * Mathf.PI * 2f * 420f) * 0.5f + Mathf.Sin(t * Mathf.PI * 2f * 980f) * 0.25f) * Mathf.Exp(-t * 48f);
                float click = (Random.value * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.35f;
                data[i] = (tap + click) * (1f - u * 0.5f) * 0.44f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
