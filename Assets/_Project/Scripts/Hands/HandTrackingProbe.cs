using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace PCTrainer
{
    /// <summary>Стан однієї руки: відстеження, щипок (Pinch), вказівний жест.</summary>
    public struct HandSnapshot
    {
        public bool tracked;
        public bool pinching;
        public bool pointing;
        public float pinchDistance;   // відстань між кінчиками великого та вказівного пальців, м
        public Vector3 indexTip;      // позиція кінчика вказівного пальця (простір XR Origin)
    }

    /// <summary>
    /// Читає позиції суглобів пальців із підсистеми XR Hands і обчислює жести:
    /// щипок (відстань великий–вказівний із гістерезисом) та вказівний жест (евристика за довжиною пальців).
    /// Використовується для діагностики й вкладки «Руки»; саме захоплення виконують інтерактори XRI.
    /// </summary>
    public class HandTrackingProbe : MonoBehaviour
    {
        [SerializeField] float pinchStartDistance = 0.022f;
        [SerializeField] float pinchReleaseDistance = 0.040f;

        public HandSnapshot Left { get; private set; }
        public HandSnapshot Right { get; private set; }
        public bool HasSubsystem => subsystem != null;
        public bool AnyHandTracked => Left.tracked || Right.tracked;

        /// <summary>Рука, ознака щипка.</summary>
        public event Action<Handedness, bool> PinchChanged;

        XRHandSubsystem subsystem;
        float nextLookupTime;

        void Update()
        {
            if (subsystem == null || !subsystem.running)
            {
                subsystem = null;
                if (Time.unscaledTime >= nextLookupTime)
                {
                    nextLookupTime = Time.unscaledTime + 1f;
                    FindSubsystem();
                }
            }

            if (subsystem == null)
            {
                Left = default;
                Right = default;
                return;
            }

            Left = Evaluate(subsystem.leftHand, Left, Handedness.Left);
            Right = Evaluate(subsystem.rightHand, Right, Handedness.Right);
        }

        void FindSubsystem()
        {
            var found = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(found);
            foreach (var s in found)
            {
                if (s.running)
                {
                    subsystem = s;
                    return;
                }
            }
        }

        HandSnapshot Evaluate(XRHand hand, HandSnapshot previous, Handedness side)
        {
            var snapshot = new HandSnapshot { tracked = hand.isTracked };
            if (!snapshot.tracked) return snapshot;

            if (!TryGetPose(hand, XRHandJointID.IndexTip, out Pose indexTip) ||
                !TryGetPose(hand, XRHandJointID.ThumbTip, out Pose thumbTip) ||
                !TryGetPose(hand, XRHandJointID.Wrist, out Pose wrist) ||
                !TryGetPose(hand, XRHandJointID.MiddleTip, out Pose middleTip))
                return snapshot;

            snapshot.indexTip = indexTip.position;
            snapshot.pinchDistance = Vector3.Distance(indexTip.position, thumbTip.position);

            // гістерезис: різні пороги входу та виходу, щоб жест не «дрижав»
            snapshot.pinching = previous.pinching
                ? snapshot.pinchDistance < pinchReleaseDistance
                : snapshot.pinchDistance < pinchStartDistance;

            float indexExtension = Vector3.Distance(indexTip.position, wrist.position);
            float middleExtension = Vector3.Distance(middleTip.position, wrist.position);
            snapshot.pointing = !snapshot.pinching && indexExtension > 0.15f && middleExtension < 0.12f;

            if (snapshot.pinching != previous.pinching)
                PinchChanged?.Invoke(side, snapshot.pinching);

            return snapshot;
        }

        static bool TryGetPose(XRHand hand, XRHandJointID id, out Pose pose)
        {
            return hand.GetJoint(id).TryGetPose(out pose);
        }
    }
}
