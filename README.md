# War Tripod for Unturned

A 40 m walking tripod for Unturned, inspired by *War of the Worlds*. One version you drive, one is an AI that climbs out of the ground in a lightning storm and hunts.

**This is the source code, not a ready-to-play download.** The 3D model and the horn sound belong to other people, so they are not included, and the mod cannot be built without your own replacements. See [CREDITS.md](CREDITS.md).

## Features

- Two heat-rays; head and arms follow the driver's aim
- An invisible force field round the whole machine that ripples when hit and fails when its power is gone
- Tentacles that grab players and carry them in baskets
- Storm, lightning and a climb out of the ground before the AI attacks
- It patrols, hunts by sight and sound, and tries to grab whoever shoots it before it uses the rays
- Its feet crush zombies and players and destroy vehicles, and it topples when destroyed

## Two versions

| | IDs | What it needs |
|---|---|---|
| Unity only | 61330 AI, 61331 piloted | Just the mod files |
| Plugin | 61340 AI, 61341 piloted | Mod files and a server with RocketMod |

The plugin version adds a counted shield, smarter senses, up to four captives, invasions, rewards and settings. Its commands, keys, permissions and all settings are in [Plugin/GUIDE.txt](Plugin/GUIDE.txt).

## Driving

| Key | Action |
|---|---|
| Left click | Heat-rays |
| Right click | Tentacle grab |
| Left Ctrl | Crouch or stand up |
| Shift | Run |
| O (vehicle lock key) | Horn |

## What is where

| Folder | Contents |
|---|---|
| `Plugin/Source` | The RocketMod plugin (C#) |
| `Plugin/Test` | Automatic test that plays against the AI with simulated players on a local server |
| `UnityProject/Assets/Editor` | Scripts that build both versions of the mod |
| `UnityProject/Assets/Dev` | Play tests inside Unity |
| `UnityProject/Assets/Unturned` | Small stand-ins for the game's components, only for the editor |
| `UnityProject/Assets/Tripod` | Shaders, effect textures, sounds, walk data |
| `tools` | Blender and Python scripts for the skeleton, animations, mesh repair, textures and sound mixes |

## Building

The scripts run in Git Bash on Windows and expect Unity 2022.3.62f3 and the Unturned dedicated server (U3DS, with its Rocket module) in their default folders. Change the paths at the top of the scripts if yours differ.

- **Plugin only:** `Plugin/build.sh` writes `Plugin/Bin/WarTripod.dll`.
- **Mod files:** these need `WarTripod.fbx`, `TripodPilot.fbx` and the `Tripod_Top` textures in `UnityProject/Assets/Tripod/Art`, and `Horn.wav` in `UnityProject/Assets/Tripod/Audio`. `tools/rig.py` was written for one specific model, so another one needs changes there. Then run `./build.sh TripodMod.Batch` (Unity only) or `./build.sh TripodMod.BatchPlugin`.

## Status

The automatic tests pass for both versions. The latest changes have not been tried with real players on a server yet.
