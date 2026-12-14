@echo off
setlocal EnableExtensions
chcp 65001 >nul

set "NO_PAUSE=0"
if /i "%~1"=="--no-pause" set "NO_PAUSE=1"

set "SCRIPT_DIR=%~dp0"
if "%SCRIPT_DIR:~-1%"=="\" set "SCRIPT_DIR=%SCRIPT_DIR:~0,-1%"

set "PROJECT_DIR="
if exist "%SCRIPT_DIR%\ProjectSettings\ProjectVersion.txt" set "PROJECT_DIR=%SCRIPT_DIR%"
if not defined PROJECT_DIR if exist "%SCRIPT_DIR%\unity-project\stilstill\ProjectSettings\ProjectVersion.txt" set "PROJECT_DIR=%SCRIPT_DIR%\unity-project\stilstill"

:ask_project
if defined PROJECT_DIR goto :validate_project
echo ProjectSettings\ProjectVersion.txt not found next to this script.
set /p "PROJECT_DIR=Drag and drop your Unity project folder here and press Enter: "
if not defined PROJECT_DIR goto :ask_project

:validate_project
set "PROJECT_DIR=%PROJECT_DIR:"=%"
if "%PROJECT_DIR:~-1%"=="\" set "PROJECT_DIR=%PROJECT_DIR:~0,-1%"
if exist "%PROJECT_DIR%\ProjectSettings\ProjectVersion.txt" goto :project_ok
echo [ERROR] Not a valid Unity project folder: "%PROJECT_DIR%"
set "PROJECT_DIR="
if "%NO_PAUSE%"=="1" exit /b 1
goto :ask_project

:project_ok
set "TARGET_PROJECT=%PROJECT_DIR%"
set "BAT_SELF=%~f0"

:check_lock
powershell -NoProfile -ExecutionPolicy Bypass -Command "$p = $env:TARGET_PROJECT; $lock = Join-Path $p 'Temp\UnityLockfile'; $busy = $false; $procs = Get-CimInstance Win32_Process -Filter 'Name=''Unity.exe''' -ErrorAction SilentlyContinue; foreach ($pr in $procs) { if ($pr.CommandLine -and $pr.CommandLine.IndexOf($p, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $busy = $true } }; if (-not $busy -and (Test-Path -LiteralPath $lock)) { try { $fs = [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None'); $fs.Close() } catch { $busy = $true } }; if ($busy) { exit 2 } else { exit 0 }"
if errorlevel 2 goto :project_locked
goto :ensure_installer_cs

:project_locked
echo.
echo [WARNING] Unity Editor currently has this project open:
echo           "%PROJECT_DIR%"
echo Please save your work and close Unity Editor first.
if "%NO_PAUSE%"=="1" exit /b 2
echo Press any key after closing Unity to retry...
pause >nul
goto :check_lock

:ensure_installer_cs
set "INSTALLER_CS=%PROJECT_DIR%\Assets\Editor\ProjectBootstrap\PackageInstaller.cs"
if exist "%INSTALLER_CS%" goto :find_unity
echo Creating "%INSTALLER_CS%" ...
set "OUT_CS=%INSTALLER_CS%"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$txt = [IO.File]::ReadAllText($env:BAT_SELF, [Text.Encoding]::UTF8); $m = ':: --- CSHARP_' + 'START ---'; $i = $txt.IndexOf($m); if ($i -lt 0) { exit 1 }; $code = $txt.Substring($i + $m.Length).TrimStart([char]13, [char]10); $dir = Split-Path -Parent $env:OUT_CS; if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }; [IO.File]::WriteAllText($env:OUT_CS, $code, (New-Object Text.UTF8Encoding($false)))"
if not errorlevel 1 goto :find_unity
echo [ERROR] Failed to create PackageInstaller.cs
if "%NO_PAUSE%"=="0" pause
exit /b 1

:find_unity
set "ENV_TMP=%TEMP%\unity_pkg_env_%RANDOM%_%RANDOM%.cmd"
set "REQ_VER="
set "UNITY_EXE="
powershell -NoProfile -ExecutionPolicy Bypass -Command "$txt = [IO.File]::ReadAllText($env:BAT_SELF, [Text.Encoding]::UTF8); $s = ':: --- PS_FIND_' + 'START ---'; $e = ':: --- CSHARP_' + 'START ---'; $i = $txt.IndexOf($s); $j = $txt.IndexOf($e); if ($i -lt 0 -or $j -le $i) { exit 1 }; $ps = $txt.Substring($i + $s.Length, $j - $i - $s.Length); $tmp = [IO.Path]::GetTempFileName() + '.ps1'; [IO.File]::WriteAllText($tmp, $ps, (New-Object Text.UTF8Encoding($false))); try { & $tmp $env:TARGET_PROJECT $env:ENV_TMP } finally { Remove-Item -LiteralPath $tmp -ErrorAction SilentlyContinue }"
if exist "%ENV_TMP%" call "%ENV_TMP%"
if exist "%ENV_TMP%" del /q "%ENV_TMP%" >nul 2>nul

:ask_unity
if defined UNITY_EXE goto :check_unity_exists
echo.
echo [WARNING] Could not auto-detect Unity.exe for version %REQ_VER%.
if "%NO_PAUSE%"=="1" exit /b 1
set /p "UNITY_EXE=Drag and drop Unity.exe here and press Enter: "
if not defined UNITY_EXE goto :ask_unity

:check_unity_exists
set "UNITY_EXE=%UNITY_EXE:"=%"
if exist "%UNITY_EXE%" goto :run_unity
echo [ERROR] File not found: "%UNITY_EXE%"
set "UNITY_EXE="
if "%NO_PAUSE%"=="1" exit /b 1
goto :ask_unity

