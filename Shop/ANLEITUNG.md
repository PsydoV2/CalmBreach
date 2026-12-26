# CalmBreach auf Steam bringen

In diesem Ordner liegt alles für die Shop-Seite. Konto, Gebühr, Steuerangaben und das Veröffentlichen musst du selbst erledigen.

## Was wo liegt

| Datei | Wofür |
|---|---|
| `Trailer English.mp4`, `Trailer Deutsch.mp4` | Trailer, 1080p mit 60 Bildern, 48 Sekunden, alles echtes Spielgeschehen |
| `Bilder/` | Titelbilder in den Größen, die Steam verlangt. Die Größe steht im Dateinamen |
| `Bilder/Screenshots/` | zehn Screenshots mit 1920 × 1080 |
| `Bilder/Erfolge/` | Bilder der Erfolge, farbig und grau |
| `Text English.md`, `Text Deutsch.md` | Beschreibungen, Antworten zum Early Access, KI-Angaben, Systemanforderungen |
| `ERFOLGE.md` | alle 22 Erfolge zum Eintragen |

## 1. Konto und App

1. Auf partner.steamgames.com als Entwickler anmelden, Angaben zu Person, Steuer und Bank ausfüllen.
2. Die Gebühr von 100 $ für das Spiel bezahlen. Steam erstattet sie nach 1.000 $ Umsatz.
3. Du bekommst eine App-Nummer. Zwischen Zahlung und Veröffentlichung müssen mindestens 21 Tage liegen.

## 2. App-Nummer ins Spiel eintragen

In `Assets/_Game/Scripts/Core/SteamLink.cs` steht:

```csharp
public static readonly uint AppId = 0;
```

Die 0 durch deine Nummer ersetzen und das Spiel neu bauen (Menü CalmBreach). Solange dort 0 steht, bleibt Steam aus und das Spiel läuft ganz normal.

**Danach unbedingt ausprobieren.** Die Verbindung ließ sich ohne App-Nummer noch nicht mit Steam testen. Das Spiel aus Steam starten und prüfen:

- Umschalt+Tab öffnet das Overlay, und das Spiel hält an.
- Ein Erfolg erscheint, zum Beispiel „Eingewiesen“ nach dem Tutorial.
- Der Spielstand taucht auf einem zweiten PC wieder auf.

## 3. Shop-Seite füllen

1. Texte, Bilder, Screenshots und Trailer aus diesem Ordner eintragen.
2. Den Fragebogen zu den Inhalten ausfüllen: Gewalt gegen menschliche Figuren, Blut. Ohne ihn ist das Spiel in Deutschland nicht sichtbar.
3. KI-Nutzung angeben, der Text dafür steht in den Textdateien.
4. Sprachen: Oberfläche und Untertitel auf Deutsch und Englisch. Die Rufe der Figuren sind Englisch, also „Full Audio“ nur bei Englisch.
5. Funktionen: Einzelspieler, Steam-Erfolge, Steam Cloud, teilweise Controller-Unterstützung.
6. Vorschläge für Tags: Early Access, Tactical, FPS, Singleplayer, Low-poly, Relaxing, Shooter, Destruction, Stylized, Action.

## 4. Spielstände in der Cloud

Unter „Steam Cloud“ die Auto-Cloud einrichten, Kontingent zum Beispiel 1 MB und 20 Dateien:

| Root | Unterordner | Muster |
|---|---|---|
| `WinAppDataLocalLow` | `CalmBreach/CalmBreach` | je eine Zeile für `laufbahn.json`, `bestwerte.json`, `erfolge.json`, `loadout.json`, `tutorial.json`, `statistik.json` |

`einstellungen.json` bleibt absichtlich draußen, denn Auflösung und Grafik passen nur zum jeweiligen PC.

## 5. Spiel hochladen

1. Den Inhalt von `Builds/Windows` mit SteamPipe hochladen (Steamworks SDK, Ordner `tools/ContentBuilder`, oder über die Webseite als ZIP). Ordner mit `DontShip` oder `DoNotShip` im Namen gehören nicht dazu. In `Builds/CalmBreach-Windows.zip` fehlen sie schon.
2. Startoption: `CalmBreach.exe`, Windows, 64 Bit.

## Datenschutz

Das Spiel schickt von allein nichts ins Netz, das ist am fertigen Build geprüft. Unitys Statistik und Diagnose sind ausgeschaltet. Das gilt für Builds über das Menü CalmBreach. Wer über Unitys eigenes Build-Fenster baut, schaltet dort „Diagnostic Data“ auf „Disabled“. Mit eingetragener App-Nummer spricht das Spiel außerdem mit Steam.

## 6. Termine

- Die Seite muss mindestens zwei Wochen als „Demnächst“ sichtbar sein. Länger ist besser, weil sich in dieser Zeit Wunschlisten sammeln.
- Steam prüft die Shop-Seite und das Spiel. Das dauert meist drei bis fünf Werktage, also mindestens sieben Tage vorher einreichen.

## Vor der Veröffentlichung

- **Mindestanforderungen messen.** Die Werte in den Texten sind geschätzt.
- **Leute spielen lassen,** die es noch nicht kennen.
- **Titelbild überdenken.** Es ist aus dem Spiel gerendert. Es entscheidet am stärksten, ob jemand klickt, eine Illustratorin oder ein Illustrator kann hier viel herausholen.
- **Namen prüfen.** Ob „CalmBreach“ als Marke oder Spielname schon vergeben ist, wurde nicht geprüft.

## Trailer und Bilder neu erstellen

Nötig, wenn sich das Aussehen des Spiels deutlich ändert. Alles liegt in `Assets/_Game/Tests`: `FilmClips.cs` spielt die Szenen, `FilmCut.cs` schneidet sie, `FilmArt.cs` malt die Titelbilder, `FeatArt.cs` die Erfolge. Gestartet wird es wie die Tests mit `Werkzeuge\Testen.ps1`, die Ergebnisse liegen danach in `Builds\Pruefung\Ergebnis\Bilder`:

1. Umgebungsvariablen setzen: `CALM_SPRACHE` auf `en` oder `de`, `CALM_FILM` auf einen Ordner, der genauso endet, zum Beispiel `C:/Film/en`.
2. Kategorien `Film1` bis `Film7` aufnehmen, je Sprache einmal.
3. Kategorie `Kunst` malen und `ende.png` aus den Ergebnissen nach `C:/Film/ende.png` legen, das ist der Hintergrund am Schluss.
4. Kategorien `SchnittEn` und `SchnittDe` schneiden.
