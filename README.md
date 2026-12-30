<div align="center">

<img src="Assets/appicon.png" alt="Muse Desktop Logo" width="96" height="96" />

<h1>Muse Desktop (v1.0.0)</h1>

<p><strong>Portable Multi-Account Launcher &amp; Windows Desktop Client for Muse</strong><br />
Built with <strong>.NET 10</strong> + <strong>Avalonia UI 12</strong> + <strong>WebView2</strong> &middot; Styled with Zed-Inspired GitHub Dark UI &amp; IoskeleyMono</p>

<p>
  <a href="https://github.com/aozora-kenzu/Muse-Desktop/actions/workflows/ci.yml"><img src="https://badges.botsec.dev/github/actions/workflow/status/aozora-kenzu/Muse-Desktop/ci.yml?logo=githubactions&amp;logoColor=white" alt="CI" /></a>
  <a href="https://github.com/aozora-kenzu/Muse-Desktop/actions/workflows/release.yml"><img src="https://badges.botsec.dev/github/actions/workflow/status/aozora-kenzu/Muse-Desktop/release.yml?logo=githubactions&amp;label=release&amp;logoColor=white" alt="Release build" /></a>
  <a href="https://github.com/aozora-kenzu/Muse-Desktop/releases"><img src="https://badges.botsec.dev/github/v/release/aozora-kenzu/Muse-Desktop?logo=github&amp;logoColor=white" alt="Release" /></a>
  <a href="https://github.com/aozora-kenzu/Muse-Desktop/commits/main"><img src="https://badges.botsec.dev/github/last-commit/aozora-kenzu/Muse-Desktop?logo=github&amp;logoColor=white" alt="Last commit" /></a>
</p>

<p>
  <a href="LICENSE"><img src="https://badges.botsec.dev/github/license/aozora-kenzu/Muse-Desktop?logo=github&amp;logoColor=white" alt="License" /></a>
  <a href="https://github.com/aozora-kenzu/Muse-Desktop/releases"><img src="https://badges.botsec.dev/github/downloads/aozora-kenzu/Muse-Desktop/total?logo=github&amp;logoColor=white" alt="Total downloads" /></a>
  <img src="https://badges.botsec.dev/badge/Windows-10%2F11-0078D4" alt="Windows 10/11" />
  <img src="https://badges.botsec.dev/badge/.NET-10-512BD4?logo=dotnet&amp;logoColor=white" alt=".NET 10" />
  <img src="https://badges.botsec.dev/badge/Avalonia-12.2-3fb950?logo=avaloniaui&amp;logoColor=white" alt="Avalonia 12.2" />
</p>

<p>
  <a href="https://t.me/AozoraKZ"><img src="https://badges.botsec.dev/badge/Telegram-2CA5E0?logo=telegram&amp;logoColor=white" alt="Telegram" /></a>
  <a href="mailto:aozora@botsec.dev"><img src="https://badges.botsec.dev/badge/Email-D14836?logo=gmail&amp;logoColor=white" alt="Email" /></a>
  <a href="https://akzhub.dev"><img src="https://badges.botsec.dev/badge/Website-58a6ff?logo=googlechrome&amp;logoColor=white" alt="Website" /></a>
</p>

<br />

<img src="docs/screenshots/launcher.png" alt="Muse Desktop Launcher" width="860" />

</div>

---

> [!IMPORTANT]
> **Unofficial Application Disclaimer:** **Muse Desktop** is an **unofficial**, independent, open-source third-party desktop wrapper and multi-account launcher. It is **not affiliated with, endorsed by, sponsored by, or officially connected to Muse AI (`muse.ai`) or Meta Platforms, Inc.** All product names, logos, and trademarks (`Muse`, `Muse AI`, `Meta`) belong to their respective owners.

## Overview

**Muse Desktop** is a portable, single-file Windows multi-account Launcher and desktop client dedicated to **`muse.ai`**, built with **.NET 10**, **Avalonia UI 12**, and **Microsoft Edge WebView2**.

