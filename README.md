<h1 align="center">VictusDeck</h1>

<p align="center">Performance, cooling, and system status.<br>One compact tray app for your HP Victus.</p>

<p align="center">
  <img alt="Platform: Windows" src="https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square" />
  <img alt="Language: C Sharp" src="https://img.shields.io/badge/language-C%23-68217A?style=flat-square" />
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-2EA44F?style=flat-square" /></a>
  <a href="https://github.com/Kodu-511/VictusDeck/actions/workflows/build.yml"><img alt="Windows build" src="https://github.com/Kodu-511/VictusDeck/actions/workflows/build.yml/badge.svg" /></a>
</p>

<p align="center">
  <a href="#get-started">Get started</a> ·
  <a href="#controls">Controls</a> ·
  <a href="#compatibility">Compatibility</a> ·
  <a href="#roadmap">Roadmap</a> ·
  <a href="CONTRIBUTING.md">Contribute</a>
</p>

---

VictusDeck brings thermal profiles, firmware fan modes, display refresh rate, and battery and memory information into a small Windows control hub. It runs in the system tray, with no account, separate Windows service, or telemetry in the app.

<p align="center">
  <img src="screenshot.png" alt="Hub showing Eco mode, thermal profiles, fan modes, refresh rate, battery health, and available memory" width="360" />
</p>

<p align="center"><sub>Actual hub screenshot, captured before the VictusDeck rename. Options and readings vary by laptop.</sub></p>

> **User-tested on HP Victus 15-fa1082wm** · Intel Core i5-13420H · NVIDIA RTX 4050.<br>
> The owner reports working fan controls, all thermal profiles, memory flush, and refresh-rate switching. Other models need feature-by-feature verification.

## Controls

| Control | What it does |
| :--- | :--- |
| **Thermal profiles** | Requests Default, Performance, or Quiet through HP's firmware interface. |
| **Fans** | Requests firmware Auto or Max Fan. Fan curves and speeds remain controlled by the BIOS. |
| **Eco mode** | Uses a temporary power plan with lower CPU limits, then requests Quiet, 60 Hz, and 30% built-in display brightness where supported. Disabling it restores captured Windows power and display settings. |
| **Display** | Switches between 60 Hz and the highest enumerated refresh rate at the current resolution, after Windows validates the mode. |
| **Battery** | Shows charge, estimated capacity health, available charging/discharging watts, and a recent drain graph. |
| **Memory** | Shows available and total RAM. Flush Memory requests a Windows standby-list purge and reports the change in available memory. |
| **Quick access** | Opens from the tray, offers a right-click control menu, and supports dedicated OMEN-key shortcuts where available. |

Battery health is an estimate based on reported capacities. Missing battery-rate data is shown as unavailable. A memory purge does not guarantee a performance improvement; Windows can refill the cache as needed.

## Get started

### Requirements

- Windows with .NET Framework and its C# compiler installed. The app targets the Windows 10/11 desktop environment.
- An HP Victus exposing the required HP BIOS WMI interfaces for thermal and fan controls. Other features have their own Windows and hardware requirements.
- Administrator approval when launching the app or configuring startup.

### Build from source

This first public version is distributed as source. A packaged download is planned after further verification.

1. Clone this repository, or choose **Code → Download ZIP** and extract it:

   ```bat
   git clone https://github.com/Kodu-511/VictusDeck.git
   cd VictusDeck
   ```

2. Run **build.bat**. It compiles **VictusDeck.exe** and launches it; Windows requests administrator approval.
3. Left-click the tray icon to open the hub. Right-click it for quick controls and **Exit**.

To compile without launching the app, run this from Command Prompt:

```bat
build.bat /buildonly
```

No NuGet packages or Visual Studio project are required. The build script checks the standard .NET Framework compiler locations and reports an error if it is missing. Disable Eco and exit a running copy before rebuilding its executable; the build script does not forcibly terminate the app.

### Start with Windows

Keep the app folder in a permanent location, then right-click **install-autostart.bat → Run as administrator**. It registers a current-user task named `VictusDeck`, starts five seconds after logon, and allows operation on battery power.

If you move the folder, rerun the installer to update its path. It replaces startup entries from the previous app name after registering the new task.

### Update or remove

