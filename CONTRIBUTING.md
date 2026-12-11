# Contributing to VictusDeck

Thanks for helping improve VictusDeck. Compatibility reports, documentation fixes, and small, well-tested changes are all welcome.

## Report a problem or a supported model

Use the repository's issue templates. For hardware reports, include:

- Exact model family, such as `15-fa1082wm`, CPU, and GPU.
- BIOS version and Windows version/build.
- VictusDeck commit or release, and whether you were on AC or battery power.
- The individual control you tried, the message shown, and what actually changed.
- Whether another fan, profile, or power-management utility was active.

Do not publish serial numbers, product keys, account names, or complete system-information exports. A firmware command returning success is useful evidence, but observed behavior is needed too. Mark anything you did not test as **not tested**.

## Build locally

1. Clone the repository and open its directory on Windows.
2. Run `build.bat /buildonly` from Command Prompt.
3. Launch `VictusDeck.exe`, accept Windows' administrator prompt, and open its tray icon.

The build uses the .NET Framework C# compiler in the standard Windows locations, the Windows Forms UI library, and Windows WMI. Keep the source compatible with that compiler; there is no NuGet restore step.

Close the app through its tray menu before replacing its executable. Disable Eco first so it can restore the captured power and display settings.

## Make a focused change

1. Open an issue before a substantial feature or a model-specific firmware change.
2. Create a branch from `main`.
3. Keep commits focused: separate UI, hardware behavior, documentation, and build changes.
4. Build the result and explain what you tested in the pull request.
5. Update documentation and the compatibility guide when observable behavior or support changes.

The app currently lives in `VictusDeck.cs`. Avoid adding packages, services, or a new build system for a small change. Do not refactor unrelated code in a hardware fix.

## Hardware changes need evidence

- Do not assume that another Victus family accepts the same firmware command or payload.
- Validate model-specific commands against evidence for that model and BIOS; document their source and observed results.
- Preserve firmware Auto fan control and clear unsupported-feature messages.
- Validate display modes with Windows before applying them.
- Preserve Eco rollback and startup recovery. Keep the user's original power plan intact and use a temporary duplicate.
- Do not silently fall back to a different hardware command when a request fails.

Broader compatibility is planned. Model detection and per-feature capability handling should be introduced with evidence rather than treating every Victus as supported.

## Verification

Every pull request should pass the Windows build workflow. Documentation-only changes should also check local links, images, and any setup commands they change.

For a hardware change, report these manual checks where relevant:

| Area | Check |
| :--- | :--- |
| Hub and tray | App starts, hub opens, menu works, Exit closes it, second launch does not create a competing instance. |
| Thermal and fans | Test the changed control on the stated model; record the observed response and return to the intended default state. |
| Display | Test supported modes and restore the original refresh rate. |
| Eco | Confirm activation, disable/exit restoration, and interrupted-session recovery when the change affects those paths. |
| Telemetry | Check available and unavailable battery values; report RAM as available/total. |
| Startup | Check the executable path and logon task behavior if startup scripts changed. |

CI checks compilation and repository structure. A green check does not certify firmware behavior, and contributors without the relevant hardware should say which checks they could not run.

## License

Contributions are made under the project's [MIT license](LICENSE). Preserve existing copyright and license notices for reused code.
