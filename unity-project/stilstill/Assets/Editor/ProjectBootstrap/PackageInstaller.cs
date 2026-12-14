using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace ProjectBootstrap
{
    /// <summary>
    /// Headless-safe installer for Input System, Cinemachine, TextMeshPro (uGUI on Unity 6+),
    /// TMP Essential Resources, and ProBuilder via UnityEditor.PackageManager.Client.
    /// </summary>
    public static class PackageInstaller
    {
        static readonly string[] RequiredPackages =
        {
            "com.unity.inputsystem",
            "com.unity.cinemachine",
#if UNITY_6000_0_OR_NEWER
            "com.unity.ugui",
#else
            "com.unity.textmeshpro",
#endif
            "com.unity.probuilder",
        };

        const double TimeoutSeconds = 600;

        /// <summary>
        /// Batch-mode entry point: -executeMethod ProjectBootstrap.PackageInstaller.Install (without -quit).
        /// </summary>
        public static void Install()
        {
            new InstallerSession(Application.isBatchMode).Start();
        }

        [MenuItem("Tools/Setup/Install Required Packages + TMP Essentials")]
        public static void InstallFromMenu()
        {
            new InstallerSession(false).Start();
        }

        sealed class InstallerSession
        {
            readonly bool _isRunningHeadless;
            ListRequest _listRequest;
            AddAndRemoveRequest _addRequest;
            double _deadline;
            double _earliestTmpFallbackTime;
            bool _tmpImportCompleted;
            string _tmpImportError;

            public InstallerSession(bool isRunningHeadless)
            {
                _isRunningHeadless = isRunningHeadless;
            }

            public void Start()
            {
                Debug.Log("[PackageInstaller] Checking currently installed packages...");
                _listRequest = Client.List(true);
                _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
                EditorApplication.update += PollList;
            }

            void PollList()
            {
                if (_listRequest == null) return;

                if (!_listRequest.IsCompleted)
                {
                    if (EditorApplication.timeSinceStartup > _deadline)
                    {
                        EditorApplication.update -= PollList;
                        FinishWithError("[PackageInstaller] Timed out listing installed packages.", 2);
                    }
                    return;
                }

                EditorApplication.update -= PollList;

                if (_listRequest.Status != StatusCode.Success)
                {
                    FinishWithError($"[PackageInstaller] Client.List failed: {_listRequest.Error?.message}", 1);
                    return;
                }

                var installedByName = _listRequest.Result.ToDictionary(p => p.name, p => p);
                var missing = RequiredPackages.Where(id => !installedByName.ContainsKey(id)).ToArray();

                if (missing.Length == 0)
                {
                    Debug.Log("[PackageInstaller] All required UPM packages are already installed.");
                    EnsureTmpEssentials(_listRequest.Result);
                    return;
                }

                Debug.Log($"[PackageInstaller] Installing missing packages: {string.Join(", ", missing)}");
                _addRequest = Client.AddAndRemove(packagesToAdd: missing);
                _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
                EditorApplication.update += PollAdd;
            }

            void PollAdd()
            {
                if (_addRequest == null) return;

                if (!_addRequest.IsCompleted)
                {
                    if (EditorApplication.timeSinceStartup > _deadline)
                    {
                        EditorApplication.update -= PollAdd;
                        FinishWithError("[PackageInstaller] Timed out waiting for UPM package installation.", 2);
                    }
                    return;
                }

                EditorApplication.update -= PollAdd;

                if (_addRequest.Status != StatusCode.Success)
                {
                    FinishWithError($"[PackageInstaller] Package installation failed: {_addRequest.Error?.message}", 1);
                    return;
                }

                var names = _addRequest.Result.Select(p => $"{p.name}@{p.version}");
                Debug.Log($"[PackageInstaller] Resolved packages: {string.Join(", ", names)}");
                EnsureTmpEssentials(_addRequest.Result);
            }

            void EnsureTmpEssentials(PackageCollection packages)
            {
                if (HasTmpEssentials())
                {
                    Debug.Log("[PackageInstaller] TMP Essential Resources are already imported.");
                    FinishSuccess();
                    return;
                }

                string packageFile = FindTmpEssentialsUnityPackage(packages);
                if (string.IsNullOrEmpty(packageFile))
                {
                    FinishWithError("[PackageInstaller] Could not locate 'TMP Essential Resources.unitypackage' in com.unity.ugui or com.unity.textmeshpro.", 3);
                    return;
                }

                Debug.Log($"[PackageInstaller] Importing TMP Essential Resources from: {packageFile}");
                _tmpImportCompleted = false;
                _tmpImportError = null;
                _earliestTmpFallbackTime = EditorApplication.timeSinceStartup + 2.0;
                _deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
                AssetDatabase.importPackageCompleted += OnImportCompleted;
                AssetDatabase.importPackageFailed += OnImportFailed;
                AssetDatabase.importPackageCancelled += OnImportCancelled;
                EditorApplication.update += PollTmpImport;

#if UNITY_6000_0_OR_NEWER
                UnityEditor.AssetPackage.Package.Import(packageFile, false);
#else
                AssetDatabase.ImportPackage(packageFile, false);
#endif
            }

            void OnImportCompleted(string packageName)
            {
                if (!string.IsNullOrEmpty(packageName) &&
                    packageName.IndexOf("TMP Essential Resources", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _tmpImportCompleted = true;
                }
            }

            void OnImportFailed(string packageName, string errorMessage)
            {
                if (!string.IsNullOrEmpty(packageName) &&
                    packageName.IndexOf("TMP Essential Resources", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _tmpImportError = $"[PackageInstaller] Failed importing TMP Essential Resources: {errorMessage}";
                }
            }

            void OnImportCancelled(string packageName)
            {
                if (!string.IsNullOrEmpty(packageName) &&
                    packageName.IndexOf("TMP Essential Resources", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _tmpImportError = "[PackageInstaller] TMP Essential Resources import was cancelled.";
                }
            }

            void PollTmpImport()
            {
                if (_tmpImportError != null)
                {
                    UnsubscribeImportEvents();
                    FinishWithError(_tmpImportError, 3);
                    return;
                }

                bool fallbackReady = EditorApplication.timeSinceStartup >= _earliestTmpFallbackTime
                    && !EditorApplication.isCompiling
                    && !EditorApplication.isUpdating
                    && HasTmpEssentials();

                if (_tmpImportCompleted || fallbackReady)
                {
                    UnsubscribeImportEvents();
                    if (!HasTmpEssentials())
                    {
                        FinishWithError("[PackageInstaller] TMP Essential Resources import finished, but TMP Settings asset is still missing.", 3);
                        return;
                    }
                    Debug.Log("[PackageInstaller] TMP Essential Resources imported successfully.");
                    FinishSuccess();
                    return;
                }

                if (EditorApplication.timeSinceStartup > _deadline)
                {
                    UnsubscribeImportEvents();
                    FinishWithError("[PackageInstaller] Timed out waiting for TMP Essential Resources import.", 2);
                }
            }

            void UnsubscribeImportEvents()
            {
                EditorApplication.update -= PollTmpImport;
                AssetDatabase.importPackageCompleted -= OnImportCompleted;
                AssetDatabase.importPackageFailed -= OnImportFailed;
                AssetDatabase.importPackageCancelled -= OnImportCancelled;
            }

            static bool HasTmpEssentials()
            {
                return AssetDatabase.FindAssets("t:TMP_Settings").Length > 0
                    || File.Exists(Path.GetFullPath("Assets/TextMesh Pro/Resources/TMP Settings.asset"));
            }

            static string FindTmpEssentialsUnityPackage(PackageCollection packages)
            {
                var candidates = new List<string>();
                if (packages != null)
                {
                    foreach (var pkg in packages)
                    {
                        if (pkg.name == "com.unity.ugui" || pkg.name == "com.unity.textmeshpro")
                        {
                            if (!string.IsNullOrEmpty(pkg.resolvedPath))
                                candidates.Add(Path.Combine(pkg.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage"));
                        }
                    }
                }

                candidates.Add(Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage"));
                candidates.Add(Path.GetFullPath("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage"));

                return candidates.FirstOrDefault(File.Exists);
            }

            void FinishSuccess()
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                AssetDatabase.SaveAssets();
                Debug.Log("[PackageInstaller] Setup complete.");
                if (_isRunningHeadless)
                    EditorApplication.Exit(0);
            }

            void FinishWithError(string message, int exitCode)
            {
                Debug.LogError(message);
                if (_isRunningHeadless)
                    EditorApplication.Exit(exitCode);
            }
        }
    }
}
