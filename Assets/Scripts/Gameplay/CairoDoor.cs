using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Simple tactile sliding/swinging door for the Giza Hotel in Level 3.
    /// Zero dependency on Level 2 directors — press [E] close by to open/close!
    /// </summary>
    public class CairoDoor : MonoBehaviour
    {
        public string doorLabel = "HOTEL DOOR";
        public Transform movingLeaf;
        public Vector3 openOffset = new Vector3(2.4f, 0f, 0f);
        public float slideSpeed = 5.5f;
        public float interactRadius = 4.2f;
        public bool isOpen;

        private Vector3 closedPos;
        private Vector3 openPos;
        private InputAction eKey;

        private void Awake()
        {
            if (movingLeaf != null)
            {
                closedPos = movingLeaf.localPosition;
                openPos = closedPos + openOffset;
            }
            eKey = new InputAction($"CairoDoor_{name}", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        private void Update()
        {
            var dir = CairoDirector.Instance;
            if (dir != null && dir.IsRunning && !dir.IsModalOpen && dir.player != null)
            {
                float d = Vector3.Distance(dir.player.transform.position, transform.position);
                if (d <= interactRadius && eKey.WasPressedThisFrame())
                {
                    isOpen = !isOpen;
                    AirportAudio.Instance?.PlayDoorOpen();
                    dir.ShowBanner(isOpen ? $"{doorLabel} OPENED" : $"{doorLabel} CLOSED", Core.Palette.PropTealLight);
                }
            }

            if (movingLeaf != null)
            {
                Vector3 tgt = isOpen ? openPos : closedPos;
                movingLeaf.localPosition = Vector3.Lerp(movingLeaf.localPosition, tgt, Time.deltaTime * slideSpeed);
            }
        }
    }
}
