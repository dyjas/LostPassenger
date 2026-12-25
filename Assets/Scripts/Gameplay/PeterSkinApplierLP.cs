using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    public enum PeterSkinVariant
    {
        PyramidDrip = 0,
        KeffiyehLegend = 1,
        CairoTank = 2
    }

    /// <summary>
    /// Exact 3-skin outfit switcher for Peter Rubclub ported from Cairo Chaos!
    /// Press [P] when near Peter (or call Apply) to cycle:
    ///   0: Pyramid Drip   — black VANS cap, purple/lime tie-dye overshirt, denim jeans, cig & pocket bottle
    ///   1: Keffiyeh Legend — white desert keffiyeh headwrap, tie-dye overshirt, denim jeans, zero cigs
    ///   2: Cairo Tank     — charcoal flat cap, grey tank top, dark jorts, bare calves, cig
    /// </summary>
    public class PeterSkinApplierLP : MonoBehaviour
    {
        public PeterSkinVariant initialSkin = PeterSkinVariant.PyramidDrip;
        public bool allowHotkeyCycle = false;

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
        public Material graphicTeeMat;
        public Material tankTopMat;
        public Material acidDenimMat;
        public Material darkJortsMat;

        public PeterSkinVariant CurrentSkin { get; private set; }
        private InputAction cycleKey;

        private void Awake()
        {
            Apply(initialSkin);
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
                int next = ((int)CurrentSkin + 1) % 3;
                Apply((PeterSkinVariant)next);
            }
        }

        public void Apply(PeterSkinVariant skin)
        {
            CurrentSkin = skin;
            bool isPyramid = skin == PeterSkinVariant.PyramidDrip;
            bool isKeffiyeh = skin == PeterSkinVariant.KeffiyehLegend;
            bool isTank = skin == PeterSkinVariant.CairoTank;

            if (vansCapGroup != null) vansCapGroup.SetActive(isPyramid);
            if (keffiyehGroup != null) keffiyehGroup.SetActive(isKeffiyeh);
            if (flatCapGroup != null) flatCapGroup.SetActive(isTank);
            if (cigaretteObject != null) cigaretteObject.SetActive(!isKeffiyeh);
            if (pocketBottle != null) pocketBottle.SetActive(!isTank);

            SetActiveAll(overshirtParts, !isTank);
            SetActiveAll(shortSleeves, !isTank);
            SetActiveAll(tankOnlyParts, isTank);
            SetActiveAll(bareCalves, isTank);

            if (torsoCoreRenderer != null)
                torsoCoreRenderer.sharedMaterial = isTank ? tankTopMat : graphicTeeMat;

            var legMat = isTank ? darkJortsMat : acidDenimMat;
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
