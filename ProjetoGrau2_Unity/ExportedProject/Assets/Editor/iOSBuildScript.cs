using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GrauGame.Editor
{
    /// <summary>
    /// Headless iOS Xcode project builder for Codemagic CI/CD.
    /// Run via:
    ///   Unity -batchmode -quit -nographics -buildTarget iOS -projectPath <path> \
    ///         -executeMethod GrauGame.Editor.iOSBuildScript.BuildiOS -logFile -
    /// </summary>
    public static class iOSBuildScript
    {
        public static void BuildiOS()
        {
            string buildPath = Environment.GetEnvironmentVariable("IOS_BUILD_PATH");
            if (string.IsNullOrWhiteSpace(buildPath))
                buildPath = "build/ios";

            string bundleId = Environment.GetEnvironmentVariable("IOS_BUNDLE_ID");
            if (!string.IsNullOrWhiteSpace(bundleId))
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, bundleId);

            string appVersion = Environment.GetEnvironmentVariable("APP_VERSION");
            if (!string.IsNullOrWhiteSpace(appVersion))
                PlayerSettings.bundleVersion = appVersion;

            string buildNumber = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            if (!string.IsNullOrWhiteSpace(buildNumber))
                PlayerSettings.iOS.buildNumber = buildNumber;

            // Ensure iOS Metal/IL2CPP settings are applied
            GrauGameSetup.ConfigureiOSPlayerSettings();

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[iOSBuildScript] No enabled scenes found in EditorBuildSettings!");
                EditorApplication.Exit(1);
                return;
            }

            Directory.CreateDirectory(buildPath);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = buildPath,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };

            Debug.Log($"[iOSBuildScript] Building iOS Xcode project to '{buildPath}' with {scenes.Length} scene(s)...");
            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[iOSBuildScript] iOS build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[iOSBuildScript] iOS Xcode project built successfully in {report.summary.totalTime.TotalSeconds:F1}s ({report.summary.totalSize / (1024f * 1024f):F1} MB).");
        }
    }
}
