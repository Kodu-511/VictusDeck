# VictusDeck

A small Windows tray app for HP Victus profiles, fans, display and system status.

![Windows](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square) [![MIT](https://img.shields.io/badge/license-MIT-2EA44F?style=flat-square)](LICENSE)

<img src="screenshot.png" alt="VictusDeck control hub" width="360" />

## What it does

- Thermal profiles: Default, Performance and Quiet.
- Fan mode: Auto or Max. The BIOS still controls the fan curve.
- Eco mode: a temporary power plan with lower CPU limits, Quiet, 60 Hz and lower brightness where available; restores captured Windows settings when disabled.
- Display: switch between 60 Hz and the highest available refresh rate at your current resolution.
- Battery: charge and estimated health. Battery watts show "unavailable" on my laptop.
- Memory: free and total RAM, plus a standby memory flush. Windows can refill the cache afterward.
- Tray icon, quick controls and OMEN-key shortcuts where the firmware exposes them.

## Install

Requirements: Windows 10/11, .NET Framework (included with Windows), and admin rights.

1. Clone this repo or use **Code > Download ZIP** and extract it.
2. Run `build.bat` to compile and launch `VictusDeck.exe`. Accept the admin prompt.
3. Left-click the tray icon to open the hub; right-click it for quick controls and Exit.

Use `build.bat /buildonly` to compile without launching. Disable Eco and exit the app before rebuilding.
For Windows startup, keep the folder in a permanent location and run `install-autostart.bat` as administrator. Rerun it if you move the folder.

## Shortcuts

| Action | Shortcut |
| :--- | :--- |
| Show or hide the hub | OMEN key, or left-click the tray icon |
| Cycle thermal profiles | Ctrl + OMEN key |
| Toggle Eco | Ctrl + Shift + OMEN key |
| Open quick controls | Right-click the tray icon |

OMEN-key shortcuts depend on HP's firmware events and aren't tested on my laptop yet.

## Compatibility

I've tested fans, thermal profiles, memory flush and refresh-rate switching on one machine: **HP Victus 15-fa1082wm (i5-13420H, RTX 4050)**.
This app needs admin rights and sends commands to HP firmware; other models might not work, so use it at your own risk.
Eco, OMEN-key shortcuts, battery watts and startup after a fresh logon are not tested; see [compatibility details](docs/COMPATIBILITY.md) or open a [model report](https://github.com/Kodu-511/VictusDeck/issues/new?template=model_compatibility.yml).

I'd like to support more Victus models as I can test them. See [CONTRIBUTING.md](CONTRIBUTING.md) if you want to help.

## Troubleshooting

- No window: check Windows' hidden tray icons and click the VictusDeck icon.
- A control is greyed out or returns an error: your model or BIOS may not expose it.
- Flush Memory privilege error: Windows must grant the "Profile single process" right; admin access alone may not include it.

## Update or remove

To update, disable Eco, exit from the tray and replace or rebuild the app.
To remove, disable Eco, exit and run `uninstall-autostart.bat` as admin before deleting the folder; keep `%APPDATA%\VictusDeck` until any interrupted Eco session is recovered.

## Origin

I tried marka87's [VictusControl](https://github.com/marka87/VictusControl) on my Victus 15, but the controls I needed didn't work on my setup.
I built on that code to make VictusDeck for my laptop.

## License

[MIT](LICENSE). Not affiliated with HP.
