# Contributing

I welcome fixes, docs and reports from other Victus models. Keep changes small.

## Build and check

- Run `build.bat /buildonly` from Command Prompt on Windows.
- Run `.\scripts\verify.ps1` from PowerShell.
- Launch `VictusDeck.exe` and open its tray icon.
- Disable Eco and exit from the tray before replacing the executable.

## Model reports and pull requests

- Include your exact model, CPU/GPU, BIOS version and Windows build.
- Say which app commit you used and whether you tested on AC or battery.
- List what worked, what failed and what you didn't test; include exact errors.
- Leave out serial numbers and other personal details.
- Keep PRs focused and describe how you checked the change.
- Don't assume another model takes the same firmware commands.
- Don't commit `.exe` files. Contributions use the [MIT license](LICENSE).

## Release notes

Before pushing a version tag, add the version at the top of [RELEASE_NOTES.md](RELEASE_NOTES.md) with a `### What's new` section. Update the README download name and release link. Use the new version's entry for the GitHub release.
