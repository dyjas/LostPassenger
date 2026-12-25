using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Rock-solid zero-stretch ragdoll physics for Giza hustlers & NPCs!
    /// Drives the ENTIRE rigged character through real PhysX Rigidbody tumbling & bouncing
    /// while posing the skeleton into a limp flailing tumble (guaranteeing ZERO bone/mesh
    /// stretching from disconnected Root/Body/Foot/IK bones on Quaternius GLB rigs),
    /// then stands the character back up cleanly where they landed!
    /// </summary>
    public class RagdollTrigger : MonoBehaviour
    {
        public bool IsRagdolled { get; private set; }

        private struct SavedBone
        {
            public Transform tr;
            public Vector3 localPos;
            public Quaternion localRot;
        }

        private readonly List<SavedBone> savedBones = new();
        private Rigidbody rootRb;
        private CapsuleCollider rootCol;
        private bool hadRootCol;
        private bool hadRootRb;
        private Vector3 startWorldPos;
        private float recoverTimer;
        private MonoBehaviour aiScript;
        private MonoBehaviour poseDriver;
        private Animation legacyAnim;
        private Animator animator;
        private CharacterController charCtrl;

        private void Awake()
        {
            startWorldPos = transform.position;
            aiScript = GetComponent<CairoHustlerAI>();
            poseDriver = GetComponent<NpcPoseDriver>();
            if (poseDriver == null) poseDriver = GetComponentInChildren<NpcPoseDriver>(true);
            legacyAnim = GetComponentInChildren<Animation>();
            animator = GetComponentInChildren<Animator>();
            charCtrl = GetComponent<CharacterController>();

            // Cache initial local pose of key limbs so we can flop them naturally & restore cleanly
            string[] limbNames = { "Hips", "Chest", "Head", "UpperArm.L", "UpperArm.R", "LowerArm.L", "LowerArm.R", "UpperLeg.L", "UpperLeg.R", "LowerLeg.L", "LowerLeg.R" };
            var want = new HashSet<string>(limbNames);
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (want.Contains(t.name))
                    savedBones.Add(new SavedBone { tr = t, localPos = t.localPosition, localRot = t.localRotation });
            }
        }

        public void LaunchRagdoll(Vector3 impulse, float recoverSeconds = 5.5f)
        {
            if (IsRagdolled) return;
            IsRagdolled = true;
            recoverTimer = recoverSeconds;

            if (aiScript != null) aiScript.enabled = false;
            if (poseDriver != null) poseDriver.enabled = false;
            if (legacyAnim != null) legacyAnim.enabled = false;
            if (animator != null) animator.enabled = false;
            if (charCtrl != null) charCtrl.enabled = false;
            AirportAudio.Instance?.PlayBonk();

            // Lift cleanly above road surface so capsule never starts embedded
            transform.position = new Vector3(transform.position.x, Mathf.Max(transform.position.y, startWorldPos.y + 0.18f), transform.position.z);

            // Pose limbs into a natural comedic splayed tumble (100% locked to rig hierarchy -> ZERO stretch!)
            foreach (var sb in savedBones)
            {
                if (sb.tr == null) continue;
                switch (sb.tr.name)
                {
                    case "UpperArm.L": sb.tr.localRotation = sb.localRot * Quaternion.Euler(Random.Range(-60f, -20f), 0f, -45f); break;
                    case "UpperArm.R": sb.tr.localRotation = sb.localRot * Quaternion.Euler(Random.Range(-60f, -20f), 0f, 45f); break;
                    case "LowerArm.L": sb.tr.localRotation = sb.localRot * Quaternion.Euler(-35f, 0f, 0f); break;
                    case "LowerArm.R": sb.tr.localRotation = sb.localRot * Quaternion.Euler(-35f, 0f, 0f); break;
                    case "UpperLeg.L": sb.tr.localRotation = sb.localRot * Quaternion.Euler(-22f, 0f, -14f); break;
                    case "UpperLeg.R": sb.tr.localRotation = sb.localRot * Quaternion.Euler(18f, 0f, 14f); break;
                    case "LowerLeg.L": sb.tr.localRotation = sb.localRot * Quaternion.Euler(35f, 0f, 0f); break;
                    case "LowerLeg.R": sb.tr.localRotation = sb.localRot * Quaternion.Euler(22f, 0f, 0f); break;
                    case "Head": sb.tr.localRotation = sb.localRot * Quaternion.Euler(-18f, Random.Range(-25f, 25f), 0f); break;
                }
            }

            rootCol = GetComponent<CapsuleCollider>();
            hadRootCol = rootCol != null;
            if (rootCol == null)
            {
                rootCol = gameObject.AddComponent<CapsuleCollider>();
                rootCol.radius = 0.34f;
                rootCol.height = 1.72f;
                rootCol.center = new Vector3(0f, 0.88f, 0f);
            }
            rootCol.enabled = true;

            rootRb = GetComponent<Rigidbody>();
            hadRootRb = rootRb != null;
            if (rootRb == null) rootRb = gameObject.AddComponent<Rigidbody>();
            rootRb.mass = 24f;
            rootRb.linearDamping = 0.35f;
            rootRb.angularDamping = 0.65f;
            rootRb.isKinematic = false;
            rootRb.useGravity = true;
            rootRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rootRb.interpolation = RigidbodyInterpolation.Interpolate;

            Vector3 flat = new Vector3(impulse.x, 0f, impulse.z);
            Vector3 dir = flat.sqrMagnitude > 0.01f ? flat.normalized : transform.forward;
            rootRb.linearVelocity = dir * Mathf.Clamp(flat.magnitude * 0.65f, 5.5f, 10.5f) + Vector3.up * Mathf.Clamp(impulse.y * 0.55f, 3.0f, 5.2f);
            // Forward/back flip tumble!
            Vector3 tumbleAxis = Vector3.Cross(Vector3.up, dir);
            rootRb.angularVelocity = tumbleAxis * 6.8f + Vector3.up * Random.Range(-2.5f, 2.5f);
        }

        private void Restore()
        {
            IsRagdolled = false;

            // Stand straight back up where the character actually tumbled to!
            Vector3 landedPos = new Vector3(transform.position.x, startWorldPos.y, transform.position.z);
            Quaternion upright = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            if (rootRb != null)
            {
                rootRb.linearVelocity = Vector3.zero;
                rootRb.angularVelocity = Vector3.zero;
                rootRb.isKinematic = true;
                if (!hadRootRb) Destroy(rootRb);
                rootRb = null;
            }
            if (rootCol != null && !hadRootCol)
            {
                Destroy(rootCol);
                rootCol = null;
            }

            foreach (var sb in savedBones)
            {
                if (sb.tr == null) continue;
                sb.tr.localPosition = sb.localPos;
                sb.tr.localRotation = sb.localRot;
            }

            transform.position = landedPos;
            transform.rotation = upright;

            if (charCtrl != null) charCtrl.enabled = true;
            if (legacyAnim != null) { legacyAnim.enabled = true; legacyAnim.Play(); }
            if (animator != null) animator.enabled = true;
            if (poseDriver != null) poseDriver.enabled = true;
            if (aiScript != null) aiScript.enabled = true;
        }

        private void Update()
        {
            if (!IsRagdolled) return;
            recoverTimer -= Time.deltaTime;
            if (recoverTimer <= 0f) Restore();
        }
    }
}
