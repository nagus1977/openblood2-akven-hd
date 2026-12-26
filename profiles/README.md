# Windows 11 profiles · 1440p

[English setup](../README.md) · [Deutsche Anleitung](../README.de.md) · [Checks and limits](../VERIFICATION.md)

**DE** · Diese fünf Vorlagen enthalten nur Text. Schließe das Spiel. Sichere deine eigenen Konfigurationen, bevor du Dateien übernimmst. Behalte Spielstände und persönliche Einstellungen getrennt. Das Original und OpenBlood2 brauchen unterschiedliche Dateien.

**EN** · These five templates are plain text. Close the game and back up your own configuration before copying any file. Keep saves and personal settings separate. The original game and OpenBlood2 use different files.

## Originalspiel · Original game

| Datei / File | Verwendung / Use |
| --- | --- |
| [autoexec.cfg](autoexec.cfg) | Blood II 2.1 · Direct3D, 2560 × 1440, high detail, inverted German mouse, WASD, Ctrl / Space, Shift and C. |
| [dgVoodoo.conf](dgVoodoo.conf) | Standard · Direct3D 12, borderless, 8× MSAA, 16× AF, 60 FPS. |
| [dgVoodoo-5K.conf](dgVoodoo-5K.conf) | Optional · 2× width and height, 5120 × 2880 at 1440p, bicubic downsampling, 16× AF, 60 FPS, MSAA off. Rename the selected template to `dgVoodoo.conf`. |

**DE** · Kopiere für das Original die gewünschte Grafikvorlage als `dgVoodoo.conf` neben `Client.exe`. Die kompakte Vorlage setzt alle im Test geänderten Optionen. Die übrigen Werte kommen aus dgVoodoo2 2.87.8. Übernimm aus `autoexec.cfg` bevorzugt die gewünschten Zeilen. Die vollständige Vorlage ersetzt deine bisherige Tastatur- und Mausbelegung. Ändere bei anderen Bildschirmen `ScreenWidth` und `ScreenHeight` sowie die Startparameter. Verwende unter englischem Windows die DirectInput-Namen `Button 0`, `Button 1` und `Wheel` anstelle von `Taste 0`, `Taste 1` und `Rad`. Bei anderen Sprachen prüfe die Gerätenamen in deiner eigenen Datei. Keine Vorlage enthält die Grafikkartenkennung oder den Startzähler.

**EN** · Place your chosen graphics template beside `Client.exe` as `dgVoodoo.conf`. These compact templates set all changed options and rely on dgVoodoo2 2.87.8 defaults for the rest. Merge the desired lines from `autoexec.cfg` when possible. Using the full template replaces your controls. Adjust `ScreenWidth`, `ScreenHeight` and launch arguments for other displays. For English Windows, change `Taste 0`, `Taste 1` and `Rad` to `Button 0`, `Button 1` and `Wheel`. On other systems check local DirectInput names. The launcher can merge the changes into an existing supported file.

### Patches and verified files

**DE** · Die Patches selbst stammen von den jeweiligen Autoren und sind hier nicht enthalten. Lade sie nur aus den verlinkten Quellen, prüfe sie vor Gebrauch und vergleiche die entpackten Dateien mit den Prüfsummen. Eine passende Prüfsumme bestätigt die Dateiversion. Sie ist keine Sicherheitsgarantie. Das klassische HD-Profil benötigt zusätzlich die drei unkonvertierten Akven-Archive in `Custom`.

**EN** · Obtain each patch from its author and scan it before use. Verify extracted files against the hashes below. A matching hash identifies a file version and cannot guarantee safety. For classic HD, the three unconverted Akven archives also belong in `Custom`.

