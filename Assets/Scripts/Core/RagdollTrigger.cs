using System.Collections.Generic;
using UnityEngine;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Full ragdoll physics for Giza hustlers & NPCs!
    /// Automatically uses REAL jointed bone ragdolls (Hips/Chest/Head/Arms/Legs with
    /// CharacterJoint limits + CapsuleColliders) on rigged Quaternius humanoid models,
    /// and falls back cleanly to multi-part physics on simpler props/meshes.
    /// </summary>
    public class RagdollTrigger : MonoBehaviour
    {
        public bool IsRagdolled { get; private set; }

        private struct PartState
        {
            public Transform tr;
            public Vector3 localPos;
            public Quaternion localRot;
            public Rigidbody rb;
            public Collider col;
            public Joint joint;
            public bool hadCollider;
        }

        private readonly List<PartState> parts = new();
        private bool isSkeletalRig;
        private Transform hipsBone;
        private Vector3 startWorldPos;
        private Quaternion startWorldRot;
        private float recoverTimer;
        private MonoBehaviour aiScript;
        private Animation legacyAnim;
        private Animator animator;
        private CharacterController charCtrl;

        private static readonly string[] RagdollBoneNames =
        {
            "Hips", "Chest", "Head",
            "UpperArm.L", "LowerArm.L", "UpperArm.R", "LowerArm.R",
            "UpperLeg.L", "LowerLeg.L", "UpperLeg.R", "LowerLeg.R"
        };

        private static readonly Dictionary<string, string> BoneParents = new()
        {
            { "Chest", "Hips" },
            { "Head", "Chest" },
            { "UpperArm.L", "Chest" },
            { "LowerArm.L", "UpperArm.L" },
            { "UpperArm.R", "Chest" },
            { "LowerArm.R", "UpperArm.R" },
            { "UpperLeg.L", "Hips" },
            { "LowerLeg.L", "UpperLeg.L" },
            { "UpperLeg.R", "Hips" },
            { "LowerLeg.R", "UpperLeg.R" },
        };

        private void Awake()
        {
            startWorldPos = transform.position;
            startWorldRot = transform.rotation;
            aiScript = GetComponent<CairoHustlerAI>();
            legacyAnim = GetComponentInChildren<Animation>();
            animator = GetComponentInChildren<Animator>();
            charCtrl = GetComponent<CharacterController>();

            // Prefer real skeletal bone ragdoll if Quaternius rig exists
            var boneMap = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (!boneMap.ContainsKey(t.name))
                    boneMap[t.name] = t;
            }

            if (boneMap.TryGetValue("Hips", out var hips) && boneMap.ContainsKey("Chest") && boneMap.ContainsKey("Head"))
            {
                isSkeletalRig = true;
                hipsBone = hips;
                foreach (var bname in RagdollBoneNames)
                {
                    if (!boneMap.TryGetValue(bname, out var bt)) continue;
                    var col = bt.GetComponent<Collider>();
                    parts.Add(new PartState
                    {
                        tr = bt,
                        localPos = bt.localPosition,
                        localRot = bt.localRotation,
                        col = col,
                        hadCollider = col != null
                    });
                }
            }
            else
            {
                // Multi-part fallback for non-rigged props
                foreach (Transform child in transform)
                {
                    if (child.GetComponent<Renderer>() == null) continue;
                    var col = child.GetComponent<Collider>();
                    parts.Add(new PartState
                    {
                        tr = child,
                        localPos = child.localPosition,
                        localRot = child.localRotation,
                        col = col,
                        hadCollider = col != null
                    });
                }
            }
        }

        public void LaunchRagdoll(Vector3 impulse, float recoverSeconds = 6.5f)
        {
            if (IsRagdolled) return;
            IsRagdolled = true;
            recoverTimer = recoverSeconds;

            if (aiScript != null) aiScript.enabled = false;
            if (legacyAnim != null) legacyAnim.enabled = false;
            if (animator != null) animator.enabled = false;
            if (charCtrl != null) charCtrl.enabled = false;
            AirportAudio.Instance?.PlayBonk();

            if (isSkeletalRig)
                LaunchSkeletal(impulse);
            else
                LaunchFallback(impulse);
        }

        private void LaunchSkeletal(Vector3 impulse)
        {
            var rbByName = new Dictionary<string, Rigidbody>();

            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null) continue;

                // Keep every bone slightly clear of floor with scaled colliders
                if (ps.col == null)
                {
                    var cc = ps.tr.gameObject.AddComponent<CapsuleCollider>();
                    string n = ps.tr.name;
                    float scaleFactor = Mathf.Max(0.01f, ps.tr.lossyScale.y);
                    if (n == "Hips") { cc.radius = 0.19f / scaleFactor; cc.height = 0.30f / scaleFactor; cc.direction = 1; }
                    else if (n == "Chest") { cc.radius = 0.21f / scaleFactor; cc.height = 0.42f / scaleFactor; cc.direction = 1; }
                    else if (n == "Head") { cc.radius = 0.18f / scaleFactor; cc.height = 0.34f / scaleFactor; cc.direction = 1; }
                    else { cc.radius = 0.085f / scaleFactor; cc.height = 0.34f / scaleFactor; cc.direction = 1; }
                    cc.center = new Vector3(0f, 0.08f / scaleFactor, 0f);
                    ps.col = cc;
                }
                ps.col.enabled = true;

                var rb = ps.tr.gameObject.GetComponent<Rigidbody>();
                if (rb == null) rb = ps.tr.gameObject.AddComponent<Rigidbody>();
                rb.mass = ps.tr.name == "Hips" ? 18f : (ps.tr.name == "Chest" ? 16f : (ps.tr.name == "Head" ? 6f : 3.5f));
                rb.linearDamping = 0.25f;
                rb.angularDamping = 0.55f;
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                ps.rb = rb;
                rbByName[ps.tr.name] = rb;
                parts[i] = ps;
            }

            // Connect limbs with CharacterJoints so the body flops realistically instead of exploding apart!
            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null || ps.rb == null) continue;
                if (!BoneParents.TryGetValue(ps.tr.name, out var parentName)) continue;
                if (!rbByName.TryGetValue(parentName, out var parentRb)) continue;

                var j = ps.tr.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = parentRb;
                j.enableProjection = true;
                j.projectionDistance = 0.08f;
                bool isKneeOrElbow = ps.tr.name.Contains("Lower");
                j.lowTwistLimit = new SoftJointLimit { limit = isKneeOrElbow ? -5f : -45f };
                j.highTwistLimit = new SoftJointLimit { limit = isKneeOrElbow ? 105f : 55f };
                j.swing1Limit = new SoftJointLimit { limit = isKneeOrElbow ? 18f : 65f };
                j.swing2Limit = new SoftJointLimit { limit = isKneeOrElbow ? 18f : 45f };
                ps.joint = j;
                parts[i] = ps;
            }

            // Launch whole ragdoll cleanly via velocity change on core bones
            Vector3 upPop = Vector3.up * Mathf.Clamp(impulse.magnitude * 0.45f, 4.5f, 9.5f);
            Vector3 launchVel = impulse.normalized * Mathf.Clamp(impulse.magnitude * 0.9f, 7f, 18f) + upPop;
            foreach (var kv in rbByName)
            {
                float mult = kv.Key == "Chest" ? 1.15f : (kv.Key == "Head" ? 1.25f : 0.9f);
                kv.Value.linearVelocity = launchVel * mult;
                kv.Value.angularVelocity = Random.insideUnitSphere * 6.5f;
            }
        }

        private void LaunchFallback(Vector3 impulse)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null) continue;
                if (ps.col == null)
                    ps.col = ps.tr.gameObject.AddComponent<BoxCollider>();
                ps.col.enabled = true;

                var rb = ps.tr.gameObject.GetComponent<Rigidbody>();
                if (rb == null) rb = ps.tr.gameObject.AddComponent<Rigidbody>();
                rb.mass = 1.6f;
                rb.linearDamping = 0.25f;
                rb.angularDamping = 0.2f;
                rb.isKinematic = false;
                rb.useGravity = true;

                Vector3 jitter = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2.2f, 5.0f), Random.Range(-2.5f, 2.5f));
                rb.linearVelocity = Vector3.zero;
                rb.AddForce(impulse + jitter, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 12f, ForceMode.Impulse);
                ps.rb = rb;
                parts[i] = ps;
            }
        }

        private void Restore()
        {
            IsRagdolled = false;

            // Remove joints FIRST so connected Rigidbodies tear down cleanly
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].joint != null)
                {
                    Destroy(parts[i].joint);
                    var ps = parts[i]; ps.joint = null; parts[i] = ps;
                }
            }
            for (int i = 0; i < parts.Count; i++)
            {
                var ps = parts[i];
                if (ps.tr == null) continue;
                if (ps.rb != null)
                {
                    ps.rb.isKinematic = true;
                    Destroy(ps.rb);
                    ps.rb = null;
                }
                if (ps.col != null && !ps.hadCollider)
                {
                    Destroy(ps.col);
                    ps.col = null;
                }
                ps.tr.localPosition = ps.localPos;
                ps.tr.localRotation = ps.localRot;
                parts[i] = ps;
            }

            transform.position = startWorldPos;
            transform.rotation = startWorldRot;
            if (charCtrl != null) charCtrl.enabled = true;
            if (legacyAnim != null) { legacyAnim.enabled = true; legacyAnim.Play(); }
            if (animator != null) animator.enabled = true;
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
