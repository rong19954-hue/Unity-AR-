#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Inspection.AR.Editor
{
    public static class InspectionBuildSetup
    {
        [MenuItem("Tools/Inspection/Prepare Android Build")]
        public static void PrepareAndroidBuild()
        {
            Directory.CreateDirectory("Assets/Scenes");
            const string scenePath = "Assets/Scenes/Inspection.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            PlayerSettings.productName = "AR Inspection";
            PlayerSettings.companyName = "Candidate Prototype";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.candidate.arinspection");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            AssetDatabase.SaveAssets();
            Debug.Log("Android build scene created. Enable ARCore in XR Plug-in Management before building.");
        }
    }
}
#endif
