using UnityEngine;

namespace LostPassenger.FP
{
    public enum PeterState
    {
        Following,
        SneakingToToilet,
        SneakingToDutyFree,
        LuredByPita,
        AtGate
    }

    /// <summary>
    /// Clueless autonomous AI Peter Rubclub!
    /// Follows you through Frankfurt Terminal — unless he sneaks off to pee or raid Duty Free!
    /// Call him back with Phone ping (Left Click with Phone) or lure him with a thrown Free Pita!
    /// </summary>
    public class PeterFollower : MonoBehaviour
    {
        public Transform player;
        public Transform toiletTarget;
        public Transform dutyFreeTarget;
        public Transform gateTarget;

        [Header("Rig Parts")]
        public Transform torsoPivot;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;

        public PeterState State { get; private set; } = PeterState.Following;

        private Vector3 lurePos;
        private float mischiefTimer = 9f;
        private float gaitPhase;
        private bool gateReached;

        public void ResetForRun(Vector3 startPos)
        {
            transform.position = startPos;
            State = PeterState.Following;
            mischiefTimer = 8.5f;
            gateReached = false;
        }

        public void CallBack()
        {
            if (State == PeterState.AtGate) return;
            State = PeterState.Following;
            mischiefTimer = Random.Range(9f, 15f);
            FrankfurtDirector.Instance?.ShowChat("PETER", "oh my bad bro coming!!", Core.Palette.PropTealLight);
        }

        public void LureTo(Vector3 pos)
        {
            if (State == PeterState.AtGate) return;
            lurePos = new Vector3(pos.x, 0.02f, pos.z);
            State = PeterState.LuredByPita;
        }

        private void Update()
        {
            var dir = FrankfurtDirector.Instance;
            if (dir == null || !dir.IsRunning || player == null)
            {
                Animate(0f);
                return;
            }

            if (!gateReached && gateTarget != null && Vector3.Distance(transform.position, gateTarget.position) < 4.5f && Vector3.Distance(player.position, gateTarget.position) < 8f)
            {
                State = PeterState.AtGate;
                gateReached = true;
            }

            if (State == PeterState.Following)
            {
                mischiefTimer -= Time.deltaTime;
                if (mischiefTimer <= 0f)
                {
                    mischiefTimer = Random.Range(12f, 17f);
                    bool nearToilet = toiletTarget != null && Vector3.Distance(transform.position, toiletTarget.position) < 28f;
                    bool nearDuty = dutyFreeTarget != null && Vector3.Distance(transform.position, dutyFreeTarget.position) < 28f;
                    if (nearToilet && (!nearDuty || Random.value < 0.55f))
                    {
                        State = PeterState.SneakingToToilet;
                        dir.ShowChat("PETER", "brb bro I REALLY gotta pee...", Core.Palette.HazardOrange);
                    }
                    else if (nearDuty)
                    {
                        State = PeterState.SneakingToDutyFree;
                        dir.ShowChat("PETER", "ooo duty free! 2 bottles per passport!", Core.Palette.AccentGold);
                    }
                }
            }

            Vector3 targetPos = transform.position;
            float speed = 0f;

            switch (State)
            {
                case PeterState.Following:
                    targetPos = player.position - player.forward * 2.4f;
                    float dist = Vector3.Distance(Flat(transform.position), Flat(targetPos));
                    speed = dist > 9f ? 7.8f : (dist > 4.5f ? 6.6f : (dist > 1.8f ? 5.2f : (dist > 0.9f ? 3.2f : 0f)));
                    break;

                case PeterState.SneakingToToilet:
                    if (toiletTarget != null)
                    {
                        targetPos = toiletTarget.position;
                        speed = Vector3.Distance(Flat(transform.position), Flat(targetPos)) > 1.2f ? 4.8f : 0f;
                    }
                    break;

                case PeterState.SneakingToDutyFree:
                    if (dutyFreeTarget != null)
                    {
                        targetPos = dutyFreeTarget.position;
                        speed = Vector3.Distance(Flat(transform.position), Flat(targetPos)) > 1.5f ? 4.5f : 0f;
                    }
                    break;

                case PeterState.LuredByPita:
                    targetPos = lurePos;
                    if (Vector3.Distance(Flat(transform.position), Flat(lurePos)) < 1.1f)
                    {
                        State = PeterState.Following;
                        mischiefTimer = 11f;
                    }
                    else
                    {
                        speed = 6.9f;
                    }
                    break;

                case PeterState.AtGate:
                    targetPos = gateTarget.position;
                    speed = 0f;
                    break;
            }

            if (speed > 0.05f)
            {
                Vector3 delta = Flat(targetPos) - Flat(transform.position);
                if (delta.sqrMagnitude > 0.04f)
                {
                    Vector3 step = delta.normalized * (speed * Time.deltaTime);
                    transform.position += step;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 8f);
                }
            }
            var pp = transform.position; pp.y = 0.02f; transform.position = pp;
            Animate(speed);
        }

        private void Animate(float speed)
        {
            float norm = Mathf.Clamp01(speed / 5f);
            if (norm > 0.05f) gaitPhase += Time.deltaTime * 13f * norm;
            float swing = Mathf.Sin(gaitPhase) * 38f * norm;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 8f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, -8f);
            if (torsoPivot != null)
                torsoPivot.localRotation = Quaternion.Euler(8f * norm, 0f, Mathf.Sin(gaitPhase * 0.5f) * 5f * norm);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
