using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Inspection.AR
{
    public sealed class ARInspectionController : MonoBehaviour
    {
        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();

        private ARRaycastManager raycastManager;
        private RuntimeUI ui;
        private GameObject marker;
        private Vector3 markerPosition;
        private bool submitting;

        public void Initialize(ARRaycastManager manager, RuntimeUI runtimeUI)
        {
            raycastManager = manager;
            ui = runtimeUI;
            ui.SubmitRequested += SubmitIssue;
            ui.ApiUrlChanged += value => ApiConfig.BaseUrl = value;
            ui.SetApiUrl(ApiConfig.BaseUrl);
            ui.ShowStatus("移动手机扫描水平面，然后点击放置标记。", false);
        }

        private void Update()
        {
            if (raycastManager == null || Touchscreen.current == null)
            {
                return;
            }

            var touch = Touchscreen.current.primaryTouch;
            if (!touch.press.wasPressedThisFrame)
            {
                return;
            }

            int touchId = touch.touchId.ReadValue();
            if (EventSystem.current != null &&
                (EventSystem.current.IsPointerOverGameObject() || EventSystem.current.IsPointerOverGameObject(touchId)))
            {
                return;
            }

            Vector2 screenPosition = touch.position.ReadValue();
            if (!raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon))
            {
                ui.ShowStatus("未命中已检测的水平面，请继续扫描环境。", true);
                return;
            }

            PlaceMarker(Hits[0].pose);
        }

        private void PlaceMarker(Pose pose)
        {
            if (marker == null)
            {
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                marker.name = "Inspection Marker";
                marker.transform.localScale = Vector3.one * 0.12f;
                Collider markerCollider = marker.GetComponent<Collider>();
                if (markerCollider != null) Destroy(markerCollider);
                Renderer renderer = marker.GetComponent<Renderer>();
                renderer.material.color = new Color(0.92f, 0.18f, 0.12f, 1f);
            }
            marker.transform.SetPositionAndRotation(pose.position + Vector3.up * 0.06f, pose.rotation);
            markerPosition = pose.position;
            ui.SetPosition(markerPosition);
            ui.ShowStatus("标记已放置，请填写问题并提交。", false);
        }

        private void SubmitIssue(string title, string description, string priority)
        {
            if (submitting) return;
            if (marker == null)
            {
                ui.ShowStatus("请先在检测到的平面上放置标记。", true);
                return;
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                ui.ShowStatus("标题为必填项。", true);
                return;
            }

            submitting = true;
            ui.SetSubmitting(true);
            ui.ShowStatus("正在上报…", false);
            var request = new CreateIssueRequest
            {
                title = title.Trim(),
                description = description?.Trim() ?? string.Empty,
                priority = priority,
                position = new IssuePosition(markerPosition)
            };
            StartCoroutine(InspectionApiClient.CreateIssue(request, OnSubmitSuccess, OnSubmitFailure));
        }

        private void OnSubmitSuccess(IssueResponse issue)
        {
            submitting = false;
            ui.SetSubmitting(false);
            ui.ClearForm();
            ui.ShowStatus($"上报成功，问题编号：{issue.id}", false);
        }

        private void OnSubmitFailure(string message)
        {
            submitting = false;
            ui.SetSubmitting(false);
            ui.ShowStatus(message, true);
        }

        private void OnDestroy()
        {
            if (ui != null) ui.SubmitRequested -= SubmitIssue;
        }
    }
}