:run_unity
set "LOG_FILE=%PROJECT_DIR%\install-packages.log"
echo.
echo Project : "%PROJECT_DIR%" ^(Unity %REQ_VER%^)
echo Editor  : "%UNITY_EXE%"
echo Log     : "%LOG_FILE%"
echo.
echo Installing packages: Input System, Cinemachine, TextMeshPro ^(uGUI^), TMP Essentials, ProBuilder...
echo Please wait ^(usually 1-3 minutes^)...
echo.

"%UNITY_EXE%" -batchmode -projectPath "%PROJECT_DIR%" -executeMethod ProjectBootstrap.PackageInstaller.Install -logFile "%LOG_FILE%"
set "EXIT_CODE=%ERRORLEVEL%"

if not "%EXIT_CODE%"=="0" goto :install_failed

echo.
echo [OK] Installed / verified:
echo      - Input System
echo      - Cinemachine
echo      - TextMeshPro ^(uGUI^) + TMP Essential Resources
echo      - ProBuilder
echo.
echo You can now open the project in Unity Hub.
if "%NO_PAUSE%"=="0" pause
exit /b 0

:install_failed
echo.
echo [ERROR] Installation failed with exit code %EXIT_CODE%.
echo Full log: "%LOG_FILE%"
if not exist "%LOG_FILE%" goto :fail_done
echo.
echo --- Key log lines ---
powershell -NoProfile -ExecutionPolicy Bypass -Command "$lines = Select-String -LiteralPath $env:LOG_FILE -Pattern 'PackageInstaller|Another Unity|lock|error|Exception'; $count = $lines.Count; $start = [Math]::Max(0, $count - 20); for ($k = $start; $k -lt $count; $k++) { Write-Output $lines[$k].Line }"
:fail_done
if "%NO_PAUSE%"=="0" pause
exit /b %EXIT_CODE%

:: --- PS_FIND_START ---
param([string]$ProjectDir, [string]$OutEnvCmd)

$ver = ''
$verFile = Join-Path $ProjectDir 'ProjectSettings\ProjectVersion.txt'
if (Test-Path -LiteralPath $verFile) {
    foreach ($line in Get-Content -LiteralPath $verFile) {
        if ($line -match '^\s*m_EditorVersion:\s*(\S+)') {
            $ver = $Matches[1].Trim()
            break
        }
    }
}

$roots = New-Object System.Collections.Generic.List[string]
$hubSec = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
if (Test-Path -LiteralPath $hubSec) {
    try {
        $secPath = (Get-Content -LiteralPath $hubSec -Raw | ConvertFrom-Json)
        if ($secPath -and (Test-Path -LiteralPath $secPath)) { $roots.Add($secPath) }
    } catch {}
}

foreach ($r in @(
    (Join-Path $env:ProgramFiles 'Unity\Hub\Editor'),
    (Join-Path ${env:ProgramFiles(x86)} 'Unity\Hub\Editor'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Unity\Hub\Editor'),
    'C:\Unity\Hub\Editor',
    'D:\Unity\Hub\Editor',
    'D:\unutyy'
)) {
    if ($r -and (Test-Path -LiteralPath $r) -and -not $roots.Contains($r)) {
        $roots.Add($r)
    }
}

$foundExe = ''

$unityCli = Get-Command unity -ErrorAction SilentlyContinue
if ($unityCli -and $ver) {
    try {
        $json = & $unityCli.Source editors path $ver --format json 2>$null | ConvertFrom-Json
        if ($json.success -and $json.data.path) {
            $cand = Join-Path $json.data.path 'Editor\Unity.exe'
            if (Test-Path -LiteralPath $cand) { $foundExe = $cand }
        }
    } catch {}
}

if (-not $foundExe -and $ver) {
    foreach ($root in $roots) {
        $cand = Join-Path $root "$ver\Editor\Unity.exe"
        if (Test-Path -LiteralPath $cand) { $foundExe = $cand; break }
    }
}

if (-not $foundExe) {
    $regPaths = @(
        'HKCU:\Software\Unity Technologies\Installer\*',
        'HKLM:\Software\Unity Technologies\Installer\*'
    )
    foreach ($rp in $regPaths) {
        foreach ($item in (Get-ItemProperty -Path $rp -ErrorAction SilentlyContinue)) {
            $loc = $item.'Location x64'
            if (-not $loc) { $loc = $item.Location }
            if ($loc) {
                $cand = Join-Path $loc 'Editor\Unity.exe'
                if (Test-Path -LiteralPath $cand) { $foundExe = $cand; break }
            }
        }
        if ($foundExe) { break }
    }
}

if (-not $foundExe) {
    $allExes = @()
    foreach ($root in $roots) {
        foreach ($dir in (Get-ChildItem -LiteralPath $root -Directory -ErrorAction SilentlyContinue)) {
            $cand = Join-Path $dir.FullName 'Editor\Unity.exe'
            if (Test-Path -LiteralPath $cand) { $allExes += $cand }
        }
    }
    $u6 = $allExes | Where-Object { $_ -match '\\6000\.' } | Sort-Object -Descending
    if ($u6) { $foundExe = @($u6)[0] }
    elseif ($allExes.Count -gt 0) { $foundExe = @($allExes | Sort-Object -Descending)[0] }
}

$lines = @(
    "set ""REQ_VER=$ver""",
    "set ""UNITY_EXE=$foundExe"""
)
[IO.File]::WriteAllLines($OutEnvCmd, $lines, (New-Object Text.UTF8Encoding($false)))

:: --- CSHARP_START ---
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
