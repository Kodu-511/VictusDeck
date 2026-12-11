# VictusDeck

A small tray app for HP Victus laptops. Thermal profiles, fan mode, refresh rate, battery and memory in one panel.

![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square)
![License: MIT](https://img.shields.io/badge/license-MIT-2EA44F?style=flat-square)

<p align="center">
  <img src="screenshot.png" alt="VictusDeck hub" width="360" />
</p>

No account, no background service, no telemetry. It lives in the system tray and opens with a click.

> Tested on an HP Victus 15-fa1082wm (i5-13420H, RTX 4050). The app needs administrator rights and sends commands to HP firmware, so on other models use it at your own risk.

## Features

| | |
| :--- | :--- |
| Thermal profile | Default, Performance or Quiet |
| Fan mode | Firmware Auto or Max. The BIOS still controls the curve |
| Eco mode | Low-power plan plus Quiet profile, 60 Hz and 30% brightness. Turning it off restores your previous settings |
| Refresh rate | Switch between 60 Hz and the panel's highest rate |
| Battery | Charge, estimated health and a recent drain graph |
| Memory | Free and total RAM, plus a standby memory flush |
| Shortcuts | OMEN key, tray menu |

## Install

Requires Windows 10 or 11 with .NET Framework (included with Windows) and administrator rights. No packages or Visual Studio needed.

```bat
git clone https://github.com/Kodu-511/VictusDeck.git
cd VictusDeck
build.bat
```

`build.bat` compiles `VictusDeck.exe` and launches it. Add `/buildonly` to compile without launching. Left-click the tray icon to open the panel, right-click for quick controls and Exit.

**Start with Windows:** put the folder somewhere permanent, then run `install-autostart.bat` as administrator. It registers a logon task that starts the app five seconds after you sign in. Rerun it if you move the folder.

**Update:** turn Eco off, exit from the tray, rebuild, relaunch.
**Remove:** turn Eco off, exit, run `uninstall-autostart.bat` as administrator, delete the folder. If an Eco session was interrupted, keep `%APPDATA%\VictusDeck` until the app has restored your settings.

## Shortcuts

| Action | Shortcut |
| :--- | :--- |
| Show or hide the panel | OMEN key, or left-click the tray icon |
| Cycle thermal profiles | Ctrl + OMEN key |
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
