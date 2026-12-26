# CalmBreach

Entspannter Singleplayer-Shooter gegen Computergegner in stilisierter Low-Poly-Optik, für Windows. Ausrüstung wählen, Gebäude stürmen, Gegner ausschalten, Geiseln befreien, Auswertung, noch einmal.

Stand: Version 0.9.0. Schießstand, Tutorial und fünf Einsätze (Wohnhaus, Hotel, Büro, Lagerhalle, Institut), drei Aufträge je Karte, Laufbahn, täglicher Einsatz, Deutsch und Englisch.

## Loslegen

Gebraucht werden Windows, [Git LFS](https://git-lfs.com) und Unity **6000.7.1f1** mit „Windows Build Support (Mono)“, am einfachsten über den Unity Hub.

```powershell
git lfs install
git clone https://github.com/PsydoV2/CalmBreach.git
```

Den Ordner im Unity Hub öffnen (der erste Import dauert einige Minuten) und auf Play drücken. Das Spiel beginnt immer im Schießstand.

## Testen und bauen

Der Unity Hub muss dabei offen und angemeldet sein, sonst fehlt Unity die Lizenz.

```powershell
powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 -Liste
powershell -ExecutionPolicy Bypass -File Werkzeuge\Testen.ps1 Bereit,Menue,Sprache
powershell -ExecutionPolicy Bypass -File Werkzeuge\Bauen.ps1
```

Der Build liegt danach in `Builds\Windows`, die ZIP zum Weitergeben in `Builds\CalmBreach-Windows.zip`.

## Mehr

- [AGENTS.md](AGENTS.md): Aufbau, Regeln und Entscheidungen. Pflichtlektüre, bevor jemand etwas ändert, ob Mensch oder KI.
- [Werkzeuge/LIESMICH.txt](Werkzeuge/LIESMICH.txt): Anleitung für Spielerinnen und Spieler, liegt der ZIP bei.
- [Shop/ANLEITUNG.md](Shop/ANLEITUNG.md): der Weg auf Steam, Trailer, Bilder und Texte.
- [Aufnahmen/QUELLEN.md](Aufnahmen/QUELLEN.md): Herkunft aller Geräusche (CC0).

Mitgeliefert: Schrift Barlow (OFL), Steamworks.NET (MIT) und `steam_api64.dll` (© Valve).
