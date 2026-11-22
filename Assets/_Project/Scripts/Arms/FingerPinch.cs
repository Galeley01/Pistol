using UnityEngine;

namespace Pistol.Arms
{
    // Fits two fingertip pads on the rig after applying the tracked pose.
    internal sealed class FingerPinch
    {
        const int Thumb = 0;
        const int Distal = 2;
        static readonly float[] FingerMin = { -15f, 0f, -5f };
        static readonly float[] FingerMax = { 110f, 120f, 100f };
        static readonly float[] ThumbMin = { -180f, -10f, -15f };
        static readonly float[] ThumbMax = { 180f, 90f, 100f };
        static readonly float[] FingerTravel = { 65f, 65f, 50f };
        static readonly float[] ThumbTravel = { 85f, 65f, 55f };

        readonly Transform[][] chains;
        readonly Vector3[] localPads;
        readonly Quaternion[,] original = new Quaternion[2, 3];
        readonly Quaternion[,] best = new Quaternion[2, 3];
        readonly float flexSign;
        readonly float toleranceSquared;

        public FingerPinch(Transform[][] chains, Transform wrist, Vector3 pinky, Vector3 back, float flexSign)
        {
            this.chains = chains;
            this.flexSign = flexSign;
            float tolerance = 0.012f * Vector3.Distance(wrist.position, chains[2][0].position);
            toleranceSquared = tolerance * tolerance;
            localPads = new Vector3[chains.Length];
            for (int f = 0; f < chains.Length; f++)
            {
                var distal = chains[f][Distal];
                Vector3 tip = chains[f][Distal + 1].position;
                Vector3 segment = tip - distal.position;
                Vector3 forward = segment.normalized;
                Vector3 palmward = f == Thumb
                    ? Vector3.ProjectOnPlane(pinky - back, forward).normalized
                    : (flexSign * Vector3.Cross(pinky, forward)).normalized;
                // Locate the pad slightly inward and proximal to the rig's tip marker.
                localPads[f] = distal.InverseTransformPoint(tip - 0.18f * segment + 0.24f * segment.magnitude * palmward);
            }
        }

        public Vector3 Pad(int finger) => chains[finger][Distal].TransformPoint(localPads[finger]);

        public void Apply(int finger, float weight, Vector3 pinky, Vector3 back, Vector3 forward)
        {
            var thumb = chains[Thumb];
            var other = chains[finger];
            CopyPose(original, thumb, other);
            CopyPose(best, thumb, other);
            float closest = (Pad(Thumb) - Pad(finger)).sqrMagnitude;

            for (int pass = 0; pass < 12 && closest > toleranceSquared; pass++)
            {
                Vector3 target = Vector3.Lerp(Pad(Thumb), Pad(finger), 0.55f);
                Fit(Thumb, target, 0, pinky, back, forward);
                Fit(finger, target, 1, pinky, back, forward);
                float gap = (Pad(Thumb) - Pad(finger)).sqrMagnitude;
                if (gap < closest)
                {
                    closest = gap;
                    CopyPose(best, thumb, other);
                }
            }

            for (int j = 0; j < 3; j++)
            {
                thumb[j].localRotation = Quaternion.Slerp(original[0, j], best[0, j], weight);
                other[j].localRotation = Quaternion.Slerp(original[1, j], best[1, j], weight);
            }
        }

        static void CopyPose(Quaternion[,] destination, Transform[] thumb, Transform[] other)
        {
            for (int j = 0; j < 3; j++)
            {
                destination[0, j] = thumb[j].localRotation;
                destination[1, j] = other[j].localRotation;
            }
        }

        void Fit(int finger, Vector3 target, int chainIndex, Vector3 pinky, Vector3 back, Vector3 forward)
        {
            var chain = chains[finger];
            bool thumb = finger == Thumb;
            var min = thumb ? ThumbMin : FingerMin;
            var max = thumb ? ThumbMax : FingerMax;
            var travel = thumb ? ThumbTravel : FingerTravel;
            for (int j = Distal; j >= 0; j--)
            {
                Transform joint = chain[j];
                Vector3 toPad = Pad(finger) - joint.position;
                Vector3 toTarget = target - joint.position;
                if (toPad.sqrMagnitude < 1e-10f || toTarget.sqrMagnitude < 1e-10f) continue;

                if (j > 0)
                {
                    Vector3 parent = (joint.position - chain[j - 1].position).normalized;
                    Vector3 next = chain[j + 1].position - joint.position;
                    Vector3 hinge = thumb
                        ? Vector3.Cross(parent, pinky - back).normalized
                        : flexSign * Vector3.ProjectOnPlane(pinky, parent).normalized;
                    float bend = Vector3.SignedAngle(parent, Vector3.ProjectOnPlane(next, hinge), hinge);
                    float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(toPad, hinge),
                                                     Vector3.ProjectOnPlane(toTarget, hinge), hinge);
                    joint.rotation = Quaternion.AngleAxis(Mathf.Clamp(bend + turn, min[j], max[j]) - bend, hinge) * joint.rotation;
                }
                else
                {
                    Quaternion turn = Quaternion.FromToRotation(toPad, toTarget);
                    joint.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, 35f) * joint.rotation;
                    if (!thumb)
                    {
                        Vector3 next = chain[1].position - joint.position;
                        float bend = Mathf.Atan2(-Vector3.Dot(next, back), Vector3.Dot(next, forward)) * Mathf.Rad2Deg;
                        joint.rotation = Quaternion.AngleAxis(Mathf.Clamp(bend, min[0], max[0]) - bend, flexSign * pinky) * joint.rotation;
                    }
                }
                joint.localRotation = Quaternion.RotateTowards(original[chainIndex, j], joint.localRotation, travel[j]);
            }
        }
    }
}
