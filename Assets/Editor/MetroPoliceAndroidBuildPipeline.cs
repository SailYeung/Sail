#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>Configures the project for landscape Android ARM64 and builds a local APK.</summary>
    public static class MetroPoliceAndroidBuildPipeline
    {
        private const string ApplicationId = "com.sailyeung.metropolice";
        private const string OutputPath = "Builds/Android/METRO_POLICE.apk";

        [MenuItem("METRO POLICE/Configure Android ARM64 Build")]
        public static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "SailYeung";
            PlayerSettings.productName = "METRO POLICE";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, ApplicationId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;

            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android);
            if (!switched)
            {
                Debug.LogError("[METRO POLICE] Could not switch active build target to Android. Install Android Build Support in Unity Hub.");
                return;
            }

            Debug.Log("[METRO POLICE] Android configured: Landscape, IL2CPP, ARM64, APK, min API 26, automatic target API.");
        }

        [MenuItem("METRO POLICE/Build Android ARM64 APK")]
        public static void BuildAndroidApk()
        {
            ConfigureAndroid();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogWarning("[METRO POLICE] Android target switch is not complete. Run Build Android ARM64 APK again after Unity finishes switching targets.");
                return;
            }
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && File.Exists(scene.path))
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[METRO POLICE] No enabled scenes were found in Build Settings. Build the prototype scene first.");
                return;
            }

            string output = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("[METRO POLICE] Android APK built: " + output +
                    " (" + (report.summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)");
            else
                Debug.LogError("[METRO POLICE] Android build failed: " + report.summary.result +
                    ". See the Editor log for the first compiler/build error.");
        }
    }
}
#endif
