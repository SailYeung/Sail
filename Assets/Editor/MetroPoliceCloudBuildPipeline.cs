#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MetroPolice.EditorTools
{
    /// <summary>
    /// Cloud-only end-to-end build entry point used by GitHub Actions/GameCI.
    /// Imports generated Blender assets, creates the playable world, validates
    /// generated outputs, then produces an ARM64 Android APK.
    /// </summary>
    public static class MetroPoliceCloudBuildPipeline
    {
        private const string ApkPath = "Builds/Android/METRO_POLICE.apk";
        private const string ApplicationId = "com.sailyeung.metropolice";

        public static void BuildAndroidFromGeneratedAssets()
        {
            var errors = new List<string>();
            Application.LogCallback capture = (condition, stackTrace, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add(condition + Environment.NewLine + stackTrace);
            };

            Application.logMessageReceived += capture;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ValidateGeneratedSourceAssets();

                MetroPoliceFirstPlayableBuildPipeline.BuildFirstPlayableWorld();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                ValidateGeneratedPlayableWorld();
                if (errors.Count > 0)
                    throw new InvalidOperationException("Unity world generation emitted " + errors.Count +
                        " error(s):" + Environment.NewLine + string.Join(Environment.NewLine, errors));

                ConfigureAndroidPlayer();
                BuildAndroidPlayer();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
                return;
            }
            finally
            {
                Application.logMessageReceived -= capture;
            }

            EditorApplication.Exit(0);
        }

        private static void ValidateGeneratedSourceAssets()
        {
            string[] required =
            {
                "Assets/Generated/MetroCity_Blockout.fbx",
                "Assets/Generated/RoadNetwork.json",
                "Assets/Generated/Officer_Proxy.fbx",
                "Assets/Generated/Civilian_Proxy.fbx",
                "Assets/Generated/Civilian_Alt_Proxy.fbx",
                "Assets/Generated/Driver_Proxy.fbx",
                "Assets/Generated/Suspect_Proxy.fbx"
            };

            foreach (string path in required)
                if (!File.Exists(path))
                    throw new FileNotFoundException("Required generated Blender asset is missing.", path);

            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string path = "Assets/Generated/Districts/District_" + x + "_" + z + ".fbx";
                if (!File.Exists(path))
                    throw new FileNotFoundException("One of the nine generated district FBX files is missing.", path);
            }
        }

        private static void ValidateGeneratedPlayableWorld()
        {
            string[] prefabs =
            {
                "Assets/Generated/Prefabs/Officer_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Proxy.prefab",
                "Assets/Generated/Prefabs/Civilian_Alt_Proxy.prefab",
                "Assets/Generated/Prefabs/Driver_Proxy.prefab",
                "Assets/Generated/Prefabs/Suspect_Proxy.prefab"
            };

            foreach (string path in prefabs)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                    throw new InvalidOperationException("Character prefab was not generated: " + path);

            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string path = "Assets/Scenes/World/District_" + x + "_" + z + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new InvalidOperationException("District scene was not generated: " + path);
            }

            const string prototype = "Assets/Scenes/MetroPolice_Prototype.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(prototype) == null)
                throw new InvalidOperationException("Playable prototype scene was not generated.");

            if (!EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == prototype))
                throw new InvalidOperationException("Prototype scene is not enabled in Build Settings.");

            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
            {
                string district = "Assets/Scenes/World/District_" + x + "_" + z + ".unity";
                if (!EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == district))
                    throw new InvalidOperationException("District scene is missing or disabled in Build Settings: " + district);
            }
        }

        private static void ConfigureAndroidPlayer()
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
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Unity could not switch to Android build target.");
        }

        private static void BuildAndroidPlayer()
        {
            var requiredScenes = new List<string>
            {
                "Assets/Scenes/MetroPolice_Prototype.unity"
            };
            for (int x = 0; x < 3; x++)
            for (int z = 0; z < 3; z++)
                requiredScenes.Add("Assets/Scenes/World/District_" + x + "_" + z + ".unity");

            foreach (string scene in requiredScenes)
                if (!File.Exists(scene))
                    throw new FileNotFoundException("Required Android build scene is missing.", scene);

            string[] scenes = requiredScenes.ToArray();
            string output = Path.GetFullPath(ApkPath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded || !File.Exists(output) || new FileInfo(output).Length == 0)
                throw new InvalidOperationException("Android APK build failed: " + report.summary.result +
                    ". Check Unity Editor logs for the first build error.");

            Debug.Log("[METRO POLICE] Cloud Android APK created: " + output +
                " (" + (report.summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)");
        }
    }
}
#endif
