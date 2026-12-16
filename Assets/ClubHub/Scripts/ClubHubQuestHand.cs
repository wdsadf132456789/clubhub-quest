#if UNITY_ANDROID
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace ClubHub
{
    internal sealed class ClubHubQuestHand
    {
        static readonly string[] Names =
        {
            "ThumbProximal", "ThumbIntermediate", "ThumbDistal",
            "IndexProximal", "IndexIntermediate", "IndexDistal",
            "MiddleProximal", "MiddleIntermediate", "MiddleDistal",
            "RingProximal", "RingIntermediate", "RingDistal",
            "LittleProximal", "LittleIntermediate", "LittleDistal"
        };
        static readonly XRHandJointID[] Joints =
        {
            XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal,
            XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal,
            XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal,
            XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal,
            XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal
        };
        static readonly XRHandJointID[] Tips =
        {
            XRHandJointID.ThumbTip, XRHandJointID.IndexTip, XRHandJointID.MiddleTip,
            XRHandJointID.RingTip, XRHandJointID.LittleTip
        };
        static readonly List<XRHandSubsystem> Subsystems = new();

        readonly Transform grip, model, wrist;
        readonly Transform[] bones = new Transform[Names.Length];
        readonly Quaternion[] rest = new Quaternion[Names.Length];
        readonly Vector3[] axes = new Vector3[Names.Length];
        readonly bool left;
        bool pinched;
        internal Vector3 PinchPoint { get; private set; }

        internal ClubHubQuestHand(Transform grip, GameObject prefab, bool left)
        {
            this.grip = grip;
            this.left = left;
            model = Object.Instantiate(prefab, grip, false).transform;
            var transforms = model.GetComponentsInChildren<Transform>(true);
            string suffix = left ? "_L" : "_R";
            wrist = transforms.FirstOrDefault(bone => bone.name == "Wrist" + suffix);
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = transforms.FirstOrDefault(bone => bone.name == Names[i] + suffix);
                if (bones[i]) rest[i] = bones[i].localRotation;
            }
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                if (i % 3 != 2 && bones[i + 1])
                    axes[i] = bones[i].InverseTransformPoint(bones[i + 1].position).normalized;
                else if (i % 3 == 2 && bones[i - 1])
                    axes[i] = bones[i].InverseTransformDirection(bones[i].position - bones[i - 1].position).normalized;
            }
        }

        internal void CurlAround(Rigidbody target)
        {
            if (!target || !model.gameObject.activeSelf || !wrist) return;
            for (int i = 0; i < bones.Length; i++)
            {
                var bone = bones[i];
                if (!bone || axes[i] == Vector3.zero) continue;
                Vector3 direction = bone.TransformDirection(axes[i]);
                Vector3 towardObject = target.worldCenterOfMass - bone.position;
                Vector3 bend = Vector3.ProjectOnPlane(towardObject, direction);
                if (bend.sqrMagnitude < .000001f) continue;
                Vector3 axis = Vector3.Cross(direction, bend).normalized;
                float angle = Mathf.Min(Vector3.Angle(direction, towardObject),
                    (i < 3 ? 15f : 34f) * (i % 3 == 0 ? 1f : .8f));
                bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
            }
        }

        internal static XRHandSubsystem FindRunningSubsystem()
        {
            SubsystemManager.GetSubsystems(Subsystems);
            return Subsystems.Find(subsystem => subsystem.running);
        }

        internal bool UpdatePose(XRHandSubsystem subsystem, bool controllerTracked, out bool pinch)
        {
            pinch = false;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) bones[i].localRotation = rest[i];
            var hand = subsystem == null ? default : left ? subsystem.leftHand : subsystem.rightHand;
            Pose wristPose = default;
            bool tracked = hand.isTracked && hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out wristPose);
            model.gameObject.SetActive(tracked || controllerTracked);
            if (!tracked)
            {
                model.localPosition = Vector3.back * .06f;
                if (wrist) model.position += model.position - wrist.position;
                pinched = false;
                return false;
            }

            grip.SetLocalPositionAndRotation(wristPose.position, wristPose.rotation);
            model.localPosition = Vector3.zero;
            if (wrist) model.position += grip.position - wrist.position;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i] || axes[i] == Vector3.zero) continue;
                var next = i % 3 == 2 ? Tips[i / 3] : Joints[i + 1];
                if (!hand.GetJoint(Joints[i]).TryGetPose(out var start) ||
                    !hand.GetJoint(next).TryGetPose(out var end)) continue;
                Vector3 desired = grip.parent.TransformVector(end.position - start.position);
                if (desired.sqrMagnitude > .000001f)
                    bones[i].rotation = Quaternion.FromToRotation(bones[i].TransformDirection(axes[i]), desired) *
                        bones[i].rotation;
            }
            if (hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) &&
                hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index))
            {
                pinched = Vector3.Distance(thumb.position, index.position) < (pinched ? .042f : .026f);
                PinchPoint = grip.parent.TransformPoint((thumb.position + index.position) * .5f);
            }
            else pinched = false;
            pinch = pinched;
            return true;
        }
    }
}
#endif