Create and run unlimited isolated **Muse** accounts simultaneously — each backed by its own `CoreWebView2Environment` folder under `data/profiles/<id>/`. Open accounts in independent windows with distinct taskbar icons, pair any two Muse accounts side by side in **Split Workspace**, reorder account cards via mouse drag-and-drop, and keep smooth thinking/streaming animations even when Windows *Animation effects* is turned Off via built-in CDP emulation.

All application settings, profile metadata, browser profiles, downloads, updates, and daily logs stay strictly inside a local `data/` directory beside `MuseDesktop.exe` — zero installer required.

## Screenshots

| Muse Desktop Launcher | Muse Workspace |
|---|---|
| ![Muse Desktop Launcher](docs/screenshots/launcher.png) | ![Muse Workspace](docs/screenshots/muse.png) |

| Split Workspace (Dual Muse) | Collapsible Live Logs |
|---|---|
| ![Split Workspace](docs/screenshots/split.png) | ![Collapsible Live Logs](docs/screenshots/live-logs.png) |

## Highlights

- **Built-in Multi-Account Launcher (`Muse Desktop Launcher`)** — Manage unlimited isolated **Muse** accounts from a single executable: add accounts (`+ Add Account`), customize names and accent badge colors, drag and drop account cards vertically to reorder them (persisted in `data/profiles.json`), filter by `All` / `Running` / `Idle`, inspect live `Running` / `Idle` status, clear individual sessions, or delete idle profiles cleanly (with deferred cleanup if WebView2 locks files).
- **Multi-Window Isolation, Separate Taskbar Icons & Split Workspace** — Launch multiple Muse accounts simultaneously in independent windows with distinct Windows Taskbar buttons (`AppUserModelID`) and dynamically rendered **Muse** logos inside a thin circular badge-colored ring on a transparent background (while the Launcher keeps the main app icon), or pair any two distinct Muse accounts side by side in a single **Split Workspace** window. Includes per-account zoom persistence and an optional **Open last workspace on startup** toggle.
- **Force Smooth Animations & WebView2 Performance Tuning** — Built-in **WebView2 Performance** controls in the **About** modal: instant **Force smooth animations (override Windows Off)** via CDP `Emulation.setEmulatedMedia` (`prefers-reduced-motion: no-preference`, enabled by default), instant **Reduced motion**, **Sleep inactive tab** (`TrySuspendAsync`), plus startup flags (`--disable-gpu-vsync`, `--enable-gpu-rasterization` + `--enable-zero-copy`, `--disable-direct-composition`), Windows EcoQoS mitigation, and zero foreground DOM polling overhead.
- **Isolated Profiles & Fail-Closed Security** — Dedicated WebView2 user-data folders with strict path-traversal guards, in-app `AuthPopupWindow` for Muse/Google OAuth (with regional Google cookie-propagation routes for Sign in with Google), explicit session-only confirmation modal for camera/microphone on exact `muse.ai` hosts, fail-closed URI scheme filtering (`mailto:`/`tel:` only), and default-browser routing for external links.
- **Profile-Aware System Tray, Per-Window Alerts & Dynamic Windows Toasts** — Dynamic system tray menu listing all Muse accounts and their live running state, per-window background audio alerts (`Assets/mixkit-positive-notification-951.wav`, triggering even when you switch to another Muse Desktop account window or Launcher) paired with clickable **Windows Toast Notifications** labeled by account (e.g., `Muse · Work finished`) featuring each account's dynamic badge-ring logo that focus the exact profile window, plus single-instance CLI/IPC routing (`--launcher`, `--profile <id>`, `--split <id1>,<id2>`).
- **Resilient Runtime & Verified Self-Updater** — Automatic detection for missing Microsoft Edge WebView2 Runtime with an Evergreen Bootstrapper download & Retry card, crash-loop-safe process recovery, collapsible **Live Logs** drawer (`Ctrl+L`) with secret redaction, global hotkey (`Ctrl+Alt+M`), and fail-closed SHA-256 **Update & Restart** self-updater via `aozora-kenzu/Muse-Desktop` GitHub Releases.

### CLI Arguments & Shortcuts

```powershell
# Open or focus the Launcher dashboard
.\MuseDesktop.exe --launcher

# Launch or focus a specific Muse account profile
.\MuseDesktop.exe --profile muse-default

# Launch or focus two Muse accounts side by side in Split Workspace
.\MuseDesktop.exe --split=muse-default,muse-work-a1b2c3
```

