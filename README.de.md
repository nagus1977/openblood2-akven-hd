# OpenBlood2 HD

**[Version 2.0.0 · Windows-Quelltext](https://github.com/nagus1977/openblood2-akven-hd/releases/tag/v2.0.0)** · [English](README.md) · [Scannergebnisse](VERIFICATION.md) · [Einstellungen](profiles/README.md) · [41 Kartentests](docs/LEVELS.md)

Spiele **Blood II: The Chosen** und **The Nightmare Levels** mit Akvens Texturen und Skins in OpenBlood2. Der Windows-Starter sucht die Dateien, erstellt die HD-Archive auf deinem Rechner und trennt deine HD-Spielstände vom Standardprofil. Oben rechts wechselst du zwischen Deutsch und Englisch.

> **Zwei ungeklärte Virenwarnungen.** Der unsignierte Windows-Testbuild bekam [2/67 Meldungen bei VirusTotal](https://www.virustotal.com/gui/file/2c18d5c8901fc36c30810fedb5eee86179e85703b078e368ac03992e44e8ea39/detection). [Jotti](https://virusscan.jotti.org/en-US/filescanjob/qliujcbqqu) meldete 0/13, Microsoft Defender keinen Fund. Bei MetaDefender war das Tageslimit erreicht. Diese Version enthält nur Quelltext. Lass deine Schutzfunktionen eingeschaltet. [Zum Prüfbericht](VERIFICATION.md).

| Originaltexturen | OpenBlood2 HD |
| --- | --- |
| [![City Hub mit Originaltexturen](https://github.com/user-attachments/assets/b29c7d9b-3e21-46b8-8445-480ceb2c20af)](https://github.com/user-attachments/assets/b29c7d9b-3e21-46b8-8445-480ceb2c20af) | [![City Hub mit Akvens Texturen](https://github.com/user-attachments/assets/88a820c9-566c-42a3-8b8f-cedb45de8ad4)](https://github.com/user-attachments/assets/88a820c9-566c-42a3-8b8f-cedb45de8ad4) |

Klicke zum Vergleichen auf die Bilder. Achte auf den Boden, die Gitter links und den Schriftzug an der Wand. Die Kamera steht in beiden Aufnahmen an derselben Stelle.

## Was du brauchst

- **Blood II 2.1** mit `BLOOD2.REZ`, `BLOOD2P.REZ`, `BLOOD2P2.REZ` und `SOUND.REZ`. Für die Erweiterung brauchst du zusätzlich `BLOOD2NM.REZ`. Getestet wurde die Steam-Fassung unter Windows 11 x64. Der Starter sucht auch nach GOG-Installationen. Ein Test mit der GOG-Fassung steht noch aus.
- **[OpenBlood2 0.7.0 für Windows x64](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0)** in einem eigenen Ordner mit der `blood2.exe` des Ports und `BUILD.txt`. Der Starter vergleicht die Programmdatei per SHA-256 mit der getesteten Version.
- **[Akvens Upscale Pack 1.4](https://www.moddb.com/mods/blood-ii-the-chosen-upscale-pack/addons/blood-ii-the-chosen-upscale-pack-v14)**, entpackt. Wähle den Ordner, in dem `HD-TEX.REZ` und `HD-SKINS.REZ` direkt liegen. Für die angepassten Menüs muss dort auch `HD-MENU.REZ` liegen.
- Bis zu **1,3 GB** freien Platz auf einem beschreibbaren lokalen Laufwerk. Der Windows-Starter kommt ohne Node.js, PowerShell-Befehle, Paketmanager und Administratorrechte aus. Spiel, Port und Mod besorgst du separat.

## Einmal einrichten

1. **Quelltext vorbereiten.** Entpacke das [Quelltext-ZIP von 2.0.0](https://github.com/nagus1977/openblood2-akven-hd/archive/refs/tags/v2.0.0.zip) und prüfe die Dateien. Ein Doppelklick auf `build.cmd` übersetzt den Quelltext unter Windows x64 mit dem Compiler von .NET Framework. Prüfe die entstandene `bin\OpenBlood2-HD.exe` vor der Verwendung.
2. **Ordner prüfen.** Unter **HD einrichten** siehst du die gefundenen Ordner. **Automatisch suchen** prüft Steam-Bibliotheken, GOG-Pfade, benachbarte Ordner und die `blood2.local.ini` des Ports. Fehlende Pfade ergänzt du über **…**. Verwende für die HD-Ausgabe einen eigenen Ordner.
3. **HD-Archive erstellen.** Wähle bei installierter Erweiterung **Nightmares einrichten**. Höhere Details und Akvens Menü sind optional. **Nur prüfen** kontrolliert die Eingaben, ohne Archive zu schreiben. Klicke einmal auf **HD-Archive erstellen**. Der Fortschrittsbalken zeigt, welche Datei gerade geprüft oder erstellt wird.
4. **Spielen.** Wähle die Kampagne, **OpenBlood2 HD** und **Spiel starten**. Für die Erweiterung wählst du im Einzelspielermenü zusätzlich **NIGHTMARES**. Beginne beim Wechsel der Spielversion oder der aktiven Archive eine neue Partie.

![Die Einrichtung mit den drei wählbaren Zusatzfunktionen](https://github.com/user-attachments/assets/11d96eb1-4ff5-4e64-8e06-f4add3a56222)

**Du hast schon Version 1?** Wähle als **HD-Ausgabe** den bisherigen Archivordner und behalte dein HD-Profil bei. Der Starter prüft passende Dateien und verwendet sie weiter. Die beiden Detailarchive und die Menüs benötigen zusammen etwa 87 MB zusätzlich. Gibt es sowohl `Profil` als auch `Profile`, wähle den Ordner mit deinen bisherigen Spielständen.

## Deine Windows-11-Einstellungen übernehmen

**[Einstellungsdateien und Patch-Anleitung ohne Starter](profiles/README.md)** · Die fünf Textvorlagen enthalten die getesteten Werte für 1440p. Du kannst sie einzeln verwenden. Die Patch-Dateien beziehst du von den jeweiligen Autoren.

Im Reiter **Windows 11** wählst du ein Ziel. **Nur prüfen** zeigt dir, ob die erwarteten Dateien vorliegen. **Prüfen und einrichten** fragt vor dem Schreiben nach. Einstellungen werden pro Ziel gesichert. Schließe vorher das Spiel.

- **Blood II** prüft DeGes Auflösungsfix, Wobaks Breitbild-Patches und dgVoodoo2 2.87.8 x86. Bei Bedarf kannst du fehlende Dateien aus einem selbst geprüften Patch-Ordner ergänzen. Das Original nutzt 8× MSAA, 16× AF, 60 FPS und die angepasste Maussteuerung. Alternativ wählst du die doppelte Breite und Höhe ohne MSAA. Bei 1440p entspricht das 5120 × 2880 intern.
- **OpenBlood2 HD** oder **OpenBlood2 · Standard** übernimmt für das ausgewählte Profil Enhanced High, 4× MSAA, 120 FPS, randlose Darstellung, VSync aus, invertierte Maus, Sichtfeld 90°, Ton 50, Musik 35 und Untertitel. Damit ersetzt du auch eigene Tastenbelegungen. Der Starter verwendet die aktuelle Bildschirmauflösung.
- **Radeon-Tipps** zeigt die Werte für das Spielprofil der klassischen `Client.exe`. Der Starter lässt die Treibereinstellungen unverändert.

![Windows-11-Profil, lokale Patches und Radeon-Hinweise](https://github.com/user-attachments/assets/30ae227b-1ca0-4ec3-a54e-0efe8df38726)

## Vier Spielversionen für beide Kampagnen

| Spielversion | Was geladen wird | Profil |
| --- | --- | --- |
| **OpenBlood2 HD** | Konvertierte HD-Archive und ausgewählte Zusatzdateien | Eigenes HD-Profil, normalerweise `HD\Profil` |
| **OpenBlood2** | OpenBlood2 mit Originaltexturen | Bisheriges OpenBlood2-Standardprofil |
| **Blood II HD** | Originalspiel mit Akvens ursprünglichen Archiven | Spielstände des Originalspiels |
| **Blood II** | Originalspiel mit Breitbild-Patch und Originaltexturen | Dieselben Originalspielstände |

Beide Varianten des Originals erfordern die [passenden Patches](profiles/README.md). Sie teilen sich den Speicherordner. Verwende für vorhandene Spielstände möglichst dieselbe Variante. **Dateien prüfen** im Reiter **Spielen** kontrolliert die gewählte Kombination, ohne das Spiel zu starten.

**Wichtig für Spielstände.** OpenBlood2 0.7.0 [unterstützt das Speichern in Nightmares noch nicht](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/game/saved_game.cpp#L74-L76). Verwende für bestehende Spielstände weiterhin dieselbe Spielversion, dasselbe Profil und dieselben Archive. Deine bisherigen Verknüpfungen bleiben nutzbar.

## Grafik und Tasten

Standardmäßig ist **Beibehalten** aktiv. Beende das Spiel, wähle unter **Grafik & Tasten** deine Optionen und bestätige **Im HD-Profil anwenden**. Die Schaltfläche **Speichern** merkt sich nur die Auswahl des Starters.

| Vorgabe | Kantenglättung | Normal Maps | Umgebungsverdeckung und Reflexionen |
| --- | --- | --- | --- |
| Leistung | FXAA | Aus | Aus |
| Ausgewogen | 2× MSAA | An | Niedrig |
| Hoch | 4× MSAA | An | Hoch |

Bei jeder Grafikvorgabe kannst du 60, 90, 120, 144, 165 oder 240 FPS sowie unbegrenzt wählen. Vorhandene Auflösung, Sichtfeld und Mausempfindlichkeit bleiben erhalten. **Höhere Details auf 19 Karten** verwendet auf ausgewählten Flächen größere Texturstufen. Bei Darstellungsproblemen kannst du die Option abschalten und eine neue Partie testen. Akvens Menü passt der Starter auf die Menüfläche des Ports mit 640 × 480 Pixeln an.

![Grafikvorgaben und moderne Steuerung](https://github.com/user-attachments/assets/08319313-a391-4cbe-8885-731e93f8fb38)

**Moderne FPS-Steuerung übernehmen** ersetzt die komplette Belegung, auch eigene Gamepad-Tasten. Für die umgekehrte Mausbewegung aktiviere zusätzlich **Y-Achse invertieren**.

| Aktion | Taste |
| --- | --- |
| Bewegen und Rennen | WASD und Umschalt halten |
| Springen und Ducken | Strg oder Leertaste zum Springen, C zum Ducken |
| Schießen und alternatives Feuer | Linke und rechte Maustaste |
| Waffen wechseln | Mausrad |
| Benutzen und Greifen | E und G |

Bisherige Konfigurationsdateien sichert der Starter im Unterordner `Backups` deines HD-Profils. Zum Wiederherstellen beendest du das Spiel und kopierst die gesicherte `preferences.cfg` oder `controls.cfg` zurück ins HD-Profil. Spielstände bleiben an ihrem Platz.

## Häufige Fragen

| Problem | Lösung |
| --- | --- |
| Ein Ordner fehlt | Wähle direkt den Ordner, der die benötigten Dateien enthält. Trenne Originalspiel und Port. |
| Größe oder Prüfsumme stimmt nicht | Prüfe Version und entpackte Dateien. Abweichende Zieldateien bleiben erhalten. Wähle bei Bedarf einen neuen HD-Ordner. |
| Die Konvertierung wurde unterbrochen | Klicke mit denselben Optionen erneut auf **HD-Archive erstellen**. Vollständig geprüfte Dateien werden wiederverwendet. Unvollständige Dateien lädt der Starter nie. |
| Originaltexturen oder REZ-Fehler | Prüfe, ob **OpenBlood2 HD** gewählt ist. Entferne direkte Verweise auf die unkonvertierten Akven-Archive aus eigenen Startbefehlen für den Port. |
| Der bisherige Spielstand fehlt | Verwende die alte Verknüpfung und prüfe, ob der Ordner `Profil` oder `Profile` ausgewählt war. |
| Die Grafikeinstellung ändert sich nicht | Beende das Spiel und wähle **Im HD-Profil anwenden**. Bei **Beibehalten** bleibt auch das bisherige FPS-Limit aktiv. |

Die Konvertierung läuft offline. Der Starter speichert seine Auswahl in `%LOCALAPPDATA%\OpenBlood2-HD\settings-v2.json`. Die optionale GitHub-Abfrage ist anfangs aus. Du kannst sie manuell starten oder beim Öffnen höchstens einmal täglich ausführen lassen. Sie installiert keine Updates. Für einen Fehlerbericht genügen Version, Dateiname und Fehlermeldung ohne persönliche Pfade. Behalte Archive, Profile und Spielstände auf deinem Rechner.

<details>
<summary>Optionaler Konverter für die Kommandozeile · Node.js ab Version 22</summary>

Das ursprüngliche Skript erzeugt die zwei Basisarchive aus den exakt geprüften Eingaben von Version 1. Es startet kein Spiel, ändert keine Einstellungen und lässt Menüs und Zusatzdetails aus. Du brauchst keine npm-Pakete. Wähle einen neuen oder leeren Ausgabeordner. Öffne PowerShell im entpackten Quelltextordner und passe die Pfade an.

```powershell
$game = 'C:\Games\Blood II'
$pack = 'C:\Games\Akven 1.4'
$hd = 'C:\Games\OpenBlood2\HD'
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --check
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --out "$hd"
node .\openblood2-hd.mjs --verify "$hd"
```

Hänge für das Hauptspiel allein jeweils `--retail-only` an. Fehlt `BLOOD2NM.REZ`, überspringt die Konvertierung die Erweiterung automatisch. Lade `Akven-OB2.REZ` zuerst und nur für Nightmares zusätzlich `Akven-NM.REZ`. Die [Startbefehle der Version 1](https://github.com/nagus1977/openblood2-akven-hd/blob/v1.0.0/README.de.md#2-mit-eigenem-hd-profil-starten) verwenden `Profile`. Passe den Namen vorher an, wenn dein Ordner `Profil` heißt.

</details>

## Tests und Mitwirkende

[Build-Anleitung, Prüfsummen und Testgrenzen](VERIFICATION.md) · [Windows-Tests](https://github.com/nagus1977/openblood2-akven-hd/actions/workflows/tests.yml) · [Bericht im OpenBlood2-Projekt](https://github.com/demonixis/OpenBlood2/issues/27)

Danke an Akven und die Mitwirkenden an OpenBlood2. Dieses unabhängige Projekt ist für den Einzelspielermodus gedacht. Die [MIT-Lizenz](LICENSE) gilt für unseren eigenen Code und die eigene Dokumentation. Rechte an Spielgrafiken, Mod-Inhalten und fremder Software verbleiben bei den jeweiligen Rechteinhabern.
