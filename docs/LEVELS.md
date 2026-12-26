# Test results by map · 2.0.0

[English guide](../README.md) · [Deutsche Anleitung](../README.de.md) · [Test method and limits](../VERIFICATION.md)

**41 maps loaded and rendered.** Each row represents a separate level start and a separate 60-frame Vulkan sweep with the optional detail and menu archives enabled. The last column gives the engine’s reported GPU texture bytes for that short run. It excludes other GPU allocations. It is not a full-level peak or a minimum VRAM requirement.

The two count columns show how often the converter chose a smaller supplied texture level for the map. A dash means the optional detail layer does not replace that map. The same texture can count on more than one map.

**Alle 41 Karten wurden geladen und kurz gerendert.** Die beiden Zahlen pro Karte geben an, wie viele Texturzuordnungen eine kleinere Stufe verwenden. Ein Strich bedeutet, dass es für diese Karte keine zusätzliche Detailversion gibt. Die letzte Spalte zeigt den vom Spiel gemeldeten Texturspeicher im kurzen Test.

[Original screenshot](https://github.com/user-attachments/assets/b29c7d9b-3e21-46b8-8445-480ceb2c20af) · [HD screenshot](https://github.com/user-attachments/assets/88a820c9-566c-42a3-8b8f-cedb45de8ad4) · [Upstream compatibility notes](https://github.com/demonixis/OpenBlood2/issues/27)

## The Chosen

| Map | Loaded from | Start | Render | Base HD | Extra detail | Texture bytes |
| --- | --- | :---: | :---: | ---: | ---: | ---: |
| `01_subwaya.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 125,162,308 |
| `02_cityhub.dat` | `Akven-Detail.REZ` | OK | OK | 160 | 146 | 256,815,044 |
| `02_cityhubb.dat` | `Akven-Detail.REZ` | OK | OK | 116 | 106 | 256,968,324 |
| `02_cityhubc.dat` | `Akven-Detail.REZ` | OK | OK | 129 | 117 | 257,328,772 |
| `03_museum.dat` | `Akven-Detail.REZ` | OK | OK | 73 | 60 | 256,957,356 |
| `04_steamtunnels.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 204,376,452 |
| `05_cdm.dat` | `Akven-Detail.REZ` | OK | OK | 30 | 25 | 254,684,076 |
| `05_cdmb.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 136,358,276 |
| `06_airship1.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 152,457,860 |
| `06_airship2.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 173,526,788 |
| `07_cathedral.dat` | `Akven-Detail.REZ` | OK | OK | 8 | 4 | 253,437,252 |
| `08_subwayb.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 112,139,588 |
| `09_abandoned_buildings.dat` | `Akven-Detail.REZ` | OK | OK | 230 | 218 | 256,089,284 |
| `10_sewagetreatmentplant.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 177,753,732 |
| `11_slaughter_house.dat` | `Akven-Detail.REZ` | OK | OK | 129 | 121 | 256,602,692 |
| `12_train_station.dat` | `Akven-Detail.REZ` | OK | OK | 218 | 202 | 254,540,036 |
| `12_train_stationb.dat` | `Akven-Detail.REZ` | OK | OK | 16 | 8 | 256,482,308 |
| `13_downtown.dat` | `Akven-Detail.REZ` | OK | OK | 97 | 88 | 255,902,404 |
| `14_subwayc.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 140,019,012 |
| `15_crypt.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 105,200,324 |
| `16_bridge.dat` | `Akven-Detail.REZ` | OK | OK | 126 | 115 | 257,035,716 |
| `17_entrance.dat` | `Akven-Detail.REZ` | OK | OK | 52 | 38 | 256,698,212 |
| `18_temple.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 201,509,444 |
| `19_lobby.dat` | `Akven-Detail.REZ` | OK | OK | 34 | 28 | 252,288,940 |
| `19_lobbyb.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 135,689,412 |
| `19_lobbyc.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 131,407,876 |
| `20_powerstation.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 172,974,660 |
| `21_laboratory.dat` | `Akven-Detail.REZ` | OK | OK | 15 | 10 | 252,271,748 |
| `22_office.dat` | `Akven-Detail.REZ` | OK | OK | 4 | 0 | 250,886,692 |
| `23_rooftop.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 106,310,852 |
| `24_ancientcity.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 214,856,388 |
| `24b_arena.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 87,039,236 |
| `25_ancientone.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 65,088,836 |
| `end.dat` | `Akven-OB2.REZ` | OK | OK | – | – | 58,582,916 |

## The Nightmare Levels

| Map | Loaded from | Start | Render | Base HD | Extra detail | Texture bytes |
| --- | --- | :---: | :---: | ---: | ---: | ---: |
| `caleb1_cc_c.dat` | `Akven-NM.REZ` | OK | OK | – | – | 190,030,532 |
| `caleb2_cc_c.dat` | `Akven-NM.REZ` | OK | OK | – | – | 201,019,940 |
| `end.dat` | `Akven-NM.REZ` | OK | OK | – | – | 58,582,916 |
| `endboss_cc_c.dat` | `Akven-NM.REZ` | OK | OK | – | – | 63,087,492 |
| `gabby_cc_g.dat` | `Akven-Detail-NM.REZ` | OK | OK | 18 | 9 | 256,713,860 |
| `ishmael_cc_i.dat` | `Akven-Detail-NM.REZ` | OK | OK | 27 | 17 | 255,993,668 |
| `ophelia_cc_o.dat` | `Akven-Detail-NM.REZ` | OK | OK | 88 | 78 | 255,873,732 |

## Coverage

A total of 1,570 assignments used smaller texture levels in the 19 affected maps. Extra detail brings that count down to 1,390. The other 22 maps continue to use their existing HD variants. This test covers loading and short rendering runs. It cannot verify triggers, save compatibility, late encounters or full campaign progression.

The captures illustrate the change from stock to HD. The layout and locations remain those of the original game. All rights to the game and mod artwork remain with their respective owners.
