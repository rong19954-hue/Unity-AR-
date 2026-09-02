using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

namespace Inspection.AR
{
    public static class RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void BuildRuntime()
        {
            if (Object.FindObjectOfType<ARSession>() != null) return;

            GameObject sessionObject = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            Object.DontDestroyOnLoad(sessionObject);

            GameObject originObject = new GameObject("XR Origin", typeof(XROrigin), typeof(ARPlaneManager), typeof(ARRaycastManager));
            Object.DontDestroyOnLoad(originObject);
            XROrigin origin = originObject.GetComponent<XROrigin>();
            ARPlaneManager planeManager = originObject.GetComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;

            GameObject cameraObject = new GameObject(
                "AR Camera",
                typeof(Camera),
                typeof(AudioListener),
                typeof(ARCameraManager),
                typeof(ARCameraBackground),
                typeof(TrackedPoseDriver));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(originObject.transform, false);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 20f;
            origin.Camera = camera;

            TrackedPoseDriver poseDriver = cameraObject.GetComponent<TrackedPoseDriver>();
            var positionAction = new InputAction("AR Position", InputActionType.Value, "<XRHMD>/centerEyePosition");
            var rotationAction = new InputAction("AR Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation");
            poseDriver.positionInput = new InputActionProperty(positionAction);
            poseDriver.rotationInput = new InputActionProperty(rotationAction);

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                Object.DontDestroyOnLoad(eventSystem);
            }

            RuntimeUI ui = new RuntimeUI();
            PlaneFeedback feedback = originObject.AddComponent<PlaneFeedback>();
            feedback.Initialize(planeManager, ui);
            ARInspectionController controller = originObject.AddComponent<ARInspectionController>();
            controller.Initialize(originObject.GetComponent<ARRaycastManager>(), ui);
        }
    }
}
