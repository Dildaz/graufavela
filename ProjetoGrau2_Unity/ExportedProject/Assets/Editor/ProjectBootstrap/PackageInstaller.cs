using System;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ProjectBootstrap
{
    /// <summary>
    /// Installs required Unity 6 UPM packages headlessly via UnityEditor.PackageManager.Client.
    /// Launch Unity in -batchmode WITHOUT -quit:
    ///   Unity -batchmode -nographics -projectPath <path> -executeMethod ProjectBootstrap.PackageInstaller.InstallPackages -logFile <log>
    /// </summary>
    public static class PackageInstaller
    {
        private static readonly string[] PackagesToAdd =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.ugui",
            "com.unity.inputsystem",
            "com.unity.cinemachine",
            "com.unity.timeline",
            "com.unity.ai.navigation",
            "file:LocalTarballs/com.google.ads.mobile-11.8.0.tgz"
        };

        private static AddAndRemoveRequest _request;

        public static void InstallPackages()
        {
            Debug.Log("[PackageInstaller] Installing packages: " + string.Join(", ", PackagesToAdd));
            _request = Client.AddAndRemove(PackagesToAdd, Array.Empty<string>());
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (_request == null || !_request.IsCompleted)
                return;

            EditorApplication.update -= Poll;

            if (_request.Status == StatusCode.Success)
            {
                var installed = _request.Result.Select(p => $"{p.name}@{p.version}");
                Debug.Log("[PackageInstaller] Success! Resolved packages:\n" + string.Join("\n", installed));
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[PackageInstaller] Failed: {_request.Error?.message} (code {_request.Error?.errorCode})");
                EditorApplication.Exit(1);
            }
        }
    }
}
