using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Full 6-slot first-person usable toolbelt rooted in the real 2024 Cairo trip!
    ///   [1] Schweppes Citrus  — refills 100% stamina + refreshing speed boost
    ///   [2] Lay's Chips       — calms Hashish Paranoia immediately + Patience boost
    ///   [3] Cig & Lighter     — puff w/ glowing ember & smoke; +10% Squad Patience!
    ///   [4] 2 Zilla Coin      — tosses a spinning Polish coin that distracts nearby hustlers!
    ///   [5] Sparkling Water   — fancy dinner flex: huge sprint surge + stamina refill!
    ///   [6] Siri's Perfume    — sprays floral mist that repels nearby hustlers for 6s!
    ///   [0] Hands / Holster   — [LMB] uses the currently held 3D item
    /// </summary>
    public class CairoSnackInventory : MonoBehaviour
    {
        [Header("First-Person Viewmodels")]
        public GameObject schweppesViewmodel;
        public GameObject laysViewmodel;
        public GameObject cigViewmodel;
        public GameObject coinViewmodel;
        public GameObject waterViewmodel;
        public GameObject perfumeViewmodel;
        public GameObject hatViewmodel;
        public GameObject hatBrimOverlay;
        public TextMeshProUGUI snackHudText;

        public int SchweppesCount { get; private set; } = 2;
        public int LaysCount { get; private set; } = 2;
        public int CigCount { get; private set; } = 3;
        public int CoinCount { get; private set; } = 3;
        public int WaterCount { get; private set; } = 1;
        public int PerfumeCount { get; private set; } = 1;
        public bool HasEgyptHat { get; private set; } = true;
        public bool IsWearingEgyptHat { get; private set; }
        public int SelectedSlot { get; private set; } // 0=hands, 1..7=items

        private InputAction k0, k1, k2, k3, k4, k5, k6, k7, useKey;
        private float useAnim;
        private int animatingSlot;
        private readonly Vector3[] baseLocalPos = new Vector3[8];
        private bool baseCaptured;
        private bool hatPatienceGiven;

        private void Awake()
        {
            k0 = new InputAction("Slot0", InputActionType.Button, "<Keyboard>/0");
            k1 = new InputAction("Slot1", InputActionType.Button, "<Keyboard>/1");
            k2 = new InputAction("Slot2", InputActionType.Button, "<Keyboard>/2");
            k3 = new InputAction("Slot3", InputActionType.Button, "<Keyboard>/3");
            k4 = new InputAction("Slot4", InputActionType.Button, "<Keyboard>/4");
            k5 = new InputAction("Slot5", InputActionType.Button, "<Keyboard>/5");
            k6 = new InputAction("Slot6", InputActionType.Button, "<Keyboard>/6");
            k7 = new InputAction("Slot7", InputActionType.Button, "<Keyboard>/7");
            useKey = new InputAction("ItemUse", InputActionType.Button, "<Mouse>/leftButton");
        }

        private void Start()
        {
            CaptureBases();
            Select(1);
        }

        private void CaptureBases()
        {
            if (baseCaptured) return;
            for (int i = 1; i <= 7; i++)
            {
                var vm = GetVM(i);
                if (vm != null) baseLocalPos[i] = vm.transform.localPosition;
            }
            baseCaptured = true;
        }

        private void OnEnable()
        {
            k0?.Enable(); k1?.Enable(); k2?.Enable(); k3?.Enable();
            k4?.Enable(); k5?.Enable(); k6?.Enable(); k7?.Enable(); useKey?.Enable();
            RefreshUI();
        }
        private void OnDisable()
        {
            k0?.Disable(); k1?.Disable(); k2?.Disable(); k3?.Disable();
            k4?.Disable(); k5?.Disable(); k6?.Disable(); k7?.Disable(); useKey?.Disable();
        }
        private void OnDestroy()
        {
            k0?.Dispose(); k1?.Dispose(); k2?.Dispose(); k3?.Dispose();
            k4?.Dispose(); k5?.Dispose(); k6?.Dispose(); k7?.Dispose(); useKey?.Dispose();
        }

        private GameObject GetVM(int slot) => slot switch
        {
            1 => schweppesViewmodel,
            2 => laysViewmodel,
            3 => cigViewmodel,
            4 => coinViewmodel,
            5 => waterViewmodel,
            6 => perfumeViewmodel,
            7 => hatViewmodel,
            _ => null
        };

        private int GetCount(int slot) => slot switch
        {
            1 => SchweppesCount,
            2 => LaysCount,
            3 => CigCount,
            4 => CoinCount,
            5 => WaterCount,
            6 => PerfumeCount,
            7 => HasEgyptHat ? 1 : 0,
            _ => 0
        };

        public void AddSchweppes(int amt = 1) { SchweppesCount += amt; Select(1); }
        public void AddLays(int amt = 1) { LaysCount += amt; Select(2); }
        public void AddCig(int amt = 1) { CigCount += amt; Select(3); }
        public void AddCoins(int amt = 1) { CoinCount += amt; Select(4); }
        public void AddSparklingWater(int amt = 1) { WaterCount += amt; Select(5); }
        public void AddPerfume(int amt = 1) { PerfumeCount += amt; Select(6); }

        public void Select(int slot)
        {
            CaptureBases();
            SelectedSlot = slot;
            for (int i = 1; i <= 7; i++)
            {
                var vm = GetVM(i);
                if (vm != null)
                {
                    bool show = slot == i && GetCount(i) > 0 && !(i == 7 && IsWearingEgyptHat);
                    vm.SetActive(show);
                    if (baseCaptured) vm.transform.localPosition = baseLocalPos[i];
                }
            }
            if (hatBrimOverlay != null) hatBrimOverlay.SetActive(IsWearingEgyptHat);
            if (slot != 0)
            {
                var phone = GetComponent<CairoPhoneCamera>();
                if (phone != null && phone.IsCameraUp) phone.SetCameraUp(false);
            }
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (snackHudText == null) return;
            string Tag(int s, string name, int cnt)
                => SelectedSlot == s ? $"<color=#F5C438>[{s}] {name} x{cnt}</color>" : $"[{s}] {name} x{cnt}";
            string hatState = IsWearingEgyptHat ? "ON" : "OFF";
            string hatTag = SelectedSlot == 7 ? $"<color=#F5C438>[7] EGYPT HAT ({hatState})</color>" : $"[7] EGYPT HAT ({hatState})";
            snackHudText.text =
                $"{Tag(1, "SCHWEPPES", SchweppesCount)}  •  {Tag(2, "LAY'S", LaysCount)}  •  {Tag(3, "CIG", CigCount)}  •  " +
                $"{Tag(4, "2 ZILLA", CoinCount)}  •  {Tag(5, "H2O", WaterCount)}  •  {Tag(6, "PERFUME", PerfumeCount)}  •  {hatTag}";
        }

        private void SpawnBurst(Vector3 pos, Color col, int count, float speed, float size)
        {
            var go = new GameObject("ItemFX");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = col;
            main.gravityModifier = -0.12f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 28f;
            sh.radius = 0.08f;
            var mr = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
            mat.SetColor("_BaseColor", col);
            mr.material = mat;
            ps.Play();
            Destroy(go, 2.2f);
        }

        private void ThrowZillaCoin(CairoDirector dir)
        {
            var cam = dir.playerCamera != null ? dir.playerCamera : Camera.main;
            if (cam == null) return;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.9f - Vector3.up * 0.15f;
            var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "ThrownZillaCoin";
            coin.transform.position = origin;
            coin.transform.localScale = new Vector3(0.24f, 0.03f, 0.24f);
            var mr = coin.GetComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.24f));
            mat.SetFloat("_Metallic", 0.95f);
            mat.SetFloat("_Smoothness", 0.85f);
            mr.material = mat;
            var rb = coin.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.linearVelocity = cam.transform.forward * 14f + Vector3.up * 3.8f;
            rb.angularVelocity = new Vector3(18f, 22f, 12f);

            Vector3 landingEst = origin + new Vector3(cam.transform.forward.x, 0f, cam.transform.forward.z).normalized * 9f;
            int distracted = 0;
            foreach (var h in FindObjectsByType<CairoHustlerAI>())
            {
                if (Vector3.Distance(h.transform.position, landingEst) <= 18f)
                {
                    h.DistractTo(landingEst, 7.5f);
                    distracted++;
                }
            }
            dir.ShowBanner(distracted > 0 ? $"2 ZILLA! {distracted} HUSTLER(S) BAITED!" : "FLIPPED 2 ZILLA!", Palette.AccentGold);
            dir.ShowChat("PETER", "\"do you want 2 zilla?\" — classic Giza decoy!", Palette.AccentGold);
            Destroy(coin, 9f);
        }

        private void SprayPerfume(CairoDirector dir)
        {
            var cam = dir.playerCamera != null ? dir.playerCamera : Camera.main;
            Vector3 origin = cam != null ? cam.transform.position + cam.transform.forward * 1.1f : transform.position + transform.forward;
            SpawnBurst(origin, new Color(0.88f, 0.62f, 1f, 0.55f), 28, 3.8f, 0.22f);
            int repelled = 0;
            foreach (var h in FindObjectsByType<CairoHustlerAI>())
            {
                if (Vector3.Distance(h.transform.position, transform.position) <= 14f)
                {
                    h.RepelFrom(transform.position, 6.5f);
                    repelled++;
                }
            }
            FriendsPatienceHUD.Instance?.AddPatience(6f, "Siri's perfume mist!");
            dir.ShowBanner(repelled > 0 ? $"SPRAYED! REPELLED {repelled} HUSTLER(S)!" : "SIRI'S PERFUME MIST!", Palette.PropTealLight);
            dir.ShowChat("PETER", "smells like $30 straight to $0 — even hustlers ran away!", Palette.PropTealLight);
        }

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen) return;

            if (k0.WasPressedThisFrame()) Select(0);
            if (k1.WasPressedThisFrame()) Select(1);
            if (k2.WasPressedThisFrame()) Select(2);
            if (k3.WasPressedThisFrame()) Select(3);
            if (k4.WasPressedThisFrame()) Select(4);
            if (k5.WasPressedThisFrame()) Select(5);
            if (k6.WasPressedThisFrame()) Select(6);
            if (k7.WasPressedThisFrame()) Select(7);

            if (useAnim > 0f)
            {
                useAnim -= Time.deltaTime;
                var vm = GetVM(animatingSlot);
                if (vm != null && vm.activeSelf && baseCaptured)
                {
                    float kick = Mathf.Sin(Mathf.Clamp01(useAnim / 0.28f) * Mathf.PI) * 0.14f;
                    vm.transform.localPosition = baseLocalPos[animatingSlot] + new Vector3(0f, kick, -kick * 0.35f);
                }
            }

            if (GrabbableLoot.CurrentlyHeld == null && useKey.WasPressedThisFrame() && Cursor.lockState == CursorLockMode.Locked && SelectedSlot >= 1 && GetCount(SelectedSlot) > 0)
            {
                animatingSlot = SelectedSlot;
                useAnim = 0.28f;
                var cam = dir.playerCamera != null ? dir.playerCamera : Camera.main;
                Vector3 fxPos = cam != null ? cam.transform.position + cam.transform.forward * 0.9f : transform.position + Vector3.up * 1.4f;

                switch (SelectedSlot)
                {
                    case 1:
                        SchweppesCount--;
                        AirportAudio.Instance?.PlayCanClink();
                        dir.player?.RefillStamina();
                        dir.player?.ApplySpeedBoost(1.32f, 4.5f);
                        FriendsPatienceHUD.Instance?.AddPatience(5f, "Ice-cold Schweppes!");
                        dir.ShowBanner("FIZZY SCHWEPPES! +STAMINA", Palette.AccentGold);
                        dir.ShowChat("PETER", "ahhh ice-cold Schweppes in Giza!! best drink on earth", Palette.AccentGold);
                        break;
                    case 2:
                        LaysCount--;
                        AirportAudio.Instance?.PlayPickup();
                        dir.CalmParanoia();
                        FriendsPatienceHUD.Instance?.AddPatience(5f, "Lay's snack break");
                        dir.ShowBanner("CRUNCH! LAY'S CHIPS!", Palette.HazardOrange);
                        dir.ShowChat("CASPER", "everyday Cairo lunch: Lay's chips & Schweppes!", Palette.PropTealLight);
                        break;
                    case 3:
                        CigCount--;
                        AirportAudio.Instance?.PlayFlashlight();
                        SpawnBurst(fxPos, new Color(0.88f, 0.90f, 0.95f, 0.38f), 20, 1.4f, 0.24f);
                        FriendsPatienceHUD.Instance?.AddPatience(10f, "Quick smoke break");
                        dir.ShowBanner("PUFF... +10% PATIENCE", Palette.HazardOrange);
                        dir.ShowChat("SUPA", "smooth Egyptian cig bro. worth every zilla.", Palette.AccentGold);
                        break;
                    case 4:
                        CoinCount--;
                        AirportAudio.Instance?.PlayCanClink();
                        ThrowZillaCoin(dir);
                        break;
                    case 5:
                        WaterCount--;
                        AirportAudio.Instance?.PlayCanClink();
                        dir.player?.RefillStamina();
                        dir.player?.ApplySpeedBoost(1.50f, 6.0f);
                        dir.CalmParanoia();
                        FriendsPatienceHUD.Instance?.AddPatience(8f, "Sparkling water flex!");
                        dir.ShowBanner("SPARKLING H2O! MAX SPRINT", Palette.PropTealLight);
                        dir.ShowChat("CASPER", "\"don't be ridiculous I'll buy you water\" — SPARKLING?!", Palette.PropTealLight);
                        break;
                    case 6:
                        PerfumeCount--;
                        AirportAudio.Instance?.PlayFlashlight();
                        SprayPerfume(dir);
                        break;
                    case 7:
                        IsWearingEgyptHat = !IsWearingEgyptHat;
                        AirportAudio.Instance?.PlayPickup();
                        if (IsWearingEgyptHat)
                        {
                            if (!hatPatienceGiven)
                            {
                                hatPatienceGiven = true;
                                FriendsPatienceHUD.Instance?.AddPatience(10f, "White EGYPT bucket hat drip!");
                            }
                            dir.ShowBanner("EGYPT HAT ON! -50% SCAM COST", Palette.AccentGold);
                            dir.ShowChat("PETER", "yo that white EGYPT bucket hat goes HARD in Giza!!", Palette.AccentGold);
                        }
                        else
                        {
                            dir.ShowBanner("EGYPT HAT OFF", Palette.PropTealLight);
                        }
                        Select(7);
                        return;
                }

                if (GetCount(SelectedSlot) <= 0)
                {
                    int fallback = 0;
                    for (int i = 1; i <= 6; i++) if (GetCount(i) > 0) { fallback = i; break; }
                    Select(fallback);
                }
                else RefreshUI();
            }
        }
    }
}
