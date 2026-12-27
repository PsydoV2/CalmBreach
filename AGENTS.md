# CalmBreach: Anleitung für Agents

Unity 6 (6000.7.1f1, URP, UI Toolkit, neues Input System), C#, nur Windows. Ein entspannter Ego-Shooter gegen Computergegner. Zuerst hier lesen, dann ändern.

Die Projektleitung ist ein Mensch, spricht Deutsch, gibt die Aufträge und testet durch Spielen. Antworten, Commits, Kommentare, Dateinamen und Texte im Spiel sind auf Deutsch, Bezeichner im Code auf Englisch.

## Das Wichtigste

1. **Szenen, Prefabs, Meshes und Klänge entstehen aus Code** in `Assets/_Game/Editor`. Nie von Hand in Szenen oder Prefabs ändern: Der nächste Neuaufbau überschreibt es. Den Builder ändern und neu aufbauen.
2. **Das Spielgefühl steht in `GameFeelConfig`** (`Scripts/Core/GameFeelConfig.cs`, Werte in `Data/GameFeelConfig.asset`). Neue Werte dort als Feld mit `[Feel]` anlegen, keine Zahlen im übrigen Code verstreuen. Im Spiel selbst gibt es dafür bewusst kein Menü.
3. **Entscheidungen der Projektleitung** stehen weiter unten. Nicht zurückdrehen, auch wenn etwas anderes üblich ist.
4. **Jeder sichtbare Text** steht im Code auf Deutsch und braucht einen Eintrag in `Scripts/UI/English.cs`.
5. **Nach jeder Änderung testen** (`Testen.ps1 Geaendert`), in kleinen Schritten committen. Pushen nur, wenn die Projektleitung es sagt.

## Sparsam arbeiten

Die Projektleitung will möglichst wenig Text und Tokenverbrauch bei bestem Ergebnis:

- Im Chat nur das Ergebnis in wenigen Sätzen: was neu ist, was nicht ging, was sie selbst beurteilen muss. Keine Zwischenberichte, keine Dateilisten.
- Erst `Umriss.ps1` oder suchen, dann nur die nötigen Zeilen lesen. Nie ganze Szenen, Prefabs, Protokolle oder `git diff` nach einem Neuaufbau ausgeben.
- Mehrere Änderungen in einem Schritt schreiben, dann einmal testen. Neuaufbau und Tests zusammen im Hintergrund starten und auf das Ende warten.
- Bilder als Bogen ansehen (`Bilder.ps1`), einzeln nur bei Verdacht.
- Erst messen, dann ändern: Ein Test, der den gemeldeten Fehler zeigt, erspart mehrere Runden.

## Wo was liegt

| Ort | Inhalt |
|---|---|
| `Assets/_Game/Scripts/Core` | Dienste: `Game` (Zugriff auf alles), Ton, Effekte, Zeit, Einstellungen, Speichern, Steam |
| `Assets/_Game/Scripts/Player` | Eingabe (`Keys`, `GameInput`), Bewegung, Blick, Gesundheit, Taste F (`Interaction`, `Usable`) |
| `Assets/_Game/Scripts/Weapons`, `Gear` | Schießen, Rückstoß, sichtbare Waffe, Granaten, Schild, Ramme, Werfer, Anbauteile |
| `Assets/_Game/Scripts/House` | Einsatz (`Mission`, `Objective`), Gegner (`Enemy.*.cs`), Geiseln, Wetter, Laufbahn, Tutorial, Erfolge |
| `Assets/_Game/Scripts/Targets`, `Destruction` | Körper, Ragdoll, Blut, Türen, Trockenbau, Möbel, Glas |
| `Assets/_Game/Scripts/UI` | Oberflächen, Aussehen in `Assets/_Game/UI/Oberflaeche.uss` |
| `Assets/_Game/Art` | Shader (`Oberflaeche`, `Himmel`, `Lichtnebel`, `Schwebstaub`, `Rauch`), sonst nur Erzeugtes |
| `Assets/_Game/Editor` | Aufbau von allem Sichtbaren und Hörbaren, `ProjectSetup.cs` ist der Einstieg |
| `Assets/_Game/Tests` | PlayMode-Tests, Bilder zum Ansehen, Aufnahme des Trailers |
| `Assets/_Game/Data` | Werte von Waffen, Anbauteilen, Einsätzen und Spielgefühl |
| `Aufnahmen` | CC0-Rohaufnahmen, aus ihnen mischt `SoundMixer.cs` alle Geräusche |
| `Shop` | Material für Steam und der Weg dorthin |
| `Werkzeuge` | Skripte für Tests, Build und Neuaufbau |

