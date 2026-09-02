using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Inspection.AR
{
    public sealed class PlaneFeedback : MonoBehaviour
    {
        private ARPlaneManager planeManager;
        private RuntimeUI ui;
        private Material planeMaterial;

        public void Initialize(ARPlaneManager manager, RuntimeUI runtimeUI)
        {
            planeManager = manager;
            ui = runtimeUI;
            Shader shader = Shader.Find("Sprites/Default");
            planeMaterial = new Material(shader) { color = new Color(0.12f, 0.75f, 0.55f, 0.22f) };
            planeManager.planesChanged += OnPlanesChanged;
        }

        private void OnPlanesChanged(ARPlanesChangedEventArgs eventArgs)
        {
            foreach (ARPlane plane in eventArgs.added)
            {
                if (plane.GetComponent<MeshFilter>() == null) plane.gameObject.AddComponent<MeshFilter>();
                MeshRenderer renderer = plane.GetComponent<MeshRenderer>();
                if (renderer == null) renderer = plane.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = planeMaterial;
                if (plane.GetComponent<ARPlaneMeshVisualizer>() == null)
                {
                    plane.gameObject.AddComponent<ARPlaneMeshVisualizer>();
                }
            }

            if (eventArgs.added.Count > 0)
            {
                ui.ShowStatus("已检测到水平面，点击绿色区域放置标记。", false);
            }
        }

        private void OnDestroy()
        {
            if (planeManager != null) planeManager.planesChanged -= OnPlanesChanged;
            if (planeMaterial != null) Destroy(planeMaterial);
        }
    }
}
