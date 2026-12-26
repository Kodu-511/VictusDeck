# Release notes

## v1.1

### What's new

- Thermal Profile and Eco now require an HP board identified as 8BB1 or 88F9. Other boards retain fan control and Windows settings recovery.
- Exiting from the tray requests Auto if you selected Max. If the request fails, VictusDeck stays open so you can retry.
- Eco restores the last thermal profile requested in VictusDeck, including after an interruption. It uses Default if you haven't selected a profile this session.
- A question mark in the panel and an “unconfirmed” label in the tray indicate that the firmware accepted a request but VictusDeck can't verify the hardware response.
- Displays with a maximum refresh rate of 60 Hz now show one 60 Hz option.
- A user reported that all features worked on a Victus 16-d0xxx with board 88F9 and an RTX 3050 Ti. The README also updates the OMEN Gaming Hub memory comparison.

### Install or update

Download `VictusDeck-v1.1-win.zip` and extract it to a permanent folder. For an update, turn off Eco and exit from the tray before replacing the files. Run `VictusDeck.exe` as administrator. The executable is unsigned.

Compare the ZIP's SHA-256 hash with `VictusDeck-v1.1-win.zip.sha256.txt`.

## v0.1.0

### What's new

The first public release introduced thermal profiles, Auto and Max fan modes, Eco, refresh rate switching, battery monitoring, memory flushing, OMEN key shortcuts and optional startup with Windows.
