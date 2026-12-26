# Compatibility

## Tested hardware

| Model | CPU / GPU | BIOS / Windows |
| :--- | :--- | :--- |
| HP Victus 15-fa1082wm (board 8BB1) | Intel Core i5-13420H / NVIDIA RTX 4050 | BIOS not recorded / Windows 11 |
| HP Victus 16-d0xxx (board 88F9) | CPU unknown / NVIDIA RTX 3050 Ti | BIOS and Windows build unknown |

## User report for the 16-d0xxx

One user tested every feature on this laptop and reported that all worked. The report covers one configuration in the 16-d0xxx series. The exact model suffix, app version and power source were not recorded.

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

Controls can differ by model and BIOS, and a command being accepted by the firmware doesn't guarantee the hardware responded.

## How it works

Thermal and fan requests go through HP's BIOS WMI interface (`root\wmi`, `hpqBIntM` / `hpqBDataIn`). VictusDeck reads the baseboard manufacturer and product from the Windows BIOS registry. Only HP boards 8BB1 and 88F9 can send thermal profile commands or start Eco. Other boards can still use fan control and recover Windows settings from an interrupted Eco session. A question mark flags a firmware request whose effect is unconfirmed.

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
