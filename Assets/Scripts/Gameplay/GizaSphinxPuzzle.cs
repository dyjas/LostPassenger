using UnityEngine;
using UnityEngine.InputSystem;

namespace LostPassenger.FP
{
    /// <summary>
    /// Resident Evil-style 3-Rune Pedestal hidden beside the Mini Sphinx!
    /// Players must match the exact randomized 3-symbol order revealed on 3 tablets
    /// (Hotel Lobby, Camel Stables, Pyramid East Pillar) to unlock the Sphinx Medallion!
    /// </summary>
    public class GizaSphinxPuzzle : MonoBehaviour
    {
        public Renderer statusGlow;
        public Material solvedMat;
        public float interactRadius = 5.0f;
        public bool IsSolved { get; private set; }

        private InputAction eKey;
        private void Awake() => eKey = new InputAction("GizaSphinx", InputActionType.Button, "<Keyboard>/e");
        private void OnEnable() => eKey?.Enable();
        private void OnDisable() => eKey?.Disable();
        private void OnDestroy() => eKey?.Dispose();

        public void MarkSolved()
        {
            IsSolved = true;
            if (statusGlow != null && solvedMat != null) statusGlow.sharedMaterial = solvedMat;
        }

        private void Update()
        {
            if (IsSolved) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning || dir.IsModalOpen || dir.player == null) return;
            if (Vector3.Distance(dir.player.transform.position, transform.position) <= interactRadius && eKey.WasPressedThisFrame() && dir.TryConsumeInteract())
            {
                AirportAudio.Instance?.PlayFlashlight();
                dir.OpenSphinxModal(this);
            }
        }
    }
}
