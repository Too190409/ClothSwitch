# ClothSwitch

GTA V Single Player clothing toggle script for ScriptHookVDotNet 3.

## Radial wheel controls
- F6: open/close the radial wheel
- Move the mouse: point at a clothing category
- Left click: toggle the pointed category
- Esc: close the wheel

There are no Up/Down navigation controls.

## Installation
1. Copy `ClothSwitch.dll` into `GTA V/scripts/`.
2. Copy `ClothSwitch.ini` into `GTA V/scripts/`.
3. Keep the `Textures` folder beside the DLL/package for the supplied customizable icon source assets.

## Configuration
Edit `ClothSwitch.ini` to change the toggle/close keys, wheel center, radius, item dimensions, and status text.

## Notes
The radial interaction and clothing toggles are implemented in the script. The current wheel draws native GTA text labels; loading user image files as in-game sprites is not implemented yet, so the supplied texture source files are not presented as active in-game icons.
