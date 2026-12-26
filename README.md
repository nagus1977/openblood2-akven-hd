# OpenBlood2 HD

**[Version 2.0.0 · Windows source](https://github.com/nagus1977/openblood2-akven-hd/releases/tag/v2.0.0)** · [Deutsch](README.de.md) · [Scan results](VERIFICATION.md) · [Settings](profiles/README.md) · [41 map checks](docs/LEVELS.md)

Play **Blood II: The Chosen** and **The Nightmare Levels** with Akven’s textures and skins in OpenBlood2. The Windows launcher finds your files, builds the HD archives locally and keeps HD saves in their own profile. The interface is available in English and German.

> **Two unresolved scanner warnings.** The unsigned Windows test build triggered [2/67 on VirusTotal](https://www.virustotal.com/gui/file/2c18d5c8901fc36c30810fedb5eee86179e85703b078e368ac03992e44e8ea39/detection). [Jotti](https://virusscan.jotti.org/en-US/filescanjob/qliujcbqqu) returned 0/13 and Microsoft Defender reported no threats. MetaDefender could not scan it. This release provides source only. Keep security protections enabled. [Read the evidence](VERIFICATION.md).

| Original textures | OpenBlood2 HD |
| --- | --- |
| [![City Hub with original textures](https://github.com/user-attachments/assets/b29c7d9b-3e21-46b8-8445-480ceb2c20af)](https://github.com/user-attachments/assets/b29c7d9b-3e21-46b8-8445-480ceb2c20af) | [![City Hub with Akven’s textures](https://github.com/user-attachments/assets/88a820c9-566c-42a3-8b8f-cedb45de8ad4)](https://github.com/user-attachments/assets/88a820c9-566c-42a3-8b8f-cedb45de8ad4) |

Open either City Hub capture at full size. Compare the floor, the bars on the left and the lettering on the wall. Both views use the same camera.

## What you need

- **Blood II 2.1** with `BLOOD2.REZ`, `BLOOD2P.REZ`, `BLOOD2P2.REZ` and `SOUND.REZ`. The expansion also needs `BLOOD2NM.REZ`. Steam was tested on Windows 11 x64. GOG paths are searched, but the GOG edition remains untested.
- **[OpenBlood2 0.7.0 for Windows x64](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0)** in a separate folder containing the port’s `blood2.exe` and `BUILD.txt`. The launcher checks the tested executable by SHA-256.
- **[Akven’s Upscale Pack 1.4](https://www.moddb.com/mods/blood-ii-the-chosen-upscale-pack/addons/blood-ii-the-chosen-upscale-pack-v14)**, extracted. Find the folder containing `HD-TEX.REZ` and `HD-SKINS.REZ`. For the adapted menus, add `HD-MENU.REZ` in the same folder.
- Up to **1.3 GB** free on a writable local drive. The Windows launcher needs no Node.js, PowerShell commands, package manager or administrator privileges. Obtain the game, port and mod separately.

## Set up once

1. **Get the source.** Extract the [2.0.0 source ZIP](https://github.com/nagus1977/openblood2-akven-hd/archive/refs/tags/v2.0.0.zip). Review the files first. On Windows x64, double-click `build.cmd` to compile with the .NET Framework compiler. The result is `bin\OpenBlood2-HD.exe`. Check the resulting file before use.
2. **Choose the folders.** In **HD setup**, check the detected paths. **Auto-detect** searches Steam libraries, GOG locations, nearby folders and the port’s `blood2.local.ini`. Use **…** for anything missing. Keep the output separate from your game, mod and profile.
3. **Build HD archives.** Select Nightmares if installed. Extra detail and Akven menus are optional. **Check inputs** previews the conversion without writing archives. Click **Build HD archives** once. The progress bar shows which file is being checked or written.
4. **Play.** Select a campaign and **OpenBlood2 HD**. Choose **Play**. For the expansion, also choose **NIGHTMARES** in the single-player menu. Start a new game when changing editions or overlay sets.

![HD setup with all optional archives enabled](https://github.com/user-attachments/assets/e2af5a3a-9dd6-4b0e-9b06-c68ffb92ac1a)

**Upgrading from v1?** Point **HD output** at the existing archives and keep the original HD profile. The launcher checks and reuses matching files. The two optional detail archives and the menus together add about 87 MB. If you have both `Profil` and `Profile`, select the folder that holds your saves.

## Apply the Windows 11 profiles

**[Standalone settings and patch guide](profiles/README.md)** · The five plain-text templates reproduce the tested 1440p settings. They also work independently of the launcher. Obtain patches from their authors.

Close the game. Select a target on **Windows 11**, use **Check only**, then **Check and apply**. The launcher asks before writing and backs up settings separately for each target.

- **Blood II** checks Dege’s resolution fix, Wobak’s widescreen files and dgVoodoo2 2.87.8 x86. Supply any missing patches in a separate folder of locally scanned files. The original uses 8× MSAA, 16× AF, a 60 FPS limit and the adjusted mouse controls. An alternative doubles width and height with MSAA off, giving 5120 × 2880 internally at 1440p.
- **OpenBlood2 HD** or **OpenBlood2 · Stock** sets the selected profile to Enhanced High, 4× MSAA, 120 FPS, borderless, VSync off, inverted mouse, a 90° field of view, sound 50, music 35 and subtitles. This replaces customized bindings and uses the current display size.
- **Radeon tips** shows the reference values for the original `Client.exe` game profile. The launcher leaves the driver untouched.

![Windows 11 profile options and local patches](https://github.com/user-attachments/assets/f8e922a9-24d1-4da9-b3d1-4ac0e34da25d)

## Switch editions without moving files

| Edition | What it loads | Profile |
| --- | --- | --- |
| **OpenBlood2 HD** | Converted base archives plus your selected layers | Separate HD profile, normally `HD\Profil` |
| **OpenBlood2** | OpenBlood2 with original textures | Normal OpenBlood2 profile |
| **Blood II HD** | Original engine with the original Akven archives | Original game saves |
| **Blood II** | Original engine with widescreen and stock textures | Same classic save folder |

Each edition offers both campaigns when installed. Both classic variants require the [matching patches](profiles/README.md) and share a save folder. Use the same variant for existing saves. Use **Verify files** on the Play page to check a launch target without starting it.

**Save warning.** OpenBlood2 0.7.0 [cannot save in Nightmares](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/game/saved_game.cpp#L74-L76). For existing saves, keep the same edition, profile and archive selection. Existing shortcuts remain available.

## Graphics and controls

The default is **Keep settings**. To change only the HD profile, close the game, choose **Graphics & keys**, select your options and confirm **Apply to HD profile**. **Save** only remembers launcher choices.

| Preset | Anti-aliasing | Normal maps | Ambient occlusion and reflections |
| --- | --- | --- | --- |
| Performance | FXAA | Off | Off |
| Balanced | 2× MSAA | On | Low |
| High | 4× MSAA | On | High |

Each preset offers 60, 90, 120, 144, 165, 240 FPS or unlimited. Existing resolution, field of view and sensitivity are kept. Extra detail improves texture selection on 19 maps. If rendering becomes unstable, turn that option off before testing a new game. Adapted menus use the port’s 640 × 480 canvas.

![Graphics presets and the optional FPS controls](https://github.com/user-attachments/assets/12290d21-7512-4fdb-be14-12924f1631f5)

**Apply modern FPS controls** replaces the whole binding map, including customized gamepad bindings. Use **Invert Y axis** for inverted mouse look. Move with WASD, hold Shift to run, jump with Ctrl or Space and crouch with C. Left and right mouse fire, the wheel changes weapons, E uses and G grabs.

Changed settings are backed up in `Backups` within the HD profile. With the game closed, copy the previous `preferences.cfg` or `controls.cfg` back from the desired backup to undo a change. Save files stay in place.

## Troubleshooting

| Symptom | Next step |
| --- | --- |
| A folder is missing | Select the directory directly containing the requested files. Keep the original game and port in separate folders. |
| A hash or size differs | Check the version and extraction. An unknown destination is left untouched. Choose another output folder if needed. |
| Setup was interrupted | Repeat **Build HD archives** with the same options. Completed files and fully verified staging files are reusable. Incomplete files are never mounted. |
| Original textures or a REZ error | Select **OpenBlood2 HD**. Remove direct mounts of the unconverted Akven archives from custom OpenBlood2 commands. |
| Unsure which profile to use | Keep your existing launch shortcut for that save. Select the matching `Profil` or `Profile` folder before making changes. |
| A setting did not change | Close the game and use **Apply to HD profile**. With **Keep settings**, the existing FPS limit stays active. |

Conversion works offline. Launcher preferences are saved in `%LOCALAPPDATA%\OpenBlood2-HD\settings-v2.json`. The optional GitHub version lookup is off by default. It runs manually or, if enabled, at most once daily on startup. It never installs an update. For a bug report, include the version, file name and error with personal paths removed. Keep your archives, profiles and saves private.

<details>
<summary>Optional command-line converter · Node.js 22 or newer</summary>

The original script builds just the two base overlays, using exact v1 reference inputs. It does not launch a game, apply settings or create the menu and detail layers. No npm installation is required. Use a new or empty output folder. Run these commands from the extracted source directory and substitute your own paths.

```powershell
$game = 'C:\Games\Blood II'
$pack = 'C:\Games\Akven 1.4'
$hd = 'C:\Games\OpenBlood2\HD'
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --check
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --out "$hd"
node .\openblood2-hd.mjs --verify "$hd"
```

For the main campaign alone, append `--retail-only` to these commands. If `BLOOD2NM.REZ` is absent, conversion automatically skips the expansion. Mount `Akven-OB2.REZ` first and append `Akven-NM.REZ` only for Nightmares. See the [v1 command-line launch guide](https://github.com/nagus1977/openblood2-akven-hd/blob/v1.0.0/README.md#play). Before using the example, substitute your existing profile name if it is `Profil`.

</details>

## Testing and credits

[Build instructions, SHA-256 values and test limits](VERIFICATION.md) · [Windows tests](https://github.com/nagus1977/openblood2-akven-hd/actions/workflows/tests.yml) · [Upstream compatibility report](https://github.com/demonixis/OpenBlood2/issues/27)

Thanks to Akven and the contributors to OpenBlood2. This is an independent single-player project. The [MIT license](LICENSE) covers this project’s own code and documentation. Game artwork, mod content, third-party software and their rights remain with their respective owners.
