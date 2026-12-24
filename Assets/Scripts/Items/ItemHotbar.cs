using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Tactile first-person held-item hotbar (1-4 keys + scroll wheel + Left-Click to use/throw!).
    /// Actually shows the physical 3D object right in front of your face!
    /// </summary>
    public class ItemHotbar : MonoBehaviour
    {
        public Camera playerCamera;
        public PeterFollower peter;
        public Transform pitaSpawnPoint;
        public Material pitaMaterial;

        [Header("Physical 3D Viewmodels")]
        public GameObject[] viewmodels = new GameObject[4]; // Phone, BoardingPass, FreePita, TwoZilla

        [Header("Hotbar HUD")]
        public Image[] slotBgs = new Image[4];
        public TextMeshProUGUI heldItemLabel;

        public HeldItemType CurrentItem { get; private set; } = HeldItemType.Phone;

        private InputAction[] slotActions = new InputAction[4];
        private InputAction useAction;
        private InputAction scrollAction;
        private float useAnimTimer;

        private void Awake()
        {
            for (int i = 0; i < 4; i++)
            {
                slotActions[i] = new InputAction($"Slot{i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
            }
            useAction = new InputAction("UseItem", InputActionType.Button, "<Mouse>/leftButton");
            scrollAction = new InputAction("ScrollSlot", InputActionType.Value, "<Mouse>/scroll");
        }

        private void OnEnable()
        {
            foreach (var a in slotActions) a?.Enable();
            useAction?.Enable();
            scrollAction?.Enable();
            SelectSlot(0);
        }

        private void OnDisable()
        {
            foreach (var a in slotActions) a?.Disable();
            useAction?.Disable();
            scrollAction?.Disable();
        }

        private void OnDestroy()
        {
            foreach (var a in slotActions) a?.Dispose();
            useAction?.Dispose();
            scrollAction?.Dispose();
        }

        public void SelectSlot(int idx)
        {
            idx = (idx % 4 + 4) % 4;
            CurrentItem = (HeldItemType)idx;
            for (int i = 0; i < viewmodels.Length; i++)
                if (viewmodels[i] != null) viewmodels[i].SetActive(i == idx);

            for (int i = 0; i < slotBgs.Length; i++)
                if (slotBgs[i] != null)
                    slotBgs[i].color = i == idx ? Palette.AccentGold : Palette.WithAlpha(Palette.PanelDark, 0.88f);

            if (heldItemLabel != null)
            {
                heldItemLabel.text = CurrentItem switch
                {
                    HeldItemType.Phone => "PHONE  [LMB: CALL PETER]",
                    HeldItemType.BoardingPass => "BOARDING PASS  [LMB: WAVE AT GATE]",
                    HeldItemType.FreePita => "FREE PITA  [LMB: THROW TO LURE PETER]",
                    HeldItemType.TwoZilla => "2 ZILLA  [LMB: FLEX CASH]",
                    _ => ""
                };
            }
        }

        private void Update()
        {
            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning) return;

            for (int i = 0; i < 4; i++)
                if (slotActions[i].WasPressedThisFrame()) SelectSlot(i);

            float scroll = scrollAction.ReadValue<Vector2>().y;
            if (scroll > 0.2f) SelectSlot((int)CurrentItem - 1);
            else if (scroll < -0.2f) SelectSlot((int)CurrentItem + 1);

            if (useAction.WasPressedThisFrame())
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    FindAnyObjectByType<FPPlayerController>()?.SetCursorLocked(true);
                    return;
                }
                UseCurrentItem();
            }

            if (useAnimTimer > 0f)
            {
                useAnimTimer -= Time.deltaTime;
                int cur = (int)CurrentItem;
                if (cur < viewmodels.Length && viewmodels[cur] != null)
                {
                    float kick = Mathf.Sin(Mathf.Clamp01(useAnimTimer / 0.18f) * Mathf.PI) * 0.14f;
                    viewmodels[cur].transform.localRotation = Quaternion.Euler(-kick * 130f, 0f, 0f);
                }
            }
        }

        private void UseCurrentItem()
        {
            useAnimTimer = 0.18f;
            var dir = FrankfurtDirector.Instance;
            if (dir == null) return;

            switch (CurrentItem)
            {
                case HeldItemType.Phone:
                    if (peter != null)
                    {
                        float d = Vector3.Distance(transform.position, peter.transform.position);
                        if (d < 28f)
                        {
                            peter.CallBack();
                            AirportAudio.Instance?.PlayPickup();
                            dir.ShowChat("YOU", "PETER!! GET BACK TO GATE B42!", Palette.PropTealLight);
                        }
                        else
                        {
                            AirportAudio.Instance?.PlayDoorLocked();
                            dir.ShowChat("PETER", "which gate to go to?? (too far — find him!)", Palette.HazardRed);
                        }
                    }
                    break;

                case HeldItemType.FreePita:
                    ThrowPita();
                    break;

                case HeldItemType.BoardingPass:
                    dir.TryBoardAtGate();
                    break;

                case HeldItemType.TwoZilla:
                    dir.ShowChat("YOU", "do you want 2 zilla bro??", Palette.AccentGold);
                    break;
            }
        }

        private void ThrowPita()
        {
            if (playerCamera == null) return;
            var pita = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pita.name = "ThrownFreePita";
            Destroy(pita.GetComponent<Collider>());
            Vector3 origin = pitaSpawnPoint != null ? pitaSpawnPoint.position : playerCamera.transform.position + playerCamera.transform.forward * 0.9f;
            pita.transform.position = origin;
            pita.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
            if (pitaMaterial != null) pita.GetComponent<Renderer>().sharedMaterial = pitaMaterial;
            var tp = pita.AddComponent<ThrownPita>();
            tp.velocity = playerCamera.transform.forward * 13.5f + Vector3.up * 4.2f;
            AirportAudio.Instance?.PlayCanClink();
        }
    }
}
