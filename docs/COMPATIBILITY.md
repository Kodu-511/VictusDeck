# Compatibility

## Tested hardware

| Model | CPU / GPU | BIOS / Windows |
| :--- | :--- | :--- |
| HP Victus 15-fa1082wm | Intel Core i5-13420H / NVIDIA RTX 4050 | BIOS not recorded / Windows 11 |

## Feature status on the 15-fa1082wm

| Feature | Status |
| :--- | :--- |
| Fan mode (Auto / Max) | Verified |
| Thermal profiles (Default / Performance / Quiet) | Verified |
| Refresh rate switch | Verified |
| Memory flush | Verified |
| Eco mode (enable, restore, recovery) | Verified |
| OMEN key shortcuts | Verified |
| Battery charge and health | Verified |
| Battery power draw and drain graph | Available on battery; power draw shows "unavailable" while plugged in |
| Start with Windows | Verified |

Other Victus models are untested. Controls can differ by model and BIOS, and a command being accepted by the firmware doesn't guarantee the hardware responded.

## How it works

Thermal and fan requests go through HP's BIOS WMI interface (`root\wmi`, `hpqBIntM` / `hpqBDataIn`). The same commands are sent on every model, with no per-model detection yet.

- Fans: firmware Auto or Max only, no RPM targets or custom curves.
- Refresh rate: uses the modes Windows lists for the current resolution.
- Brightness and battery details: depend on optional WMI classes.
- OMEN key: depends on `hpqBEvnt` EventID 29.

## Adding your model

Open a [compatibility report](https://github.com/Kodu-511/VictusDeck/issues/new?template=model_compatibility.yml) and include:

- model, BIOS version and Windows build
- the controls you tried and what actually happened
- exact error messages

Only test controls you're comfortable with, and put your settings back afterwards. Leave out serial numbers and personal details.
