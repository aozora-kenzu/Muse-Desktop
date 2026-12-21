<#
.SYNOPSIS
    Captures DPI-aware runtime screenshots of Muse Desktop (including WebView2 GPU surfaces)
    into docs\screenshots\ for README documentation.
#>
param(
    [int]$WaitSeconds = 10
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class MuseDesktopScreenCapture
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextLength(IntPtr hWnd);

    public static IntPtr FindLargestVisibleWindow(int processId)
    {
        IntPtr bestHwnd = IntPtr.Zero;
        long bestArea = 0;

        EnumWindows((hWnd, lParam) =>
        {
            if (!IsWindowVisible(hWnd))
                return true;

            uint winPid;
            GetWindowThreadProcessId(hWnd, out winPid);
            if ((int)winPid != processId)
                return true;

            if (GetWindowTextLength(hWnd) <= 0)
                return true;

            RECT rect;
            if (!GetWindowRect(hWnd, out rect))
                return true;

            long w = rect.Right - rect.Left;
            long h = rect.Bottom - rect.Top;
            if (w <= 100 || h <= 100)
                return true;

            long area = w * h;
            if (area > bestArea)
            {
                bestArea = area;
                bestHwnd = hWnd;
            }
            return true;
        }, IntPtr.Zero);

        return bestHwnd;
    }
}
"@

# DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
[void][MuseDesktopScreenCapture]::SetProcessDpiAwarenessContext([IntPtr](-4))

$rootDir = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$distDir = Join-Path $rootDir 'dist\win-x64'
$exePath = Join-Path $distDir 'MuseDesktop.exe'
$dataDir = Join-Path $distDir 'data'
$settingsPath = Join-Path $dataDir 'settings.json'
$windowStatePath = Join-Path $dataDir 'window-state.json'
$profilesPath = Join-Path $dataDir 'profiles.json'
$outDir = Join-Path $rootDir 'docs\screenshots'

if (-not (Test-Path $exePath)) {
    throw "Executable not found: $exePath. Run build.bat first."
}

