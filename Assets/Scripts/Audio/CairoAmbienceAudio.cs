using UnityEngine;

namespace LostPassenger.FP
{
    /// <summary>
    /// Procedural Cairo street ambience bed + surface-aware footsteps (sand vs marble/tile)
    /// for Level 3. Automatically ducks slightly indoors and pauses cleanly with PauseMenuController.
    /// </summary>
    public class CairoAmbienceAudio : MonoBehaviour
    {
        public static CairoAmbienceAudio Instance { get; private set; }

        [Header("Balance")]
        [Range(0f, 0.5f)] public float outdoorAmbienceVol = 0.14f;
        [Range(0f, 0.5f)] public float indoorAmbienceVol = 0.045f;
        [Range(0f, 0.6f)] public float footstepVol = 0.28f;

        private AudioSource ambienceSource;
        private AudioSource distantHornSource;
        private float hornTimer = 11f;
        private float stepDistAccum;
        private Vector3 lastPlayerPos;
        private bool hasLastPos;
        private CharacterController playerCc;
        private AudioClip hornClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.loop = true;
            ambienceSource.playOnAwake = false;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.volume = 0f;
            ambienceSource.clip = MakeCairoStreetBed("CairoStreetAmbience", 6.0f);

            distantHornSource = gameObject.AddComponent<AudioSource>();
            distantHornSource.loop = false;
            distantHornSource.playOnAwake = false;
            distantHornSource.spatialBlend = 0f;
            hornClip = MakeDistantHorn("DistantCairoHorn");
        }

        private void Start()
        {
            ambienceSource?.Play();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static bool IsMarbleInterior(Vector3 pos)
        {
            // Star View Inn (Lobby, Suite 304, Rooftop tile)
            if (pos.x >= -24f && pos.x <= 24f && pos.z >= -70f && pos.z <= -26f) return true;
            // Nile Gold Casino
            if (pos.x >= 36f && pos.x <= 60f && pos.z >= -49f && pos.z <= -27f) return true;
            // Baladi Meze Diner & Luxury Bistro
            if (pos.x >= -53f && pos.x <= -31f && pos.z >= -48f && pos.z <= -32f) return true;
            if (pos.x >= 67f && pos.x <= 89f && pos.z >= -48f && pos.z <= -32f) return true;
            // Walk-in shops
            if (pos.x >= -36f && pos.x <= -20f && pos.z >= 22f && pos.z <= 38f) return true; // MiniMart
            if (pos.x >= 20f && pos.x <= 32f && pos.z >= 18f && pos.z <= 30f) return true;   // CigShop
            if (pos.x >= 28f && pos.x <= 40f && pos.z >= 42f && pos.z <= 54f) return true;   // PerfumeShop
            if (pos.x >= -36f && pos.x <= -20f && pos.z >= 94f && pos.z <= 110f) return true; // FancyRestaurant
            if (pos.x >= -45f && pos.x <= -31f && pos.z >= 118f && pos.z <= 130f) return true; // IceCreamParlor
            // Downtown Cairo plaza (stone & tile)
            if (pos.x > 215f && pos.z >= 5f && pos.z <= 75f) return true;
            return false;
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused)
            {
                if (ambienceSource != null && ambienceSource.isPlaying) ambienceSource.Pause();
                return;
            }
            if (ambienceSource != null && !ambienceSource.isPlaying) ambienceSource.UnPause();

            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.player == null)
            {
                if (ambienceSource != null)
                    ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, 0f, Time.unscaledDeltaTime * 0.4f);
                hasLastPos = false;
                return;
            }

            Vector3 pos = dir.player.transform.position;
            bool indoors = IsMarbleInterior(pos);
            float targetVol = indoors ? indoorAmbienceVol : outdoorAmbienceVol;
            if (dir.IsModalOpen) targetVol *= 0.65f;
            if (ambienceSource != null)
                ambienceSource.volume = Mathf.Lerp(ambienceSource.volume, targetVol, Time.deltaTime * 2.2f);

            // Occasional subtle distant Cairo traffic horn outdoors
            if (!indoors && !dir.IsModalOpen && !CairoBusStop.IsRiding)
            {
                hornTimer -= Time.deltaTime;
                if (hornTimer <= 0f)
                {
                    hornTimer = Random.Range(14f, 28f);
                    if (distantHornSource != null && hornClip != null)
                    {
                        distantHornSource.pitch = Random.Range(0.90f, 1.12f);
                        distantHornSource.PlayOneShot(hornClip, Random.Range(0.035f, 0.065f));
                    }
                }
            }

            // Surface-aware footsteps (sand vs marble/tile)
            if (playerCc == null) playerCc = dir.player.GetComponent<CharacterController>();
            if (!hasLastPos)
            {
                lastPlayerPos = pos;
                hasLastPos = true;
                return;
            }

            Vector3 delta = pos - lastPlayerPos;
            delta.y = 0f;
            lastPlayerPos = pos;

            float d = delta.magnitude;
            bool grounded = playerCc == null || playerCc.isGrounded;
            if (grounded && !dir.IsModalOpen && !CairoBusStop.IsRiding && dir.ActiveVehicle == null && d > 0.005f && d < 2.0f)
            {
                stepDistAccum += d;
                float stride = dir.player.IsSprinting ? 2.25f : (dir.player.IsCrouching ? 1.5f : 1.95f);
                if (stepDistAccum >= stride)
                {
                    stepDistAccum = 0f;
                    float vol = footstepVol * (dir.player.IsCrouching ? 0.55f : (dir.player.IsSprinting ? 1.15f : 0.9f));
                    if (indoors)
                        AirportAudio.Instance?.PlayFootstepMarble(vol);
                    else
                        AirportAudio.Instance?.PlayFootstepSand(vol);
                }
            }
            else if (d >= 2.0f)
            {
                stepDistAccum = 0f;
            }
        }

        private static AudioClip MakeCairoStreetBed(string name, float dur)
        {
            const int sr = 22050;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            float lowA = 0f;
            float lowB = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                // Seamless crossfade envelope weight at loop edges
                float raw = Random.value * 2f - 1f;
                lowA = Mathf.Lerp(lowA, raw, 0.025f);
                lowB = Mathf.Lerp(lowB, lowA, 0.015f);
                // Warm breeze + soft distant city traffic murmur
                float breeze = (lowA - lowB) * (0.48f + 0.18f * Mathf.Sin(t * 0.9f));
                float murmur = lowB * 0.62f;
                float distantHum = Mathf.Sin(t * Mathf.PI * 2f * 62f) * 0.028f * (0.7f + 0.3f * Mathf.Sin(t * 1.4f));
                float sample = (breeze + murmur + distantHum) * 0.55f;
                // Gentle loop boundary blend over 0.15s
                float edge = Mathf.Min(u / 0.025f, (1f - u) / 0.025f, 1f);
                data[i] = sample * Mathf.SmoothStep(0f, 1f, edge);
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip MakeDistantHorn(string name)
        {
            const int sr = 22050;
            const float dur = 0.42f;
            int n = Mathf.RoundToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)n;
                // Double toot muted horn
                float gate = (u < 0.36f || (u > 0.52f && u < 0.92f)) ? 1f : 0f;
                float sig = (Mathf.Sin(t * Mathf.PI * 2f * 392f) * 0.6f + Mathf.Sin(t * Mathf.PI * 2f * 494f) * 0.4f);
                data[i] = sig * gate * 0.32f;
            }
            var c = AudioClip.Create(name, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
