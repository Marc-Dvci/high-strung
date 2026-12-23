using System;
using System.Collections.Generic;
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevices = UnityEngine.XR.InputDevices;

namespace HighStrung.App
{
    /// <summary>
    /// One pointer for every way of pointing: either controller, either hand, or the mouse in the editor. The game only ever asks
    /// where it points and whether it is pressed, so whatever works with one works with all.
    /// </summary>
    public sealed class Pointer : MonoBehaviour
    {
        const float PressAt = 0.55f, ReleaseAt = 0.35f, PinchAt = 0.8f, LetGoAt = 0.68f;

        /// <summary>When set, points instead of the player: used by the tests.</summary>
        public static Func<(bool valid, Ray ray, bool held)> Script;

        public Camera Eye;
        public Transform Space;

        public bool Valid { get; private set; }
        public Ray Ray { get; private set; }
        public bool Held { get; private set; }
        public bool Down { get; private set; }
        public bool Up { get; private set; }
        public string Source { get; private set; } = "none";

        /// <summary>The ray starts at the player's own eye, as with the mouse of the PICO emulator, so drawing it would only hide things.</summary>
        public bool FromEye => Valid && Vector3.Distance(Ray.origin, Eye.transform.position) < 0.1f;

        readonly Hand[] hands = { new Hand(XRNode.RightHand, HandType.HandRight), new Hand(XRNode.LeftHand, HandType.HandLeft) };
        int active;

        sealed class Hand
        {
            public readonly XRNode Node;
            public readonly HandType Type;
            public bool Valid, Held;
            public Pose Pose;
            public string Source;

            public Hand(XRNode node, HandType type)
            {
                Node = node;
                Type = type;
            }
        }

        void Update()
        {
            bool was = Held;
            if (Script != null)
            {
                (Valid, Ray, Held) = Script();
                Source = "script";
            }
            else ReadPlayer();
            Down = Held && !was;
            Up = was && !Held;
        }

        void ReadPlayer()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            ReadMouse();
#else
            // A headset tracks controllers or hands, never both, so the hands are only asked for when there is no controller.
            bool holding = false;
            foreach (var h in hands) holding |= ReadController(h);
            if (!holding)
            {
                var left = LeftEye();
                foreach (var h in hands) ReadHand(h, left);
            }
            // Whoever presses takes over; otherwise the one last used keeps the pointer for as long as it is there.
            for (int i = 0; i < hands.Length; i++)
                if (hands[i].Held && !hands[active].Held) active = i;
            if (!hands[active].Valid)
                for (int i = 0; i < hands.Length; i++)
                    if (hands[i].Valid) active = i;
            var hand = hands[active];
            Valid = hand.Valid;
            Held = hand.Valid && hand.Held;
            Source = hand.Source;
            if (Valid) Ray = new Ray(Space.TransformPoint(hand.Pose.position), Space.rotation * hand.Pose.rotation * Vector3.forward);
#endif
        }

        void ReadMouse()
        {
            var mouse = Mouse.current;
            Valid = mouse != null && Eye != null;
            Source = "mouse";
            Held = Valid && mouse.leftButton.isPressed;
            if (Valid) Ray = Eye.ScreenPointToRay(mouse.position.ReadValue());
        }

        /// <summary>A short buzz in the hand that points, when it holds a controller.</summary>
        public void Buzz(float strength, float seconds)
        {
            if (Source != "controller") return;
            var device = InputDevices.GetDeviceAtXRNode(hands[active].Node);
            if (device.isValid) device.SendHapticImpulse(0, Mathf.Clamp01(strength), seconds);
        }

        /// <summary>Where the left eye is, in the tracking space.</summary>
        static Vector3 LeftEye()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.leftEyePosition, out var eye) ? eye : Vector3.zero;
        }

        static bool ReadController(Hand h)
        {
            var device = InputDevices.GetDeviceAtXRNode(h.Node);
            h.Source = "controller";
            h.Valid = device.isValid
                && (!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) || tracked)
                && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out h.Pose.position)
                && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out h.Pose.rotation);
            float pull = 0;
            if (h.Valid)
            {
                device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out pull);
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool button) && button) pull = 1;
                if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary) && primary) pull = 1;
            }
            h.Held = h.Valid && pull > (h.Held ? ReleaseAt : PressAt);
            return h.Valid;
        }

        static void ReadHand(Hand h, Vector3 leftEye)
        {
            var aim = new HandAimState();
            if (!PXR_HandTracking.GetAimState(h.Type, ref aim) || (aim.aimStatus & (HandAimStatus.AimRayValid | HandAimStatus.AimComputed)) == 0) return;
            var from = aim.aimRayPose.Position.ToVector3();
            var turn = aim.aimRayPose.Orientation.ToQuat();
            if ((aim.aimStatus & HandAimStatus.AimRayValid) == 0)
            {
                // Look and pinch: there is no ray from the hand, only a point on the line of sight. The PICO emulator works like this,
                // and what its window shows is the left eye's view.
                var sight = from - leftEye;
                if (leftEye == Vector3.zero || sight.sqrMagnitude < 0.01f) return;
                from = leftEye;
                turn = Quaternion.LookRotation(sight);
            }
            h.Valid = true;
            h.Source = "hand";
            h.Held = aim.touchStrengthRay > (h.Held ? LetGoAt : PinchAt);
            h.Pose = new Pose(from, turn);
        }

        /// <summary>One line for the log: what every hand reports.</summary>
        public string Describe()
        {
            var parts = new List<string>();
            foreach (var h in hands) parts.Add($"{h.Node}={(h.Valid ? h.Source : "none")}{(h.Held ? " pressed" : "")} at {h.Pose.position:0.00}");
            return string.Join(", ", parts);
        }
    }
}
