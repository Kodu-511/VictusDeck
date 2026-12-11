# Model compatibility

VictusDeck aims to support more HP Victus models over time. This page records current evidence; it is not a blanket compatibility claim for a model family.

## Reported hardware

| Model | CPU / GPU | BIOS / Windows | Evidence |
| :--- | :--- | :--- | :--- |
| HP Victus 15-fa1082wm | Intel Core i5-13420H / NVIDIA RTX 4050 | Not yet recorded | Project owner's manual report; see the feature table below. |

The initial report covers the owner's working build supplied for the first public repository. BIOS version, Windows build, and the exact test commit still need to be recorded for a reproducible compatibility entry.

## Feature status

| Feature | 15-fa1082wm | Evidence / limits |
| :--- | :--- | :--- |
| Firmware Auto / Max Fan | User-reported working | Owner confirms fan controls work. AC/battery-specific checks are not yet recorded. |
| Default / Performance / Quiet | User-reported working | Owner confirms all profiles work. Firmware continues to control thermal behavior. |
| Refresh-rate toggle | User-reported working | Owner confirms switching works; available modes depend on the panel and current resolution. |
| Standby memory purge | User-reported working | Owner confirms memory flush works. This does not establish a performance benefit. |
| Battery charge / health | Not independently verified | The supplied hub screenshot shows charge and health values. |
| Battery watts / drain history | Not verified | The supplied screenshot reports the battery rate as unavailable. |
| Eco activation / restoration / recovery | Not verified | Not included in the owner's confirmed feature list. |
| OMEN-key shortcuts | Not verified | Not included in the owner's confirmed feature list. |
| Automatic Windows startup | Task configured on the owner's PC | A `VictusDeck` logon task was registered; a fresh-logon test has not been recorded. |
| Other Victus models | Not verified | Compatibility reports welcome. |

**User-reported working** means someone has observed the feature on that machine. It does not mean that every unit, BIOS version, or power state has been tested.

## Current implementation

The app uses a shared HP BIOS WMI path (`root\wmi`, `hpqBIntM` / `hpqBDataIn`) for thermal and fan requests. It does not yet select a verified command set from a per-model capability registry.

- Auto and Max Fan use firmware modes, not arbitrary RPM targets or custom fan curves.
- Thermal requests use Default, Performance, and HP Quiet/Cool values.
- Refresh-rate changes depend on modes enumerated and validated by Windows.
- Built-in display brightness and battery telemetry depend on optional WMI classes.
- OMEN-key shortcuts depend on `hpqBEvnt` EventID 29.

Unsupported features may report errors or missing values. Do not interpret a command's return code as proof that the hardware changed as intended.

## Add a report

Open an issue using **Model compatibility report** and test only the controls you are comfortable using on your machine. Include the model, BIOS, Windows build, app commit, power source, exact messages, and observed results. Return to your original settings when finished.

Do not include serial numbers, product keys, complete diagnostic dumps, or other personal identifiers. Multiple reports for the same model with different BIOS versions are useful.

## Planned support work

1. Collect reproducible results across models and BIOS versions.
2. Add model detection and feature capability checks.
3. Isolate verified model-specific commands where the evidence requires them.
4. Disable or clearly label unverified controls instead of assuming support.
5. Maintain per-feature regression records as support expands.

No specific additional model or delivery date is promised yet.