Jeder Typ hat eine `<summary>` mit seiner Aufgabe. `Enemy`, `Weapon`, `WeaponView`, `FxDirector`, `TargetDummy` und `Tutorial` sind auf mehrere Dateien verteilt (`partial`).

## Werkzeuge

Alle mit `powershell -ExecutionPolicy Bypass -File Werkzeuge\<Name>.ps1`:

| Skript | Zweck |
|---|---|
| `Testen.ps1 Geaendert` | prüft, was zu den Änderungen gehört |
| `Testen.ps1 -Liste` | zeigt alle Testgruppen |
| `Testen.ps1 Bereit,Menue` | übersetzt, prüft diese Gruppen parallel, Exit 0 heißt alles grün |
| `Testen.ps1 Gegner2 -Wiederholen 3` | trennt Zufall von echten Fehlern |
| `Testen.ps1 Alle` | alles außer Bildern und Trailer, dauert lange |
| `Bauen.ps1` | Windows-Build, Startprobe, ZIP in `Builds` |
| `Neuaufbau.ps1` | baut alle Szenen, Prefabs und Klänge aus dem Editor-Code neu |
| `Umriss.ps1 Enemy,DoorTrap` | Typen und Methoden einer Datei mit Zeilennummern |
| `Bilder.ps1 schiessstand_*` | legt bis zu 16 Testbilder auf einen Bogen |

- Tests und Builds laufen in Kopien unter `Builds\Pruefung`, das Projekt darf dabei in Unity offen sein. Ergebnisse, Protokolle und Bilder liegen in `Builds\Pruefung\Ergebnis`. Jede Kopie braucht mehrere GB Platz, der Ordner darf jederzeit gelöscht werden.
- `-Ruhig` senkt die Priorität, wenn nebenher jemand spielt. `-Arbeiter` legt fest, wie viele Unity zugleich laufen (Standard 3).
- Gestartete Läufe dauern Minuten: im Hintergrund starten und warten.
- Der Unity Hub muss offen und angemeldet sein, sonst findet Unity keine Lizenz. Liegt Unity woanders, den Pfad in `UNITY_EDITOR` schreiben.
- `CalmBreach.exe` und Unity der Projektleitung nie beenden.

**Neuaufbau nur, wenn sich etwas in `Assets/_Game/Editor` geändert hat.** Er dauert etwa fünf Minuten und ändert rund hundert Dateien mit über einer Million Zeilen, auch wenn sich im Spiel nichts ändert. Vorher committen, danach den Code und das Ergebnis getrennt committen. Vorhandene Werte in `Data` bleiben erhalten, nur leere Felder werden gefüllt: Wer einen Standardwert im Code ändert, muss ihn auch im `.asset` ändern.

## Tests

`Testen.ps1 Geaendert` wählt die Gruppen selbst: alles, was zu den Änderungen seit dem letzten grünen Lauf gehört. Die Zuordnung steht in `Werkzeuge/Gruppen.txt`, neue Gruppen dort eintragen. Es nennt auch die Bildgruppen, die man danach ansehen soll.

- Die Gruppen mit „bilder“ prüfen kaum etwas, sie legen PNGs ab. **Ansehen**, bevor etwas Sichtbares als fertig gilt.
- `Testen.ps1 Bildzeit` allein laufen lassen: misst in 3440×1440, was jede Qualitätsstufe und jeder Effekt kostet (steht im Protokoll). Im Editor gemessen, also nur zum Vergleichen.
- Die Projektleitung spielt in 3440×1440. Oberflächen deshalb nicht nur in 16:9 ansehen: `Ueberlagerung` misst 21:9, 16:9, 16:10 und 4:3, `Breitbilder` legt Bilder in 21:9 ab. Schmalere Bildschirme als 16:9 bekommen in Ausrüstung und Einsatzauswahl die Klasse `slim`.
- Gegner handeln mit Zufall, und unter voller Last kippen zeitabhängige Tests. `Testen.ps1` wiederholt Rotes deshalb von selbst zweimal: einmal rot ist Zufall, mehrmals rot ist ein Fehler. Grenzwerte nicht lockern, nur damit es grün wird.
- Tests schreiben in eigene Speicherdateien, die Spielstände bleiben unberührt. Neue Speicherdateien in `RangeFixture.Load` genauso umleiten.
- Klang, Stimmen und Spielgefühl lassen sich messen, aber nicht beurteilen. Offen sagen, dass die Projektleitung es selbst hören oder spielen muss.

## Wenn etwas Neues dazukommt