| Source | Files and purpose |
| --- | --- |
| [Dege’s Blood II resolution fix](https://dege.freeweb.hu/Patches/patches/) | The patched `Client.exe` fixes the original high-resolution crash. Back up the original client first. |
| [dgVoodoo2 2.87.8](https://github.com/dege-diosg/dgVoodoo2/releases/tag/v2.87.8) | Use **MS/x86** `DDraw.dll` and `D3DImm.dll` even on 64-bit Windows. Start with the unmodified `dgVoodoo.conf` from the package. |
| [Wobak’s Widescreen Patch v2](https://www.wsgf.org/phpBB3/viewtopic.php?f=64&t=27171) | `WidescreenPatch.REZ` for The Chosen and `WidescreenPatchNm.REZ` for Nightmares, both under `Custom`. |
| [Akven’s Upscale Pack 1.4](https://www.moddb.com/mods/blood-ii-the-chosen-upscale-pack/addons/blood-ii-the-chosen-upscale-pack-v14) | Classic HD uses `HD-MENU.REZ`, `HD-SKINS.REZ` and `HD-TEX.REZ` before the applicable widescreen patch. OpenBlood2 HD uses only converted overlays. |

<details>
<summary>SHA-256 · Verified versions</summary>

| File | SHA-256 |
| --- | --- |
| dgVoodoo.conf (vendor default, before applying a profile) | `45cc0eb8e6ed4f067aca1b2e4ac1268dfbd164bbbd06d264c53e8a60642c4dbf` |
| DDraw.dll | `3ca5e2ea7cbcb9565d9d6a4bb4030c83c06170052a9b4f3552274c5360024ab7` |
| D3DImm.dll | `930e9061f3a476b9a7b33ed80df44ae8a9a9a712d05a3e3e2f07a4b22e9c8b74` |
| d3d.ren (game file) | `7aae288739ea01d20697ef81b3aba0b496a40764b4b49276bcbdb693320d9510` |
| Client.exe (original Steam 2.1) | `edf7442f26dcbef72c3b69b4560d0fa41d6c9dafa45e603fb12bd32fe6eb2dd7` |
| Client.exe (Dege) | `a0ce2a08ee22d5c3cc0aec77d3d1eca985c01f55805d0d6a44160d3bb34f0e14` |
| WidescreenPatch.REZ | `cb91cab5cfedefbcd3154504d97d76c2a9ca3220001529c0dce1e76835438da5` |
| WidescreenPatchNm.REZ | `fbbb282daf808520c27d9fe867f9c95b204eb65df401fc83ad822eb04bf71d6a` |
| HD-TEX.REZ | `905b5dc28aba0f1f0da95e62796363e3235abee7ac160775daea519b3d7dedf4` |
| HD-SKINS.REZ | `26bc4c864c7f3718bbc3276422c5e64be3de92ffac5ec7d8915b017e44deb307` |
| HD-MENU.REZ | `e8eaa03bfb7528eb6a83f7f4fb6d3de160fb41b419487c7507c640b4beb79054` |

</details>

### Windows 11 tab

**DE** · Wähle im Starter unter **HD einrichten** deinen Blood-II-Ordner und gegebenenfalls den Akven-Ordner. Unter **Windows 11 → Blood II** liest **Nur prüfen** die vorhandenen Dateien. Klicke nur bei fehlenden Patches auf **Patch-Ordner**. Lege die geprüfte `Client.exe`, die zwei x86-DLLs, die unveränderte Hersteller-Konfiguration und beide Breitbilddateien direkt in diesen separaten Ordner. Ohne Erweiterung entfällt die Nm-Datei. Nutze für das Original mit Akven die Zusatzoption zum Kopieren der Archive. **Prüfen und einrichten** zeigt dir vor dem Schreiben die Dateiliste. Der Starter ersetzt ausschließlich den bekannten Steam-Client und erkannte Konfigurationen. Unbekannte Binärdateien bleiben erhalten.

**EN** · Select your game and optional Akven folder in **HD setup**. On **Windows 11 → Blood II**, use **Check only** first. If fixes are missing, select **Patch folder** and point it at a single folder containing the verified patched client, both x86 DLLs, the unchanged vendor configuration and widescreen files directly. The Nm file is only required with the expansion. Enable the Akven option to copy missing classic HD archives from the selected pack. **Check and apply** lists planned changes before writing. Only the known Steam client and recognized settings may be replaced. Unknown binaries are left untouched.

**Zurück / Restore** · Unter `Blood2-HD-Backups` findest du im jeweiligen Unterordner die ersetzten Originaldateien und `changes.txt`. Kopiere bei geschlossenem Spiel die alten Dateien zurück. Verschiebe nur unveränderte, dort mit `ADD` aufgeführte Dateien aus dem Spielordner. Lass `Save` unangetastet. / Close the game. Restore replaced files from the matching folder in `Blood2-HD-Backups`. Move only unchanged files marked `ADD` in `changes.txt` out of the installation. Keep `Save` in place.

### Direct launch examples

Run from the original game directory. These examples select the unconverted Akven files in the tested order. To use the original textures, omit the three `-rez Custom\HD-…` pairs. Keep the widescreen patch last. Die Startbefehle gelten für 1440p. Ohne HD die drei Akven-Archive weglassen und den Breitbild-Patch am Ende behalten.

```bat
Client.exe -rez BLOOD2.REZ -rez BLOOD2P.REZ -rez BLOOD2P2.REZ -rez SOUND.REZ -rez Custom\HD-MENU.REZ -rez Custom\HD-SKINS.REZ -rez Custom\HD-TEX.REZ -rez Custom\WidescreenPatch.REZ +multiplayer 0 +RenderDll d3d.ren +ScreenWidth 2560 +ScreenHeight 1440 +ScreenDepth 16
```

```bat
Client.exe -rez BLOOD2.REZ -rez BLOOD2P.REZ -rez BLOOD2P2.REZ -rez SOUND.REZ -rez BLOOD2NM.REZ -rez Custom\HD-MENU.REZ -rez Custom\HD-SKINS.REZ -rez Custom\HD-TEX.REZ -rez Custom\WidescreenPatchNm.REZ +multiplayer 0 +RenderDll d3d.ren +ScreenWidth 2560 +ScreenHeight 1440 +ScreenDepth 16
```

## OpenBlood2 0.7.0

| File | Purpose |
| --- | --- |
| [preferences.cfg](preferences.cfg) | 2560 × 1440, borderless, Enhanced High, 4× MSAA, pixel lighting, normal maps, bloom, neutral tone map, high ambient occlusion and reflections, 120 FPS, VSync off. |
| [controls.cfg](controls.cfg) | Complete modern keyboard, mouse and controller mapping. |

**DE** · Für **OpenBlood2 HD** gehören die zwei Dateien direkt ins gewählte HD-Profil, meist `OpenBlood2\HD\Profil` oder `Profile`. Für **OpenBlood2** ohne HD lautet das Ziel `%APPDATA%\OpenBlood2\Blood2`. Sichere die vorhandenen Dateien zuerst. Verwende für jeden Spielstand wieder dieselbe Variante. Das voreingestellte Profil enthält Deutsch, Untertitel, Mausempfindlichkeit 150, invertierte Y-Achse, Sichtfeld 90°, Ton 50 und Musik 35. Der Port regelt die anisotrope Filterung für wiederholte Texturen selbst. Es gibt hierfür keinen Schalter im Profil. In Nightmares unterstützt dieser Port keine Spielstände.

**EN** · Place both files in the selected HD profile, typically `OpenBlood2\HD\Profil` or `Profile`, or in `%APPDATA%\OpenBlood2\Blood2` for the standard port. Back up both files first. The templates select German, subtitles, mouse sensitivity 150, inverted Y, 90° field of view, sound 50 and music 35. For English, change `language=de` to `language=en`. Change resolution for your monitor. The port’s [sampler](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/engine/gpu_registry.cpp#L244-L263) handles anisotropic filtering for repeating textures. Nightmares saves are disabled in this port version.

The launcher passes `--data-dir` to the port directly. For manual starts, an optional `blood2.local.ini` beside the port’s executable can contain `data_dir = C:/Games/Blood II`. Replace the example with your own game folder. The HD launcher sets `BLOOD2_USER_DIR` only for the child process. Do not copy the dgVoodoo DLLs or classic REZ patches into OpenBlood2.

| Aktion / Action | Original | OpenBlood2 |
| --- | --- | --- |
| Bewegung / Movement | WASD | WASD |
| Rennen / Run | Left Shift | Shift |
| Springen / Jump | Left Ctrl or Space | Ctrl or Space |
| Ducken / Crouch | C | C |
| Feuer / Fire | Left / right mouse | Left / right mouse |
| Waffen / Weapons | Wheel, 1–0 | Wheel, 1–0 |
| Benutzen / Greifen · Use / grab | E / G | E / G |
| Inventar / Inventory | Q, X, F | Q, X, F |
| Ablegen / Drop | Delete | Delete |
| Speichern / Laden · Save / load | F5 / F9 | F5 / F6 in The Chosen |
| Weitere / Other | H holsters, F10 respawns | H medkit, L flashlight, V camera |

## Radeon · Client.exe only

**DE** · Öffne AMD Software → Gaming → Spiele und wähle die **Client.exe des Originals**. Prüfe jede Option einzeln. FreeSync setzt einen kompatiblen Bildschirm voraus. Einstellungen und Bezeichnungen können je nach Treiber abweichen. Ändere keine globalen Werte. Diese Angaben dokumentieren das getestete Profil. Der Starter ändert den Treiber nicht.

**EN** · In [AMD Software](https://www.amd.com/en/resources/support-articles/faqs/DH3-012.html), select the original game’s **Client.exe**. Leave global settings unchanged. FreeSync requires a compatible display. Options depend on the driver and monitor. The launcher shows advice only.

| Option | Tested profile | Previous reference value |
| --- | --- | --- |
| AMD FreeSync | On | AMD Optimized |
| Radeon Image Sharpening 2 | 20% | Off |
| Texture filtering quality | High | Standard |
| Driver anti-aliasing | Application controlled | Unchanged |
| RSR, Anti-Lag, Chill, AFMF, Enhanced Sync | Off | Unchanged |

The original game’s 16× anisotropic filtering comes from dgVoodoo. The driver UI limits the texture-quality option to DirectX 9. A visual gain from that driver toggle was not established. The reference system used Windows 11, a Radeon RX 9070 XT and a Ryzen 7 9800X3D. Actual frame rates can fall below either cap.