$hadExistingData = Test-Path $dataDir
$backupDataDir = $null
if ($hadExistingData) {
    $backupDataDir = Join-Path $distDir ("data.screenshot-bak-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
    Move-Item -Path $dataDir -Destination $backupDataDir -Force
}

New-Item -ItemType Directory -Force -Path $dataDir | Out-Null
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

function Stop-MuseDesktop {
    Get-Process -Name 'MuseDesktop' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 800
}

function Seed-ShowcaseProfiles {
    $now = (Get-Date).ToUniversalTime()
    $profilesPayload = [ordered]@{
        SchemaVersion = 1
        Profiles = @(
            [ordered]@{
                Id = 'muse-default'
                Name = 'Default'
                ServiceId = 'Muse'
                FolderName = 'muse'
                AccentColor = '#58a6ff'
                ZoomFactor = 1.0
                IsDefault = $true
                CreatedUtc = $now.AddDays(-7).ToString('o')
                LastUsedUtc = $now.AddMinutes(-5).ToString('o')
            },
            [ordered]@{
                Id = 'muse-work'
                Name = 'Work'
                ServiceId = 'Muse'
                FolderName = 'muse-work'
                AccentColor = '#3fb950'
                ZoomFactor = 1.0
                IsDefault = $false
                CreatedUtc = $now.AddDays(-5).ToString('o')
                LastUsedUtc = $now.AddHours(-2).ToString('o')
            },
            [ordered]@{
                Id = 'muse-studio'
                Name = 'Studio'
                ServiceId = 'Muse'
                FolderName = 'muse-studio'
                AccentColor = '#d29922'
                ZoomFactor = 1.0
                IsDefault = $false
                CreatedUtc = $now.AddDays(-2).ToString('o')
                LastUsedUtc = $now.AddHours(-6).ToString('o')
            }
        )
        PendingDeletedFolders = @()
    }

    [System.IO.File]::WriteAllText($profilesPath, ($profilesPayload | ConvertTo-Json -Depth 5), [System.Text.UTF8Encoding]::new($false))
}

function Save-Shot {
    param(
        [string]$FileName,
        [string[]]$ExtraArgs,
        [bool]$ShowLiveLogs,
        [int]$DelaySeconds
    )

    Stop-MuseDesktop

    $settingsObj = [ordered]@{
        ActiveService = 'Muse'
        SplitView = $false
        CloseToTray = $false
        StartMinimized = $false
        ShowLiveLogs = $ShowLiveLogs
        EnableGlobalHotkey = $true
        GlobalHotkeyGesture = 'Ctrl+Alt+M'
        CheckUpdatesOnStartup = $false
        EnableSoundNotifications = $false
        EnableToastNotifications = $false
        OpenLastWorkspaceOnStartup = $false
        ForceSmoothAnimations = $true
        ReducedMotion = $false
        ZoomMuse = 1.0
    }
    $windowObj = [ordered]@{
        X = $null
        Y = $null
        Width = 1280
        Height = 820
        IsMaximized = $false
    }

    [System.IO.File]::WriteAllText($settingsPath, ($settingsObj | ConvertTo-Json -Depth 4), [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::WriteAllText($windowStatePath, ($windowObj | ConvertTo-Json -Depth 4), [System.Text.UTF8Encoding]::new($false))

    $startArgs = @{
        FilePath = $exePath
        WorkingDirectory = $distDir
        PassThru = $true
    }
    if ($ExtraArgs -and $ExtraArgs.Count -gt 0) {
        $startArgs['ArgumentList'] = $ExtraArgs
    }

    $proc = Start-Process @startArgs
    Start-Sleep -Seconds $DelaySeconds

    $hwnd = [IntPtr]::Zero
    for ($i = 0; $i -lt 24; $i++) {
        $proc.Refresh()
        if ($proc.HasExited) {
            throw "MuseDesktop exited early with code $($proc.ExitCode) while capturing $FileName."
        }
        $hwnd = [MuseDesktopScreenCapture]::FindLargestVisibleWindow($proc.Id)
        if ($hwnd -ne [IntPtr]::Zero) {
            break
        }
        Start-Sleep -Milliseconds 300
    }

    if ($hwnd -eq [IntPtr]::Zero) {
        throw "Could not find visible Muse Desktop window handle for $FileName."
    }

    [void][MuseDesktopScreenCapture]::ShowWindow($hwnd, 9)
    # HWND_TOPMOST (-1) | SWP_NOMOVE (0x0002) | SWP_NOSIZE (0x0001) | SWP_SHOWWINDOW (0x0040)
    [void][MuseDesktopScreenCapture]::SetWindowPos($hwnd, [IntPtr](-1), 0, 0, 0, 0, 0x0043)
    [void][MuseDesktopScreenCapture]::SetForegroundWindow($hwnd)
    Start-Sleep -Milliseconds 1200

    $rect = New-Object MuseDesktopScreenCapture+RECT
    [void][MuseDesktopScreenCapture]::GetWindowRect($hwnd, [ref]$rect)
    $w = $rect.Right - $rect.Left
    $h = $rect.Bottom - $rect.Top

    if ($w -le 0 -or $h -le 0) {
        throw "Invalid window bounds ($w x $h) for $FileName."
    }

    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $gfx = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $gfx.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
        $target = Join-Path $outDir $FileName
        $bmp.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
        $kb = [Math]::Round(((Get-Item $target).Length / 1KB), 1)
        Write-Host "Captured $FileName (${w}x${h}, ${kb} KB)"
    }
    finally {
        # HWND_NOTOPMOST (-2)
        [void][MuseDesktopScreenCapture]::SetWindowPos($hwnd, [IntPtr](-2), 0, 0, 0, 0, 0x0043)
        $gfx.Dispose()
        $bmp.Dispose()
    }
}

try {
    Seed-ShowcaseProfiles
    Save-Shot -FileName 'launcher.png'  -ExtraArgs @('--launcher')                    -ShowLiveLogs $false -DelaySeconds 5
    Save-Shot -FileName 'muse.png'      -ExtraArgs @('--profile', 'muse-default')     -ShowLiveLogs $false -DelaySeconds ($WaitSeconds + 2)
    Save-Shot -FileName 'split.png'     -ExtraArgs @('--split=muse-default,muse-work') -ShowLiveLogs $false -DelaySeconds ($WaitSeconds + 2)
    Save-Shot -FileName 'live-logs.png' -ExtraArgs @('--profile', 'muse-default')     -ShowLiveLogs $true  -DelaySeconds $WaitSeconds
}
finally {
    Stop-MuseDesktop
    if (Test-Path $dataDir) {
        Remove-Item -Path $dataDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($backupDataDir -and (Test-Path $backupDataDir)) {
        Move-Item -Path $backupDataDir -Destination $dataDir -Force
    }
}