- **Update:** disable Eco, choose **Exit** from the tray menu, replace or rebuild the app, and launch the new version. Rerun the startup installer if the folder moved.
- **Remove:** disable Eco, exit, run **uninstall-autostart.bat** as administrator, then delete the app folder. The optional recovery folder is `%APPDATA%\VictusDeck`; retain it until any interrupted Eco session has been recovered.

## Shortcuts

| Action | Shortcut |
| :--- | :--- |
| Show or hide the hub | OMEN key, or left-click the tray icon |
| Cycle thermal profiles | Ctrl + OMEN key |
| Toggle Eco | Ctrl + Shift + OMEN key |
| Open quick controls | Right-click the tray icon |

Keyboard shortcuts require HP's `hpqBEvnt` event with EventID 29. If that event is unavailable on your model, use the tray controls.

## Compatibility

The [compatibility guide](docs/COMPATIBILITY.md) records results separately for each feature. Current evidence covers the owner's **15-fa1082wm**; the BIOS version, Windows build, and broader-model testing still need to be recorded.

VictusDeck currently uses a shared HP BIOS WMI implementation. It does not yet have a verified per-model capability system, and firmware acceptance of a request does not by itself confirm the resulting hardware behavior.

**Help add your model:** open a [Model compatibility report](https://github.com/Kodu-511/VictusDeck/issues/new?template=model_compatibility.yml). Include the exact model family, BIOS version, Windows build, app commit, and observed results. Please omit serial numbers and personal identifiers. Reports of unsupported features are useful too.

## Troubleshooting

<details>
<summary><strong>No window appeared when I launched the app</strong></summary>

VictusDeck starts in the system tray. Check Windows' hidden tray icons and left-click its icon. Exit an older copy first: concurrent copies are prevented from controlling the same hardware.

</details>

<details>
<summary><strong>A thermal or fan control is unavailable</strong></summary>

The WMI class, firmware command, or permissions may be unavailable on your model. Note the exact message and your model/BIOS in a compatibility report. Observe the actual response to each control; repeated successful return codes do not establish support. Avoid simultaneous changes from other hardware-control utilities when testing.

</details>

<details>
<summary><strong>Battery values or a refresh-rate option are missing</strong></summary>

Battery data depends on values exposed by the battery firmware and Windows. Refresh-rate choices depend on the modes Windows enumerates at the current resolution. Missing values and unsupported modes are reported rather than assumed to work.

</details>

<details>
<summary><strong>Flush Memory reports a privilege error</strong></summary>

Windows must assign the process the <code>Profile single process</code> privilege. Administrator access alone may not include it. The app reports failure when that right is unavailable.

</details>

<details>
<summary><strong>An Eco operation was interrupted</strong></summary>

Relaunch VictusDeck and check its recovery status. Eco writes a recovery record before activating its temporary plan and attempts to restore the previous power/display settings on startup. Records from the previous app name are migrated when needed. If restoration fails, retain the recovery file and include the error in a bug report.

</details>

## Roadmap

- [ ] Collect reproducible compatibility reports across Victus model families.
- [ ] Detect model and firmware capabilities before enabling hardware-specific controls.
- [ ] Separate model-specific behavior from the shared interface as evidence requires.
- [ ] Expand verified fan, thermal, display, and OMEN-key support feature by feature.
- [ ] Establish hardware regression checks and publish versioned app packages.

These are planned directions, not promises of support for a specific model or a release date.

## Contributing and checks

Compatibility reports, focused fixes, documentation, and testing all help. Read [CONTRIBUTING.md](CONTRIBUTING.md) for the workflow and hardware verification expectations.

Run the automated checks from PowerShell:

```powershell
.\scripts\verify.ps1
```

The [Windows build workflow](https://github.com/Kodu-511/VictusDeck/actions/workflows/build.yml) compiles the app and runs read-only checks for battery parsing, power-plan identifiers, tray-icon creation, Windows memory readings, the manifest, and local documentation links. These checks do not change firmware, power plans, display modes, or standby memory. They do not certify hardware-control behavior.

The app currently lives in [`VictusDeck.cs`](VictusDeck.cs). Keep hardware behavior changes separate from visual and documentation updates.

## Origins and license

VictusDeck started after I tried [VictusControl](https://github.com/marka87/VictusControl) on my Victus 15 and found that only its lighting controls worked on my setup. I built on that code to focus on the controls my laptop needed: thermal profiles, fans, refresh rate, and system status. VictusDeck is maintained as a standalone project.

Released under the [MIT license](LICENSE), with the original copyright notice retained. This is a community project, independent of HP.
