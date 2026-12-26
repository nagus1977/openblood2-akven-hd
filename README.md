# OpenBlood2 HD converter for Akven’s Upscale Pack

Build HD world textures, weapon and character skins for **Blood II: The Chosen** and **The Nightmare Levels** in [OpenBlood2 v0.7.0](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0). This unofficial single-player tool repacks your own files locally into two data-only REZ overlays.

[Deutsche Anleitung](README.de.md) · [Download source ZIP](https://github.com/nagus1977/openblood2-akven-hd/archive/refs/heads/main.zip) · [Compatibility report in OpenBlood2 #27](https://github.com/demonixis/OpenBlood2/issues/27)

**No game or mod assets are included.** The converter runs offline. It reads the original archives, checks SHA-256, creates new files and checks them against the tested outputs. It never launches a game, edits your installation or changes your saves.

## What you need

- A copy of Blood II with the retail 2.1 data. Tested with the Steam release on Windows 11. Other releases work only if their required files have identical hashes. The expansion is optional.
- [Akven’s Blood II Upscale Pack v1.4](https://www.moddb.com/mods/blood-ii-the-chosen-upscale-pack/addons/blood-ii-the-chosen-upscale-pack-v14), extracted. Locate the directory containing **HD-TEX.REZ** and **HD-SKINS.REZ**. The HD menu archive is unused.
- [Node.js](https://nodejs.org/en/download) 22 or newer. Tested with Node.js 24.24.0. No npm install or administrator rights are needed.
- The [OpenBlood2 v0.7.0](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0) player, installed separately, and about 1.2 GB of free space for the output.

## Build the overlays

Extract this repository’s ZIP. Open PowerShell in the folder containing `openblood2-hd.mjs`. Replace the three example paths below with your own. The output folder must be new or empty.

```powershell
$game = 'C:\Games\Blood II'
$pack = 'C:\Games\Akven v1.4'
$hd = 'C:\Games\OpenBlood2-HD'

node .\openblood2-hd.mjs --game "$game" --pack "$pack" --out "$hd"
```

If the two mod files already sit in the game’s `Custom` folder, omit `--pack "$pack"`. If the game has no `BLOOD2NM.REZ`, the tool builds the main game only. To skip an installed expansion, add `--retail-only`.

Wait for **Finished. Verified files**. If conversion stops, keep the incomplete files out of your game. Fix the input or disk-space problem and retry with a new empty directory.

## Play

Keep the same PowerShell window open for the variables above. Set `$port` to the folder containing the **OpenBlood2** executable. These examples give the HD version a separate profile. On first launch, set up your controls and start a new game. Keep your old shortcuts for existing saves.

```powershell
$port = 'C:\Games\OpenBlood2'
$env:BLOOD2_USER_DIR = Join-Path $hd 'Profile'
Set-Location -LiteralPath $port
```

**The Chosen**

```powershell
.\blood2.exe --data-dir "$game" --rez "$hd\Akven-OB2.REZ"
```

**The Nightmare Levels** requires the expansion. Mount the base overlay first. Select Nightmares in the single-player menu.

```powershell
.\blood2.exe --data-dir "$game" --nightmares --rez "$hd\Akven-OB2.REZ" --rez "$hd\Akven-NM.REZ"
```

Close that PowerShell window to drop its temporary profile setting. To return to the original textures, launch OpenBlood2 normally from a fresh session. Keep the HD profile and the same overlay order for its saves. **OpenBlood2 v0.7.0 does [not support saving in Nightmares](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/game/saved_game.cpp#L74-L76).**

## Checks and troubleshooting

Run these from the converter folder. The first command checks inputs and plans the maps without writing anything. The second verifies an existing build. For a base-only build, append `--retail-only` to the verification command.

```powershell
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --check
node .\openblood2-hd.mjs --verify "$hd"
```

| Message | What to check |
| --- | --- |
| Missing file | The game folder must contain `BLOOD2.REZ`, `BLOOD2P.REZ` and `BLOOD2P2.REZ`. The pack folder must contain the two extracted HD archives directly. |
| Unexpected size or SHA-256 mismatch | Verify your originals and the pack version. The converter deliberately stops on untested archive variants. See `INPUTS` in the script for expected sizes and hashes. |
| Output directory is populated | Pick a different empty folder. Keep your previous profile and saves. |
| Stock textures or REZ errors | Use absolute paths to the converted files. Remove any direct mounts of `HD-TEX.REZ`, `HD-SKINS.REZ` and `HD-MENU.REZ` from your launch command. |

### Reference outputs

| Overlay | Bytes | SHA-256 |
| --- | ---: | --- |
| `Akven-OB2.REZ` | 1,012,252,269 | `84beeef14d298143275fcff24685f862bc47dcc68a5a8df0218efdfb3f86014a` |
| `Akven-NM.REZ` | 118,456,529 | `7e880c221337c381d1ad8658c671ba3103dcea904ce6211054e45e5351d04c79` |

The main archive is byte-identical with and without the expansion. Keep generated REZ files private. For a bug report, include the converter version, which file failed and the error message with personal paths removed.

## What changes

- The converter keeps the first of each of three duplicate names in the pack. It repairs 35 mip counts, restores 23 verified opaque alpha masks in the expansion, and corrects one sprite frame reference.
- It rebuilds 34 retail and 7 expansion map overlays from stock geometry. Texture coordinates and scrolling speeds are adjusted together. This avoids embedded NUL padding in 714 animation parameters.
- The original menu art stays in use. The pack’s 2560 × 1920 PCX files exceed the [port’s image limit](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/engine/hud_surface.cpp#L14-L18). Some models and selected surfaces in 19 maps use smaller supplied mip levels to fit the engine budgets.
- In the local copy of Spooky Mansion only, three objects have the unsupported Chrome effect disabled so the level can start. The executable and original level files remain unchanged.

## Test coverage

The reference files passed 41 individual `--start-game` checks and 41 short Vulkan rendering runs at 2560 × 1440, High, normal maps and 4× MSAA. The release script reproduced those files byte for byte. Full campaign progression, multiplayer and other port versions are unverified.

For contributors, `node --test converter.test.mjs` runs six CLI tests using small synthetic files. To include local data checks, set `OB2_TEST_GAME` to the game directory, optionally `OB2_TEST_PACK` to the pack folder, and `OB2_TEST_OUTPUT` to existing converted files. No game is launched.

Thanks to Akven for the upscale pack and the OpenBlood2 contributors for the port. This project is independent of both.
