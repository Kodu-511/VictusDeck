# VictusDeck

A small tray app for HP Victus laptops. Thermal profiles, fan mode, refresh rate, battery and memory in one panel.

![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square)
![License: MIT](https://img.shields.io/badge/license-MIT-2EA44F?style=flat-square)

<p align="center">
  <img src="screenshot.png" alt="VictusDeck hub" width="360" />
</p>

No account, no background service, no telemetry. It lives in the system tray and opens with a click.

> Tested on an HP Victus 15-fa1082wm (i5-13420H, RTX 4050). The app needs administrator rights and sends commands to HP firmware, so on other models use it at your own risk.

## Download

Get the latest zip from the [Releases page](https://github.com/Kodu-511/VictusDeck/releases/latest).

1. Download `VictusDeck-v0.1.0-win.zip` and extract it somewhere permanent.
2. Run `VictusDeck.exe` and accept the administrator prompt.
3. Left-click the tray icon to open the panel.

The exe isn't code-signed yet, so Windows may show "Windows protected your PC". Click **More info**, then **Run anyway**. Each release lists a SHA-256 checksum, and the full source is in this repo if you'd rather build it yourself.

## Why use this instead of OMEN Gaming Hub

OMEN Gaming Hub is a full gaming platform. VictusDeck does the few things you actually need on a Victus and nothing else.

| | VictusDeck | OMEN Gaming Hub |
| :--- | :--- | :--- |
| Memory | About 20 to 40 MB | Around 500 MB or more across its background processes, and users report single helpers growing past 1 GB |
| Telemetry and data | None. No network code, no account, no data collection | Collects device and usage data, plus optional cloud sync, social, streaming and advertising features. See [HP's privacy statement](https://www.hp.com/us-en/privacy/omen-gaming-hub.html) |
| Monitoring | None. No CPU or GPU temperature or usage stats, since the NVIDIA app or RTSS already cover that | Built-in system vitals and overlays |
| Extras | None | Game library, streaming, rewards, AI optimization, peripheral and lighting management |
| Install | One small exe built from source | Microsoft Store app |
| Controls | Thermal profile, fan mode, Eco, refresh rate, battery, memory | Those, plus everything above |

VictusDeck is just the essential controls. If all you want is to switch profiles and fan mode without a heavy app running all day, this is the point.

**Recommended:** uninstall OMEN Gaming Hub before using VictusDeck to avoid bugs, since both use the same firmware controls and the OMEN key. Running them together is untested. If you try it, I'd appreciate a [bug report](https://github.com/Kodu-511/VictusDeck/issues/new?template=bug_report.yml) with what you saw.

## Modes

**Thermal profiles**
- **Default:** HP's balanced profile.
- **Performance:** favors speed over noise and temperature.
- **Quiet:** favors lower noise and heat over speed.

The firmware decides the exact limits for each profile.

**Fan mode**
- **Auto:** the BIOS controls the fans.
- **Max:** the fans run at maximum speed. The BIOS still handles everything else.

**Eco mode** is for getting the most out of the battery. Turning it on:
- creates a temporary Windows power plan with the CPU capped at 60% on AC and 50% on battery, and turbo boost off
- switches the thermal profile to Quiet, which also keeps the fans quieter
- drops the refresh rate to 60 Hz
- lowers brightness to 30%

Turning it off restores your previous power plan, refresh rate and brightness.

Other features: battery charge and estimated health with a drain graph, free and total RAM, and a standby memory flush.

## Build from source

Requires Windows 10 or 11 with .NET Framework (included with Windows) and administrator rights. No packages or Visual Studio needed.

```bat
git clone https://github.com/Kodu-511/VictusDeck.git
cd VictusDeck
build.bat
```

`build.bat` compiles `VictusDeck.exe` and launches it. Add `/buildonly` to compile without launching. Left-click the tray icon to open the panel, right-click for quick controls and Exit.

**Start with Windows:** put the folder somewhere permanent, then run `install-autostart.bat` as administrator. It registers a logon task that starts the app five seconds after you sign in. Rerun it if you move the folder. This also works from the extracted release zip.

**Update:** turn Eco off, exit from the tray, rebuild, relaunch. This also works from the extracted release zip.
**Remove:** turn Eco off, exit, run `uninstall-autostart.bat` as administrator, delete the folder. If an Eco session was interrupted, keep `%APPDATA%\VictusDeck` until the app has restored your settings.
## Shortcuts

The OMEN key on your Victus is wired to the app:

| Action | Shortcut |
| :--- | :--- |
| Show or hide the panel | OMEN key, or left-click the tray icon |
| Cycle thermal profiles (Quiet, Default, Performance) | Ctrl + OMEN key |
| Toggle Eco | Ctrl + Shift + OMEN key |
| Quick controls | Right-click the tray icon |

The OMEN key needs HP's `hpqBEvnt` event (EventID 29). If your model doesn't send it, use the tray menu.
## Compatibility

Every feature has been verified on the 15-fa1082wm and nothing else. Other Victus models may behave differently or lack some controls. The full list is in [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md). If you try it on another model, please [open a compatibility report](https://github.com/Kodu-511/VictusDeck/issues/new?template=model_compatibility.yml) with your model, BIOS version, Windows build and what worked.
## Troubleshooting

- **No window appears.** The app starts in the tray. Check the hidden icons and left-click it. Close any older copy first.
- **A control is missing or shows an error.** Your model may not expose that firmware interface. Battery power draw, for example, shows as unavailable on some laptops.
- **Flush Memory fails with a privilege error.** Windows has to grant the process the "Profile single process" right. Run the app as administrator.
## Contributing

Compatibility reports, fixes and docs are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md). Run `scripts\verify.ps1` before opening a pull request.
## Origin

I tried marka87's [VictusControl](https://github.com/marka87/VictusControl) on my Victus 15 and the controls I needed didn't work, so I built on that code to make VictusDeck for this laptop.
## License

[MIT](LICENSE). Not affiliated with HP.
