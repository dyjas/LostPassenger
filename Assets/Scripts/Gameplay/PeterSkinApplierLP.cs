using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    public enum PeterSkinVariant
    {
        PyramidDrip = 0,
        KeffiyehLegend = 1,
        CairoTank = 2,
        TurtleneckBun = 3
    }

    /// <summary>
    /// Exact 4-skin outfit switcher for Peter Rubclub in the initial CairoChaos toon style!
    /// Selection persists via PlayerPrefs so choosing a skin on the Title Screen applies in all levels.
    ///   0: Pyramid Drip    — black VANS cap, purple/lime tie-dye overshirt, denim jeans, cig & pocket bottle
    ///   1: Keffiyeh Legend — white desert keffiyeh headwrap, tie-dye overshirt, denim jeans, zero cigs
    ///   2: Cairo Tank      — charcoal flat cap, grey tank top, dark jorts, bare calves, cig
    ///   3: Turtleneck Bun  — ponytail bun, tortoiseshell glasses, full beard, black turtleneck, silver chain, cig
    /// </summary>
    public class PeterSkinApplierLP : MonoBehaviour
    {
        public const string PrefsKey = "LP_SelectedPeterSkin";

        public static PeterSkinVariant SavedSkin
        {
            get => (PeterSkinVariant)Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, 0), 0, 3);
            set
            {
                PlayerPrefs.SetInt(PrefsKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static string GetDisplayName(PeterSkinVariant v) => v switch
        {
            PeterSkinVariant.PyramidDrip => "PYRAMID DRIP",
            PeterSkinVariant.KeffiyehLegend => "KEFFIYEH LEGEND",
            PeterSkinVariant.CairoTank => "CAIRO TANK",
            PeterSkinVariant.TurtleneckBun => "TURTLENECK BUN",
            _ => "PYRAMID DRIP"
        };

        public PeterSkinVariant initialSkin = PeterSkinVariant.PyramidDrip;
        public bool loadFromSavedSkin = false;
        public bool allowHotkeyCycle = false;

        [Header("Classic 3 Skins")]
        public GameObject vansCapGroup;
        public GameObject keffiyehGroup;
        public GameObject flatCapGroup;
        public GameObject cigaretteObject;
        public GameObject[] overshirtParts;
        public GameObject[] shortSleeves;
        public GameObject[] tankOnlyParts;
        public GameObject pocketBottle;
        public Renderer torsoCoreRenderer;
        public Renderer leftPantRenderer;
        public Renderer rightPantRenderer;
        public GameObject[] bareCalves;
        public GameObject[] classicHeadParts;
        public GameObject[] classicBagParts;
        public GameObject[] classicArmSkinParts;

        [Header("Skin 4: Turtleneck Bun")]
        public GameObject[] bunSkinOnlyParts;

        [Header("Materials")]
        public Material graphicTeeMat;
        public Material tankTopMat;
        public Material turtleneckMat;
        public Material acidDenimMat;
        public Material darkJortsMat;
        public Material darkCharcoalMat;

        public PeterSkinVariant CurrentSkin { get; private set; }
        private InputAction cycleKey;

        private void Awake()
        {
            Apply(loadFromSavedSkin ? SavedSkin : initialSkin);
            if (allowHotkeyCycle)
            {
                cycleKey = new InputAction("CyclePeterSkin", binding: "<Keyboard>/p");
                cycleKey.Enable();
            }
        }

        private void OnDestroy()
        {
            cycleKey?.Disable();
            cycleKey?.Dispose();
        }

        private void Update()
        {
            if (allowHotkeyCycle && cycleKey != null && cycleKey.WasPressedThisFrame())
            {
                int next = ((int)CurrentSkin + 1) % 4;
                var v = (PeterSkinVariant)next;
                SavedSkin = v;
                Apply(v);
            }
        }

        public void Apply(PeterSkinVariant skin)
        {
            CurrentSkin = skin;
            bool isPyramid = skin == PeterSkinVariant.PyramidDrip;
            bool isKeffiyeh = skin == PeterSkinVariant.KeffiyehLegend;
            bool isTank = skin == PeterSkinVariant.CairoTank;
            bool isBun = skin == PeterSkinVariant.TurtleneckBun;

            if (vansCapGroup != null) vansCapGroup.SetActive(isPyramid);
            if (keffiyehGroup != null) keffiyehGroup.SetActive(isKeffiyeh);
            if (flatCapGroup != null) flatCapGroup.SetActive(isTank);
            if (cigaretteObject != null) cigaretteObject.SetActive(!isKeffiyeh);
            if (pocketBottle != null) pocketBottle.SetActive(isPyramid || isKeffiyeh);

            SetActiveAll(overshirtParts, isPyramid || isKeffiyeh);
            SetActiveAll(shortSleeves, isPyramid || isKeffiyeh);
            SetActiveAll(tankOnlyParts, isTank);
            SetActiveAll(bareCalves, isTank);
            SetActiveAll(classicHeadParts, !isBun);
            SetActiveAll(classicBagParts, !isBun);
            SetActiveAll(classicArmSkinParts, !isBun);
            SetActiveAll(bunSkinOnlyParts, isBun);

            if (torsoCoreRenderer != null)
                torsoCoreRenderer.sharedMaterial = isBun ? turtleneckMat : (isTank ? tankTopMat : graphicTeeMat);

            var legMat = isBun ? darkCharcoalMat : (isTank ? darkJortsMat : acidDenimMat);
            float pantPosY = isTank ? -0.15f : -0.28f;
            float pantScaleY = isTank ? 0.16f : 0.28f;
            if (leftPantRenderer != null)
            {
                leftPantRenderer.sharedMaterial = legMat;
                leftPantRenderer.transform.localPosition = new Vector3(0f, pantPosY, 0f);
                leftPantRenderer.transform.localScale = new Vector3(0.205f, pantScaleY, 0.205f);
            }
            if (rightPantRenderer != null)
            {
                rightPantRenderer.sharedMaterial = legMat;
                rightPantRenderer.transform.localPosition = new Vector3(0f, pantPosY, 0f);
                rightPantRenderer.transform.localScale = new Vector3(0.205f, pantScaleY, 0.205f);
            }
        }

        private static void SetActiveAll(GameObject[] objs, bool active)
        {
            if (objs == null) return;
            foreach (var g in objs)
                if (g != null) g.SetActive(active);
        }
    }
}
