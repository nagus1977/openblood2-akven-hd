# Verification · OpenBlood2 HD 2.0.0

[English](README.md) · [Deutsch](README.de.md) · [Results for all 41 maps](docs/LEVELS.md) · [OpenBlood2 issue 27](https://github.com/demonixis/OpenBlood2/issues/27)

## Settings paths after v2.0.0

The source on this branch validates the selected folder and its immediate children before reading or writing settings. Use a full Windows drive path to a separate profile directory. Parent segments, device names, links and junctions are rejected. The launcher continues to use the same profile files and the same location for `settings-v2.json`. The offline suite includes checks for blocked destinations, locked controls, rollback and cleanup. The optional `--local` inputs must be existing directories.

## Converter and test inputs after v2.0.0

The JavaScript converter selects one operation from the validated switches. Only conversion can write output. The converter determines the list of required archives before opening them and checks each selected archive on the same file descriptor it uses for parsing. An absent expansion is optional during conversion. An archive that is present must pass verification. Use regular files for the archives. Links are rejected.

The C# integration tests compare the requested locations with independently selected directories before reading the fixtures. They copy checked data into new files and run all write tests in a private temporary directory. The instructions below explain how to select a separate reference set.

The scan and playtest results below refer to the earlier v2.0.0 build. No new launcher binary accompanies these source changes.

## Launcher scan record

**Two detections remain unresolved.** The following results refer only to this unsigned Windows x64 launcher built on 26 December 2026. They do not cover the separately obtained game, engine, plug-ins or mod. Independent scanner results can change. They cannot establish that a file is safe.

| File | Bytes | SHA-256 |
| --- | ---: | --- |
| `OpenBlood2-HD.exe` | 150,016 | `2c18d5c8901fc36c30810fedb5eee86179e85703b078e368ac03992e44e8ea39` |

| Check | Observed result on 26 December 2026 |
| --- | --- |
| [VirusTotal](https://www.virustotal.com/gui/file/2c18d5c8901fc36c30810fedb5eee86179e85703b078e368ac03992e44e8ea39/detection) | **2/67** · Bkav Pro reported `W32.Malware.9817774A` and SecureAge reported `Malicious`. Another 2 engines timed out and 4 could not process the type. |
| [Jotti](https://virusscan.jotti.org/en-US/filescanjob/qliujcbqqu) | **0/13** · 150,016 bytes, SHA-1 `c4e5279f36cc7a035ae12d6ab921638332b9fa54` |
| Microsoft Defender | A local custom scan of this exact file reported no threats. |
| MetaDefender Cloud | Daily quota exhausted. No verdict. |
| Authenticode | Unsigned. No publisher identity is attested. |

The earlier 116,224-byte prototype lacked the Windows 11 profiles and classic setup assistant. It had [2/57 on VirusTotal](https://www.virustotal.com/gui/file/41b79cbeef55d7eed0fc93c45aac72eb41d0dda71a851ec434457f5cb9aeedc1/detection) and [0/13 on Jotti](https://virusscan.jotti.org/en-US/filescanjob/a5kj1p2hr0). It was retired before publication. The release candidate above is a distinct file.

The separate [upstream port executable](https://www.virustotal.com/gui/file/19ac6e1121e8d1569442a198c5bc76ca18e2b4679b6bad7860840e2eef5c1700/detection) had a Trapmine `Suspicious.low.ml.score` report on its earlier check (1/67), while the matching ZIP had 0/67. An archive result cannot clear its contents. Obtain patches independently and assess them before use.

Keep your security protections enabled. If unsure, do not run the file. The source and the earlier command-line converter can be inspected separately.

## What was built

The Windows program uses the .NET Framework compiler supplied by Microsoft. The reference build used x64 `csc.exe` 14.8.10001.0 with a valid Microsoft Windows signature. [build.cmd](build.cmd) lists every input. The manifest requests the current user’s privileges. The launcher has six framework assembly references and no embedded managed resources.

A second local build from a separate source directory had the same size. A byte comparison found differences only in the PE timestamp and the compiler-generated module identifier, which also appears in a private type name. A new compilation can therefore have a different SHA-256. This comparison checks the relationship between the source and build. It does not resolve the scanner findings.

The converter writes only DAT, DTX, SPR and PCX entries. It never bundles the original game, Akven’s pack, an engine executable or a graphics wrapper. The optional update check reads just this repository’s latest GitHub release metadata over HTTPS. The launcher does not send local paths or game data, download updates or run a command from a response. The project links open the browser on request. The Windows 11 tab leaves driver settings to the user. It can optionally import verified patches from disk and change the selected profile after confirmation.

## Version and input checks

- The target is Blood II 2.1, Akven’s Upscale Pack 1.4 and [OpenBlood2 0.7.0](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0). The Windows port executable must match SHA-256 `19ac6e1121e8d1569442a198c5bc76ca18e2b4679b6bad7860840e2eef5c1700`.
- The original-engine shortcut requires a setup with Dege’s patched `Client.exe` (`a0ce2a08ee22d5c3cc0aec77d3d1eca985c01f55805d0d6a44160d3bb34f0e14`), `d3d.ren`, `ddraw.dll` and `dgVoodoo.conf`. Under `Custom`, it expects all three unconverted Akven archives and the appropriate `WidescreenPatch.REZ` or `WidescreenPatchNm.REZ`. The two widescreen hashes are in [Windows.cs](Windows.cs). [Classic.cs](Classic.cs) also pins the renderer, DirectDraw and Direct3D DLL hashes. The local wrapper configuration must be present. The optional [Windows 11 setup](profiles/README.md) can import only the listed, hash-matched files after a preview and confirmation. It can replace the recognized original Steam client and supported configuration files. It backs up replaced files and records additions under `Blood2-HD-Backups`. Other game files are left in place. Use trusted installation directories.
- For conversion, [Archives.cs](Archives.cs) defines sizes and SHA-256 checks for each input. A game archive that differs in container metadata can pass a second check. It compares all DAT, SPR and DTX names and contents, ordered by normalized path, with a reference digest per archive. Counts must match and duplicate entries are rejected. This fallback applies only to original game data. The mod must match exactly.
- The Steam release was tested. A synthetic repack with a changed archive title passed, and changing a texture byte failed. GOG detection is included but a real GOG installation was not tested. No compatibility claim is made for other content variants.

## Reference outputs

| Data-only archive | Entries | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `Akven-OB2.REZ` | 3,437 | 1,012,252,269 | `84beeef14d298143275fcff24685f862bc47dcc68a5a8df0218efdfb3f86014a` |
| `Akven-NM.REZ` | 449 | 118,456,529 | `7e880c221337c381d1ad8658c671ba3103dcea904ce6211054e45e5351d04c79` |
| `Akven-Menu.REZ` | 13 | 8,972,401 | `b366b921b74f09784128c5ef443af459d7fed895967a7ab23a94a509b3064c38` |
| `Akven-Detail.REZ` | 16 | 63,318,884 | `7039a7238c9869dca9d714747a5e165ce79c426b8afe5a7b15fa5bfa1f7d1b30` |
| `Akven-Detail-NM.REZ` | 3 | 14,517,735 | `36d18bedf636654d66390e7aa93548c12bdaf1706bdd011de9d2088d2c3e46b2` |

The two base archives match the v1 JavaScript output byte for byte. The main overlay is identical with or without the expansion. For both campaigns with every option, the new files add **86,809,020 bytes** to a complete v1 build.

The load order is `Akven-OB2`, `Akven-NM`, `Akven-Detail`, `Akven-Detail-NM`, then `Akven-Menu`. Omit NM files for the base game and disable optional layers as desired. Keep the same set for an existing save. The launcher passes these files only to OpenBlood2 HD.

## Conversion notes

- The converter keeps the first entry for three known duplicated paths, corrects 35 mip counts, restores 23 verified opaque expansion alpha masks and fixes one sprite frame reference.
- It rebuilds 34 retail and 7 expansion map overrides from original geometry. Scaling and panning are adjusted together. This avoids embedded NUL padding in 714 animation parameters. Three objects in the converted Spooky Mansion map omit the unsupported Chrome effect.
- For the optional detail layer, 16 retail and 3 expansion maps use more large texture levels within the tested budget. Across these maps, 180 fewer assignments use lower resolutions. These counts include reuse across maps. Some surfaces and models still use smaller levels.
- The [HUD loader](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/engine/hud_surface.cpp) rejects the full 2560 × 1920 PCX assets. The optional menu converter averages each 4 × 4 pixel block into RGB and emits 13 PCX files at the [menu canvas](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/app/menu_renderer.cpp) size of 640 × 480. It preserves the artwork at a reduced resolution.

## Test evidence and limits

| Test | Result |
| --- | --- |
| Windows checks | 49 synthetic checks plus 17 local integration checks passed. These include eight launch plans, verification of all eight targets, cancellation, staged recovery, profile selection, backups and refusal to overwrite unknown archives. |
| Windows profiles | 22 additional local checks passed in a disposable copy. The full vendor configurations after patching matched the 8× and 5K profiles byte for byte. Simulated failure after six changes restored the original client and settings. The test save was unchanged. |
| Text templates | The two port configurations matched both tested profiles byte for byte. All 26 values in each compact wrapper template matched the corresponding configuration. The classic template omits the local display ID and run counter. |
| Optional JavaScript converter | Six synthetic checks and two local archive checks passed. |
| Level starts | 34/34 retail and 7/7 expansion worlds loaded with the expected map source. |
| Vulkan sweeps | 41/41 passed with High, normal maps, 4× MSAA, high AO and reflections, neutral tonemapping and pixel lighting at 2560 × 1440 on a Radeon RX 9070 XT. Each run used 30 warm-up frames and 60 measured frames. The largest reported texture allocation was 257,328,772 bytes. |
| Main menu | The automated base-game menu test completed 240 frames including loading, pause and resize with the converted menus. |
| Nightmares menu | The automated test failed at frame 5 with and without overlays. The [test](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/app/menu_smoke.h) expects the main campaign’s new-game sequence. A separate 12-frame expansion startup succeeded. The seven independent level and rendering checks passed. Full expansion menu navigation remains unverified. |

The tests covered short sessions. Save compatibility across overlay changes, other port versions, multiplayer, VR and other graphics cards remain unverified. OpenBlood2 0.7.0 [disables saving in Nightmares](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/game/saved_game.cpp#L74-L76).

## Repeating checks

In an extracted source directory, run `build.cmd test` to compile the Windows app and test harness and run synthetic checks. For the optional JavaScript converter and repository checks, use Node.js 22 or newer and `node --test converter.test.mjs project.test.mjs`. No npm packages or game files are needed for these offline tests. GitHub Actions uses only synthetic tests and public documentation.

The integration suite is for maintainers with all five overlays, the Steam game and expansion, the tested classic setup and existing HD profile. In Command Prompt, adjust these example paths and allow space for temporary copies.

```bat
bin\Tests.exe --local "C:\Games\Blood II" "C:\Games\OpenBlood2" "C:\Games\Blood II\Custom" "C:\Games\OpenBlood2\HD"
```

The first three paths must match the game, port and pack found by automatic discovery. The fourth must match the detected HD folder or the current working directory. To check a separate set of five reference archives, change to that directory first and invoke the test program by its full path. The suite checks launch targets without starting the game.

For the optional JavaScript checks, set `OB2_TEST_GAME`, `OB2_TEST_PACK` and `OB2_TEST_OUTPUT` to your own folders before running the Node tests. Output verification expects both campaigns by default. Set `OB2_TEST_RETAIL_ONLY=1` for a base-only output so a missing expansion cannot silently reduce test coverage. Keep all private data and logs off GitHub.
