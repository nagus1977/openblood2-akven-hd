# HD-Texturen für OpenBlood2

Mit diesem inoffiziellen Konverter kannst du Akvens Upscale Pack v1.4 in **Blood II: The Chosen** und **The Nightmare Levels** mit OpenBlood2 0.7.0 verwenden. Der Konverter arbeitet offline, prüft die Eingaben per SHA-256 und legt neue REZ-Dateien an. Dein Spiel und deine Spielstände bleiben unverändert.

[English guide](README.md) · [Quelltext als ZIP herunterladen](https://github.com/nagus1977/openblood2-akven-hd/archive/refs/heads/main.zip) · [Technischer Bericht im OpenBlood2-Projekt](https://github.com/demonixis/OpenBlood2/issues/27)

## Was du brauchst

- Deine eigenen Spieldaten von Blood II 2.1. Die Steam-Ausgabe unter Windows 11 wurde getestet. Andere Ausgaben funktionieren nur bei identischen Prüfsummen der benötigten Dateien. Die Erweiterung ist optional.
- [Akvens Upscale Pack v1.4](https://www.moddb.com/mods/blood-ii-the-chosen-upscale-pack/addons/blood-ii-the-chosen-upscale-pack-v14). Entpacke das Archiv und suche den Ordner, in dem **HD-TEX.REZ** und **HD-SKINS.REZ** direkt liegen. Du brauchst die HD-Menüdatei für diese Konvertierung nicht.
- [Node.js](https://nodejs.org/en/download) ab Version 22. Getestet mit 24.24.0. Zusätzliche npm-Pakete und Administratorrechte sind nicht erforderlich.
- Eine eigene Installation von [OpenBlood2 0.7.0](https://github.com/demonixis/OpenBlood2/releases/tag/v0.7.0) und etwa 1,2 GB freien Speicher für die neuen Archive.

Dieses Projekt enthält weder Spiel- noch Moddateien. Der Konverter lädt nichts herunter und startet keine Programme.

## 1. Archive erstellen

Entpacke das Quelltext-ZIP. Öffne PowerShell im Ordner mit `openblood2-hd.mjs`. Passe die drei Beispielpfade an. Der Zielordner muss neu oder leer sein.

```powershell
$game = 'C:\Games\Blood II'
$pack = 'C:\Games\Akven v1.4'
$hd = 'C:\Games\OpenBlood2-HD'

node .\openblood2-hd.mjs --game "$game" --pack "$pack" --out "$hd"
```

Liegen die beiden HD-Dateien bereits unter `Blood II\Custom`, kannst du `--pack "$pack"` weglassen. Ohne `BLOOD2NM.REZ` erzeugt das Programm automatisch nur das Hauptspielarchiv. Mit `--retail-only` kannst du die Erweiterung auch bei vorhandener Datei überspringen.

Wenn **Finished. Verified files** erscheint, hat der Konverter die Ergebnisse mit den getesteten Archiven verglichen. Bei einem Abbruch verwende bitte keine unvollständigen Dateien.

## 2. Mit eigenem HD-Profil starten

Verwende dasselbe PowerShell-Fenster, damit die Variablen aus Schritt 1 noch gesetzt sind. Passe den Pfad zur Installation von OpenBlood2 an. In diesem Ordner muss die `blood2.exe` des Ports liegen. Die folgenden Befehle legen den Speicherort des HD-Profils für dieses Fenster und die daraus gestarteten Programme fest.

```powershell
$port = 'C:\Games\OpenBlood2'
$env:BLOOD2_USER_DIR = Join-Path $hd 'Profile'
Set-Location -LiteralPath $port
```

**Hauptspiel**

```powershell
.\blood2.exe --data-dir "$game" --rez "$hd\Akven-OB2.REZ"
```

**The Nightmare Levels** benötigt die Erweiterung. Lade zuerst das Hauptspielarchiv. Wähle im Einzelspielermenü anschließend NIGHTMARES.

```powershell
.\blood2.exe --data-dir "$game" --nightmares --rez "$hd\Akven-OB2.REZ" --rez "$hd\Akven-NM.REZ"
```

Beginne im neuen HD-Profil eine neue Partie und richte dort deine Steuerung ein. Behalte für jeden Spielstand dasselbe Profil und dieselbe Reihenfolge der Archive. Für deine bisherige Version schließt du das PowerShell-Fenster und startest OpenBlood2 wie gewohnt. Hebe den Ordner `Profile` für deine HD-Spielstände auf.

**In Nightmares unterstützt OpenBlood2 0.7.0 [noch keine Spielstände](https://github.com/demonixis/OpenBlood2/blob/v0.7.0/src/game/saved_game.cpp#L74-L76).**

## 3. Fehler eingrenzen

Führe die Prüfungen im Ordner des Konverters aus. Der erste Befehl überprüft die Quelldateien und berechnet die Texturstufen, ohne etwas zu schreiben. Der zweite kontrolliert fertige Archive. Ergänze bei der zweiten Prüfung `--retail-only`, wenn du nur das Hauptspiel konvertiert hast.

```powershell
node .\openblood2-hd.mjs --game "$game" --pack "$pack" --check
node .\openblood2-hd.mjs --verify "$hd"
```

- **Fehlende Datei** – Prüfe, ob `BLOOD2.REZ`, `BLOOD2P.REZ` und `BLOOD2P2.REZ` im Spielordner liegen. Die beiden entpackten HD-Archive gehören in den unter `$pack` angegebenen Ordner.
- **Größe oder SHA-256 stimmt nicht** – Prüfe die Spielversion und das Modpaket. Die getesteten Größen und Prüfsummen stehen im Skript unter `INPUTS`. Bei Abweichungen bricht der Konverter ab.
- **Zielordner belegt** – Wähle einen neuen Ordner. Bestehende Dateien werden nicht überschrieben.
- **Originaltexturen oder Ladefehler** – Verwende vollständige Pfade zu den erzeugten Dateien. Die drei ursprünglichen HD-Archive sollten in den Startparametern des Ports nicht vorkommen.

## Was wurde getestet?

Alle 34 Hauptspiel- und 7 Erweiterungskarten bestanden kurze Start- und Grafiktests mit Vulkan, 2560 × 1440, High, Normal Maps und 4× MSAA. Der veröffentlichte Konverter erzeugte bytegenau dieselben Archive. Ein vollständiger Spieldurchlauf, der Mehrspielermodus und andere Portversionen sind ungeprüft.

Die Originalmenüs bleiben erhalten. Für ausgewählte Flächen auf 19 Karten und einige Modelle werden kleinere mitgelieferte Texturstufen verwendet. In der HD-Kopie von „Spooky Mansion“ entfällt der Chromeffekt an drei Objekten, weil der Port sonst das Laden abbricht.

[Referenzprüfsummen und technische Details](README.md#reference-outputs)

Behalte die erzeugten Archive auf deinem Rechner. Für einen Fehlerbericht genügen die Version des Konverters, der Dateiname und die Fehlermeldung ohne persönliche Pfade.

Vielen Dank an Akven und die Mitwirkenden an OpenBlood2. Dieses Projekt ist unabhängig von beiden.