- **Text:** Übersetzung in `English.cs`, die Gruppe `Sprache` findet fehlende.
- **Waffe, Anbauteil, Tarnung:** eigene Rückstoßwerte (`WeaponData`, `AttachmentData`), Preis in `Career.cs`, falls es freigeschaltet werden soll. Ohne Preis hat es jeder.
- **Mechanik:** ein Schritt im Tutorial (`Tutorial.Steps.cs`). Er gilt erst, wenn der Spieler es wirklich getan hat.
- **Taste:** in `Keys.cs`, dann ist sie von selbst umbelegbar. Spielcode fragt Eingaben über `GameInput` ab, nie direkt bei Tastatur oder Maus.
- **Ziel:** von `Objective` ableiten, mit `Task`, `Remaining` und `Detail` für die Übersicht, `Thing` und `Places` für die Wegweiser (`Leads`). Benutzbares von `Usable`, was im Schießstand ein Menü öffnet, von `Station` (Einsatztafel, Werkbank).
- **Karte:** `MissionInfo`, in `RangeBuilder.Scenes` eintragen, mit `FinishMission` abschließen, freier Luftraum über dem Start für den Anflug, Stromkasten außen (`BuildFuseBox`), Plätze für Schildträger und Scharfschützen, verdrahtbare Türen. Am Landepunkt darf niemand den Spieler von selbst entdecken.
- **Startplätze:** `StartPoint` an `FinishMission` geben, auch dort darf niemand den Spieler von selbst entdecken. Der Grundriss entsteht dann von allein (`PlanBuilder`).
- **Auftrag:** in `Orders.cs`, als `Objective` zur Laufzeit, damit er auf jeder Karte geht. Bestwerte stehen unter `Mission.RecordKey`.
- **Musik für den Einsatz:** Stück in `MusicMixer.cs` mit Namen `music_mission_…`, dazu den Namen bei `musicMore` in `RangeBuilder.cs`. Gewechselt wird dann von allein.
- **Kleidung:** je Karte in `OutfitBuilder.cs`, die rote Mütze bleibt überall.
- **Grobe Kollision:** Ist sie größer als das Aussehen, trägt `SkinBuilder` von selbst `Skin` ein, damit kein Einschuss in der Luft hängt. Wer selbst Strahlen für Treffer schickt, fragt danach `Skin.Find`.
- **Material:** immer über `Palette`, nie mit eigenem Shader. Welche Struktur es bekommt, entscheidet der Name (`SurfaceMixer.Recipes`, erster Treffer gilt), für etwas Neues dort ein Wort ergänzen.
- **Grafik einer Karte:** `GraphicsBuilder.Finish` unmittelbar vor dem Speichern, das findet Räume für Spiegelungen und spiegelnde Böden. Lampen gehören unter „Licht“, sonst werfen sie nie Schatten.
- **Möbel:** zerbrechlich über `Furniture()` und `Fracture.Mark`, Ausnahmen stehen in `Fracture.Firm`. `Durchdringung` findet Möbel in Möbeln oder Wänden, verstellte Türen und flimmernde Flächen. Gleiche Ebenen trennt `Flicker.Settle` vor dem Zusammenfassen.
- **Geräusch:** aus echten Aufnahmen mischen, Varianten mit `SaveEven` gleich laut machen, Quelle in `Aufnahmen/QUELLEN.md`. Nur CC0, Downloads vorher freigeben lassen.
- **Ruf:** für alle vier Sprecher (`voice_<wort>_0` bis `_3`, je zwei aus derselben Aufnahme), Untertitel in `Captions.cs`.
- **Erfolg:** `Feats.cs`, Bild in `FeatArt.cs`, Zeile in `Shop/ERFOLGE.md`. API-Namen nach der Veröffentlichung nie ändern.
- **Sichtbare Bewegung:** weich mit `Spring`, `Curve` oder SmoothDamp statt MoveTowards. Für Zähler und einfaches Ausblenden ist MoveTowards in Ordnung.
- **Zeit:** `Time.timeScale` schreibt nur `TimeController`.

## Was die Projektleitung entschieden hat

Alles aus dem ersten Auftrag und den Rückmeldungen nach dem Spielen:

- **Gefühl:** ruhig, befriedigend, entspannt. Kein Alarm, kein Herzschlag, kein rotes Blinken. Warmes Licht, Lo-Fi-Musik.
- **Tempo:** ruhig. Gehen 2,7 und Sprinten 4,6 m/s, vorher war es „einfach viel zu schnell“.
- **Zeitlupe:** nur auf Tastendruck (Fokus), nie von selbst.
- **HUD:** „sehr minimalistisch“. Anzeigen erscheinen nur bei Bedarf (`Fader`), keine Kästen, nichts dauerhaft. Tab zeigt im Einsatz, was noch offen ist.
- **Suchen:** Minutenlang nach Beweisen, Geiseln oder der Bombe zu suchen macht keinen Spaß. Wegweiser zeigen Nahes mit Tab, ohne Gegner im Haus alles, dann auch ab und zu von selbst.
- **Türen:** stehen nie im Weg. Offene lassen sich beiseiteschieben und halten den Spieler nicht auf (Ebene `Ajar`).
- **Löcher:** Wo ein Loch groß genug aussieht, passt auch eine Granate hindurch.
- **Klang:** echte Aufnahmen statt künstlicher Töne, wie unter einem taktischen Helm gehört, aber nicht dumpfer als jetzt. Hülsen leise. Kein durchgehendes Rauschen als Umgebungston, nur einzelne Geräusche mit Stille dazwischen.
- **Türfallen:** sollen eine echte Gefahr sein. Gegner hängen den Draht nur aus und spannen ihn hinter sich wieder.
- **Taste F:** fordert auch zum Aufgeben auf, wenn man auf einen Gegner zielt.
- **Geiseln:** rufen ab und zu um Hilfe, damit man sie leichter findet.
- **Start:** Ladebildschirm (`Boot`), dann immer im Schießstand, dort wählt man Einsätze. Nur der allererste Start führt ins Tutorial.
- **Karten:** eher groß und anspruchsvoll als klein.
- **Blut und Ragdolls:** erwünscht und realistisch. Bei Blutmenge 0 ist alles Blut weg, auch am Visier.
- **Zerstörung:** Kugeln gehen durch Türen und Trockenbau und hinterlassen echte Löcher. Sprengungen zerlegen auch die Einrichtung dahinter.
- **Rückstoß:** deutlich spürbar, je nach Waffe, Haltung und Anbauten verschieden.
- **Schwierigkeit:** Gelassen bleibt entspannt, Fordernd und Meisterlich sind wirklich schwer. Gegner sollen Schüsse orten, Deckung suchen und von dort feuern, nicht auf den Spieler zulaufen.
- **Animationen:** sauber und mit Details. Sichtbare Patronen und Magazine folgen dem echten Vorrat.
- **Ausbau vom 26.12.2026:** Abschluss am Fahrzeug, Grundriss mit Startplätzen, Zwischenstand auf Gelassen, Laufbahn mit Statistik, Parcours, Klettern, Rufen, Komfortregler und neue Aufträge auf den vorhandenen Karten statt weiterer Karten oder Waffen.
- **Grafik vom 26.12.2026:** berechnete Oberflächen mit Struktur und Rauheit, Himmel mit hohem Helligkeitsumfang, weiche Schatten auch von Lampen, echte Spiegelungen, durchscheinende Haut, Lichtnebel, Staub, Bewegungsunschärfe (regelbar) und Farblook. Alles gerechnet, keine geladenen Bilder.
- **Signieren der EXE:** nicht gewünscht.

Von Agents festgelegt und von der Projektleitung nicht beanstandet, also mit gutem Grund änderbar: Bomben haben nur auf Fordernd und Meisterlich eine Frist. Gegner kündigen sich mit einer kurzen Schrecksekunde an. Scharfschützen blitzen vor dem Schuss und töten nie mit einem Treffer. Granaten fliegen nie auf Geiseln. Auch abgebrochene Einsätze bringen Punkte. Hitstop hält nur die Welt an, nie den Spieler.

## Stand

- Version 1.0.0 seit dem 27.12.2026, auf Wunsch der Projektleitung. Die Shop-Texte sprechen noch vom Early Access.
- Die Veröffentlichung auf Steam ist vorbereitet, aber noch nicht geschehen. Es fehlt das Steam-Konto der Projektleitung, deshalb steht `AppId` in `SteamLink.cs` auf 0 und die Anbindung ist noch nie echt getestet.
- Noch ohne Urteil der Projektleitung: Musik, Stimmen, Tutorial, Laufbahn, Trailer, das Institut, der ganze Ausbau die neue Grafik vom 26.12.2026, Wegweiser und schiebbare Türen.
- Mindestanforderungen in den Shop-Texten sind geschätzt.
- Das Spiel verschickt nichts von allein. `Bauen.ps1` prüft das bei der Startprobe, solange nicht schon ein CalmBreach läuft.
- Nach dem Öffnen in Unity können `Packages/packages-lock.json`, `ProjectSettings/ProjectSettings.asset` und `ProjectSettings/UIToolkitProjectSettings.asset` als geändert auftauchen. Das schreibt Unity selbst, nicht nebenbei mitcommitten.

## Commits

Eine Zeile auf Deutsch, die sagt, was sich fürs Spiel ändert. Ein Schritt je Commit. Binärdateien laufen über Git LFS (`.gitattributes`).