| Shortcut | Action |
|---|---|
| `Ctrl+1` / `Ctrl+2` | Focus Primary / Secondary pane in a workspace |
| `Ctrl+R` | Reload active pane |
| `Ctrl+L` | Toggle collapsible Live Logs drawer |
| `Ctrl+Q` | Close all workspaces and exit Muse Desktop |
| `Ctrl+Alt+M` | Global show / hide hotkey |

## Portable Setup & Directory Layout

Prerequisites: Windows 10 (1903+) / Windows 11 (x64) with Microsoft Edge WebView2 Runtime (preinstalled on Windows 11 and most Windows 10 systems; if missing, Muse Desktop displays a built-in download prompt and Retry button).

Download `MuseDesktop.exe` (or the portable `.zip`) from [GitHub Releases](https://github.com/aozora-kenzu/Muse-Desktop/releases), place it in any writable folder, and run `MuseDesktop.exe`.

```text
Muse-Desktop/
|-- MuseDesktop.exe
|-- MuseDesktop.exe.sha256
`-- data/
    |-- profiles.json                # Multi-account registry (IDs, names, colors, order, zoom, last-used)
    |-- settings.json
    |-- window-state.json
    |-- downloads/
    |-- icons/                       # Dynamic split-workspace taskbar .ico & toast PNG logos
    |-- logs/
    |-- updates/
    `-- profiles/
        |-- muse/                    # Default Muse account
        `-- muse-work-a1b2c3/        # Additional isolated Muse accounts (+ taskbar.ico)
```

## Build, Test & Publish from Source

Prerequisites: **.NET 10 SDK** on Windows x64.

```bat
build.bat --no-pause
```

`build.bat` runs `scripts/publish.ps1`, executes all unit tests, publishes the self-contained single-file `win-x64` binary into `dist\win-x64\`, strips `.pdb`/`.xml` artifacts, and writes `MuseDesktop.exe.sha256`.

Manual commands:

```powershell
dotnet test MuseDesktop.slnx -c Release --nologo
.\scripts\publish.ps1 -Configuration Release -Runtime win-x64
```

## Solution Architecture

```text
Muse-Desktop/
|-- build.bat
|-- MuseDesktop.slnx
|-- Assets/
|   `-- appicon.png
|-- scripts/
|   |-- capture-screenshots.ps1
|   |-- generate-icon.ps1
|   `-- publish.ps1
|-- src/
|   |-- MuseDesktop.Core/           # PortablePaths, AccountProfile, ProfileStore, TaskbarIdentityHelper, LaunchArgumentParser, WebView2ArgumentsBuilder, UpdateService
|   `-- MuseDesktop.App/            # Avalonia 12 Launcher & WorkspaceWindow, AppShellCoordinator, ProfileIconGenerator, TaskbarIdentityService, WebView2Host, Tray/Toast/IPC
|-- tests/
|   `-- MuseDesktop.Core.Tests/     # xUnit core test suite
|-- docs/
|   `-- screenshots/
`-- .github/
    `-- workflows/
        |-- ci.yml
        `-- release.yml
```

## Support & Links

- Developer: Aozora Kenzu
- Organization: AKZ Team
- Email: [aozora@botsec.dev](mailto:aozora@botsec.dev)
- Website: [akzhub.dev](https://akzhub.dev)
- Telegram: [@AozoraKZ](https://t.me/AozoraKZ)
- Repository: [github.com/aozora-kenzu/Muse-Desktop](https://github.com/aozora-kenzu/Muse-Desktop)

## Disclaimer

**Muse Desktop** is an **unofficial** third-party desktop client created by the community. It is **not an official product of, nor affiliated with, endorsed by, or sponsored by Muse AI (`muse.ai`) or Meta Platforms, Inc.**

This application simply hosts the official web interface (`https://muse.ai`) inside isolated local Microsoft Edge WebView2 profiles on your computer. All trademarks, logos, brand names, and web content belong to their respective owners (`Meta Platforms, Inc.` / `Muse AI`).

## License

MIT License (Copyright © 2026 Aozora Kenzu / AKZ Team). See [LICENSE](LICENSE).
