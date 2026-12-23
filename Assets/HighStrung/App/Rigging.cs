using System.Collections.Generic;
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace HighStrung.App
{
    /// <summary>The headset camera, set up so that the real room shows behind everything the game draws.</summary>
    public static class Rigging
    {
        public static Camera Build(Transform parent, out Transform space)
        {
            var rig = new GameObject("Headset");
            rig.SetActive(false);
            rig.transform.SetParent(parent, false);
            var offset = new GameObject("Tracking Space").transform;
            offset.SetParent(rig.transform, false);
            var eye = new GameObject("Eye") { tag = "MainCamera" };
            eye.transform.SetParent(offset, false);
            eye.transform.localPosition = new Vector3(0, 1.6f, 0);
            var camera = eye.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 40;
            camera.allowHDR = false;
            eye.AddComponent<AudioListener>();
            // A little of a living room around every sound.
            var walls = eye.AddComponent<AudioReverbFilter>();
            walls.reverbPreset = AudioReverbPreset.Livingroom;
            walls.reverbPreset = AudioReverbPreset.User;
            walls.dryLevel = 0;
            walls.room = -900;
            walls.reverbLevel = -900;
            walls.decayTime = 0.7f;
            var driver = eye.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: "<XRHMD>/centerEyePosition"));
            driver.rotationInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: "<XRHMD>/centerEyeRotation"));
            driver.trackingStateInput = new UnityEngine.InputSystem.InputActionProperty(new UnityEngine.InputSystem.InputAction(binding: "<XRHMD>/trackingState"));
            var manager = rig.AddComponent<PXR_Manager>();
            manager.openMRC = false;
            manager.usePremultipliedAlpha = true;
            manager.useRecommendedAntiAliasingLevel = false;
            rig.SetActive(true);
            space = offset;
            return camera;
        }

        /// <summary>Measures heights from the real floor, and lets the camera image through.</summary>
        public static bool ShowRoom()
        {
            var inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            bool floor = false;
            foreach (var i in inputs) floor |= i.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_Manager.EnableVideoSeeThrough = true;
#endif
            return floor;
        }
    }
}
