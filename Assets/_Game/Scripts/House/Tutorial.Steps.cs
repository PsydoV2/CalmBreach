using System;
using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Was die Einweisung zeigt, in der Reihenfolge des Rundgangs.</summary>
    public sealed partial class Tutorial
    {
        /// <summary>Räume im Rundgang, passend zu rooms.</summary>
        public enum Place { Schießbahn, Türen, Granaten, Dunkel, Festnahme, Geisel, Zugriff }

        const int Suspect = 0, Guard = 1, Bearer = 2; // Plätze in mission.enemies
        const string Spare = "Vorsicht, nicht auf die Geisel schießen.", Alive = "Er wird lebend gebraucht. Gleich noch einmal: nur zielen.", Clicked = "Das war zum Glück nur eine Übungsladung. Tür schließen und erst den Draht durchtrennen.";
        /// <summary>Alle Hinweise, die dazwischenkommen können.</summary>
        public static readonly string[] Warnings = { Spare, Alive, Clicked };

        PlayerController Player => mission.player;
        Arsenal Arsenal => mission.player.arsenal;
        Hostage Hostage => mission.hostages[0];

        Enemy suspectModel;
        int fallen, fallenInFocus, climbs, calls;
        bool shotThrough, clicked;
        DoorTrap wired;
        float replaceAt;
        SmokeCloud haze;

        static Line Do(Act key, string text, Func<bool> check) => Do(new[] { key }, () => text, check);
        static Line Do(Act[] keys, Func<string> text, Func<bool> check) => new Line { Keys = keys, Text = text, Check = check };

        /// <summary>Erst erfüllt, wenn etwas zusammengenommen so viele Sekunden lang so war.</summary>
        static Func<bool> For(float seconds, Func<bool> state)
        {
            float held = 0f;
            return () =>
            {
                if (state()) held += Time.unscaledDeltaTime;
                return held >= seconds;
            };
        }

        float Pace => Vector3.ProjectOnPlane(Player.motor.Velocity, Vector3.up).magnitude;
        Rect At(Place place) => rooms[(int)place];

        List<Step> Plan()
        {
            foreach (var dummy in lane.members) dummy.Died += _ =>
            {
                fallen++;
                if (Game.I.clock.FocusOn) fallenInFocus++;
            };
            void Pierced(TargetDummy _) => shotThrough |= Player.transform.position.z < At(Place.Türen).yMax;
            foreach (var dummy in behind.members)
            {
                dummy.Hurt += Pierced;
                dummy.Died += Pierced;
            }
            Hostage.dummy.Hurt += _ => Warn(Spare);
            suspectModel = mission.enemies[Suspect];

            var plan = new List<Step>
            {
                new Step
                {
                    Title = "Bewegen",
                    Note = () => Keys.PadUsed ? "Mit dem rechten Stick siehst du dich um." : "Mit der Maus siehst du dich um.",
                    Lines = new[]
                    {
                        Do(new[] { Act.Vorwärts, Act.Links, Act.Rückwärts, Act.Rechts }, () => "Gehen", For(1.2f, () => Pace > 0.8f)),
                        Do(Act.Sprinten, "Beim Gehen: rennen", For(0.8f, () => Player.motor.Sprinting))
                    }
                },
                new Step
                {
                    Title = "Haltung",
                    Note = () => "Geduckt und liegend fällst du später auf und schießt ruhiger. Schleichend hört dich kaum jemand.",
                    Lines = new[]
                    {
                        Do(Act.Ducken, "Ducken", () => Player.motor.Stance == Stance.Geduckt),
                        Do(new[] { Act.Hinlegen }, () => Keys.Name(Act.Hinlegen) == Keys.Name(Act.Ducken) ? "Halten: hinlegen" : "Hinlegen", () => Player.motor.Stance == Stance.Liegend),
                        Do(Act.Schleichen, "Halten: schleichen", For(0.8f, () => Player.motor.Sneaking && Pace > 0.3f))
                    }
                },
                new Step
                {
                    Title = "Lehnen",
                    Note = () => "So siehst du um eine Ecke und zeigst kaum etwas von dir.",
                    Lines = new[]
                    {
                        Do(Act.LehnenLinks, "Nach links lehnen", () => Player.look.Lean < -0.6f),
                        Do(Act.LehnenRechts, "Nach rechts lehnen", () => Player.look.Lean > 0.6f)
                    }
                },
                new Step
                {
                    Title = "Klettern",
                    Note = () => "Über Fensterbänke, Tresen und niedrige Mauern kommst du hinüber. Eine heile Scheibe geht dabei laut zu Bruch.",
                    Begin = () => climbs = Player.motor.Climbs,
                    Lines = new[] { Do(Act.Springen, "Dicht vor der Mauer im Garten: hinüberklettern", () => Player.motor.Climbs > climbs) }
                },
                new Step
                {
                    Title = "Türen",
                    Note = () => "Antippen öffnet leise. Halten tritt sie ein, das ist laut, dafür taumelt, wer dicht dahinter steht.",
                    Lines = new[] { Do(Act.Benutzen, "Haustür öffnen", () => front.Open) }
                },
                new Step
                {
                    Title = "Schießen",
                    Note = () => "Ein bis drei Treffer reichen, am Kopf genügt meist einer.",
                    Room = At(Place.Schießbahn),
                    Way = "Geh hinein.",
                    Arrive = () => fallen = 0,
                    Lines = new[]
                    {
                        Do(Act.Zielen, "Zielen", For(0.3f, () => Arsenal.AimBlend > 0.8f)),
                        Do(new[] { Act.Schießen }, () => $"Zwei Puppen umlegen, {Mathf.Min(2, fallen)} von 2", () => fallen >= 2),
                        Do(Act.Nachladen, "Nachladen", () => Arsenal.Current.Gun is Weapon gun && gun.Reloading)
                    }
                },
                new Step
                {
                    Title = "Rückstoß",
                    Note = () => "Kurze Stöße fangen sich von selbst. Bei langen steigt die Waffe und zieht zur Seite, halte dagegen. Am ruhigsten liegt sie im Anschlag, geduckt und liegend, am wildesten aus der Hüfte und im Gehen.",
                    Lines = Bursts()
                },
                new Step
                {
                    Title = "Fokus",
                    Note = () => "Um dich herum wird alles langsam. Jeder Ausgeschaltete lädt ihn wieder auf.",
                    Begin = () => { lane.ResetAll(); fallenInFocus = 0; },
                    Tick = () =>
                    {
                        // Beim Üben geht er nie aus.
                        if (!Game.I.clock.FocusOn) Game.I.clock.AddCharge(1f);
                    },
                    Lines = new[]
                    {
                        Do(Act.Fokus, "Fokus einschalten", () => Game.I.clock.FocusOn),
                        Do(Act.Schießen, "Im Fokus eine Puppe umlegen", () => fallenInFocus > 0)
                    }
                },
                new Step
                {
                    Title = "Waffen wechseln",
                    Note = () => "Die Pistole ist schneller gezogen als das Gewehr nachgeladen. Welches Spezialgerät du mitnimmst, bestimmst du vor dem Einsatz.",
                    Lines = Weapons(),
                },
                new Step
                {
                    Title = "Gekippt zielen",
                    Note = () => "Um 45 Grad gekippt siehst du am Visier vorbei und zielst nur mit dem Laser. Das geht mit jeder Waffe. Die Pistole hat ihren schon dabei.",
                    Begin = lane.ResetAll,
                    Lines = Tilted(),
                    End = () => gates[0].Sink()
                },
                new Step
                {
                    Title = "Türkamera",
                    Note = () => "Vor jeder geschlossenen Tür kannst du nachsehen, wer dahinter steht. " + (Keys.PadUsed ? "Der rechte Stick" : "Die Maus") + " dreht das Bild.",
                    Room = At(Place.Türen),
                    Begin = WireUp,
                    Tick = WatchWire,
                    Lines = new[] { Do(Act.Türkamera, "Vor der Tür halten: durchsehen", For(0.7f, () => DoorCamera.Reached > 0.9f || inner.Breached)) }
                },
                new Step
                {
                    Title = "Verdrahtete Türen",
                    Note = () => "Hinter manchen Türen steht eine Ladung. Hängt ein Draht an der Klinke, geh dicht heran und durchtrenne ihn, bevor du öffnest. Oder nimm einen anderen Weg.",
                    Tick = WatchWire,
                    Skip = Unwire,
                    Lines = new[] { Do(Act.Benutzen, "An der Klinke halten: Draht durchtrennen", () => wired.Disarmed || inner.Breached) },
                    End = Unwire
                },
                new Step
                {
                    Title = "Durch Wände schießen",
                    Note = () => "Türen und dünne Innenwände halten keine Kugel auf. Das gilt auch für die der Gegner.",
                    Lines = new[] { Do(Act.Schießen, "Durch die Tür eine Puppe treffen", () => shotThrough) }
                },
                new Step
                {
                    Title = "Eintreten",
                    Note = () => "Aus dem Rennen genügt antippen.",
                    Lines = new[] { Do(new[] { Act.Benutzen }, () => inner.Open && !inner.Breached ? "Tür erst schließen, dann halten" : "Halten: Tür eintreten", () => inner.Breached) },
                    End = () => gates[1].Sink()
                },
                new Step
                {
                    Title = "Granaten",
                    Note = () => "Drücken holt sie hervor, loslassen wirft. Blend blendet auch dich, Rauch nimmt allen die Sicht, Splitter reißt dünne Wände auf. Vor beiden, Blend und Splitter, rennen Gegner aus ihrer Deckung.",
                    Room = At(Place.Granaten),
                    Arrive = () => Arsenal.grenades.Refill(1, 1, 1),
                    Lines = new[]
                    {
                        Do(Act.Blend, "Blendgranate werfen", () => Arsenal.grenades.Left(GrenadeKind.Blend) == 0),
                        Do(Act.Rauch, "Rauchgranate werfen", () => Arsenal.grenades.Left(GrenadeKind.Rauch) == 0),
                        Do(Act.Splitter, "Splittergranate werfen", () => Arsenal.grenades.Left(GrenadeKind.Splitter) == 0)
                    }
                },
                new Step
                {
                    Title = "Granatwerfer",
                    Note = () => "Er trägt Splitter, Blend und Tränengas in einer Trommel. Aus der Nähe prallt eine Granate erst ab, ab fünf Metern zündet sie beim Aufschlag.",
                    Room = At(Place.Granaten),
                    Arrive = () => Arsenal.launcher.Refill(),
                    Lines = Launching()
                },
                new Step
                {
                    Title = "Tränengas",
                    Note = () => "Wer keine Maske trägt, hustet, rennt hinaus und trifft kaum noch. Du auch. Auf höheren Stufen kommen manche Gegner mit Maske.",
                    Room = At(Place.Granaten),
                    Tick = Fumigate,
                    Lines = new[]
                    {
                        Do(new[] { Act.Gasmaske }, () => Keys.PadUsed ? "Ins Gas gehen, sie sitzt dann von allein" : "Gasmaske aufsetzen", () => Game.I.gasMask.Worn >= 1f),
                        Do(new[] { Act.Vorwärts }, () => "Mit Maske durchs Gas gehen", For(1f, () => Game.I.gasMask.Worn >= 1f && Game.I.gasMask.Gas > 0.1f))
                    },
                    End = () =>
                    {
                        SmokeCloud.ClearAll();
                        Game.I.gasMask.Wear(false);
                        gates[2].Sink();
                    }
                },
                new Step
                {
                    Title = "Im Dunkeln",
                    Note = () => "Bei jedem Einsatz hängt außen am Haus so ein Kasten. Ohne Strom sind die Gegner erst blind und sehen auch danach schlecht. Dein Licht verrät dich, das Nachtsichtgerät nicht.",
                    Room = At(Place.Dunkel),
                    Arrive = Douse,
                    Lines = new[]
                    {
                        Do(Act.Benutzen, "Am Kasten halten: Strom abschalten", () => !mission.sky.Power),
                        Do(Act.Licht, "Licht an der Waffe", For(0.5f, () => mission.Shining)),
                        Do(Act.Nachtsicht, "Nachtsichtgerät", For(0.8f, () => Game.I.nightVision.On))
                    },
                    End = () =>
                    {
                        mission.Switch(true);
                        if (Game.I.nightVision.On) Game.I.nightVision.Toggle();
                        gates[3].Sink();
                    }
                },
                new Step
                {
                    Title = "Festnehmen",
                    Note = () => "Wer ruhig ins Visier genommen wird, gibt oft auf, erst recht, wenn du ihn dazu aufforderst. Dein Ruf ist aber weit zu hören. Zielpersonen brauchst du lebend.",
                    Room = At(Place.Festnahme),
                    Begin = () =>
                    {
                        Wake(Suspect);
                        calls = Player.Callout.Count;
                    },
                    Tick = WatchSuspect,
                    Skip = () => { mission.enemies[Suspect].Surrender(); mission.enemies[Suspect].Arrest(); },
                    Lines = new[]
                    {
                        Do(new[] { Keys.PadUsed ? Act.Rufen : Act.Benutzen }, () => Keys.PadUsed ? "Halten: zum Aufgeben auffordern" : "Auf ihn zielen: zum Aufgeben auffordern", () => Player.Callout.Count > calls),
                        Do(Act.Zielen, "Auf ihn zielen, nicht schießen", () => mission.enemies[Suspect].Alive && mission.enemies[Suspect].Surrendered),
                        Do(Act.Benutzen, "Halten: festnehmen", () => mission.enemies[Suspect].Alive && mission.enemies[Suspect].Arrested)
                    }
                },
                new Step
                {
                    Title = "Übersicht",
                    Note = () => "Zeigt im Einsatz jederzeit, wie viele Geiseln, Gegner und Ziele noch offen sind. Was in der Nähe ist, bekommt einen Wegweiser, ohne Gegner im Haus auch alles andere.",
                    Lines = new[] { Do(Act.Übersicht, "Ansehen, was noch fehlt", For(0.8f, () => Game.I.hud.OverviewAlpha > 0.8f)) },
                    End = () => gates[4].Sink()
                },
                new Step
                {
                    Title = "Geiseln",
                    Note = () => "Befreit folgen sie dir. Schick sie nicht ins Feuer: Lass sie warten, bis der Weg frei ist.",
                    Room = At(Place.Geisel),
                    Skip = () => Hostage.Untie(10f),
                    Lines = new[]
                    {
                        Do(Act.Benutzen, "Halten: Geisel befreien", () => Hostage.Free),
                        Do(Act.Benutzen, "Antippen: warten lassen", () => Hostage.escort.Waiting)
                    }
                },
                new Step
                {
                    Title = "Zugriff",
                    Note = () => "Hinter der Tür stehen zwei Gegner. Sie rufen, bevor sie schießen, und in Deckung erholst du dich. Den mit dem Schild triffst du an den Beinen oder von der Seite. Blendgranate und Dauerfeuer drücken den Schild weg.",
                    Begin = () =>
                    {
                        Arsenal.Refill();
                        Wake(Guard);
                        Wake(Bearer);
                        gates[5].Sink();
                    },
                    Tick = () => mission.enemies[Guard].Nerve = mission.enemies[Bearer].Nerve = 5f, // hier wird gekämpft
                    Skip = () =>
                    {
                        foreach (int which in new[] { Guard, Bearer })
                        {
                            mission.enemies[which].Surrender();
                            mission.enemies[which].Arrest();
                        }
                    },
                    Lines = new[] { Do(Act.Schießen, "Gegner ausschalten", () => Beaten(Guard)), Do(Act.Blend, "Schildträger ausschalten", () => Beaten(Bearer)) },
                    End = () => gates[6].Sink()
                },
                new Step
                {
                    Title = "Ziele",
                    Note = () => "Manche Einsätze haben eigene Ziele. Kämpft niemand mehr, gehen befreite Geiseln allein hinaus.",
                    Room = At(Place.Zugriff),
                    Way = "Geh in den letzten Raum.",
                    Lines = new[]
                    {
                        Do(Act.Benutzen, "Halten: Beweise sichern", () => Settled<EvidenceGoal>()),
                        Do(Act.Benutzen, "Halten: Bombe entschärfen", () => Settled<Bomb>())
                    }
                },
                new Step
                {
                    Title = "Bereit für den Einsatz",
                    Note = () => "Im Schießstand wählst du Einsatz und Ausrüstung und kannst üben, so lange du willst. Alle Tasten stehen in der Pause unter {Pause}.",
                    Begin = Remember,
                    Lines = new[] { Do(new[] { Act.Einsätze }, () => Keys.PadUsed ? "Pause öffnen: zum Schießstand" : "Zum Schießstand, Einsatz wählen", () => false) }
                }
            };
            return plan;
        }

        Line[] Bursts()
        {
            bool Long() => Arsenal.Current.Gun is Weapon gun && gun.Heat > 0.7f;
            return new[]
            {
                Do(new[] { Act.Schießen }, () => "Halten: langer Feuerstoß", Long),
                Do(new[] { Act.Ducken, Act.Schießen }, () => "Dasselbe geduckt", () => Player.motor.Stance != Stance.Stehend && Long())
            };
        }

        Line[] Weapons()
        {
            bool pistol = false, special = false;
            return new[]
            {
                Do(Act.Zweitwaffe, "Pistole", () => pistol |= Arsenal.Slot == 1),
                Do(Act.Spezialgerät, "Spezialgerät", () => special |= Arsenal.Slot == 2),
                Do(Act.Primärwaffe, "Zurück zum Gewehr", () => pistol && special && Arsenal.Slot == 0)
            };
        }

        Line[] Tilted()
        {
            Weapon Gun() => Arsenal.Current.Gun;
            bool Laser() => Gun() != null && Gun().LaserShown;
            int before = -1;
            bool shot = false;
            return new[]
            {
                Do(Act.Zweitwaffe, "Pistole nehmen", () => Arsenal.Slot == 1 && !Arsenal.Switching),
                Do(Act.Licht, "Laser einschalten", Laser),
                Do(new[] { Act.Kippen }, () => Keys.Name(Act.Kippen) == Keys.Name(Act.Licht) ? "Halten: Waffe kippen" : "Waffe kippen", () => Laser() && Gun().CantBlend > 0.9f),
                Do(Act.Schießen, "Mit dem Laser eine Puppe umlegen", () =>
                {
                    bool ready = Laser() && Gun().CantBlend > 0.9f && Gun().AimBlend < 0.2f;
                    if (!ready || before < 0) before = fallen;
                    return shot = fallen > before;
                }),
                Do(new[] { Act.Kippen, Act.Primärwaffe }, () => "Gerade halten, zurück zum Gewehr", () => shot && Arsenal.Slot == 0 && !Arsenal.Switching && Gun().CantBlend < 0.1f)
            };
        }

        bool Settled<T>() where T : Objective => Array.Exists(mission.Objectives, o => o is T && o.Done);

        bool Beaten(int which) => !mission.enemies[which].Alive || mission.enemies[which].Surrendered;

        /// <summary>Hängt eine Übungsladung an die Zwischentür, auf der Seite, die man noch nicht sieht.</summary>
        void WireUp()
        {
            int side = DoorTrap.Spot(inner, 1).z > DoorTrap.Spot(inner, -1).z ? 1 : -1;
            wired = mission.SetTrap(inner, side);
            wired.Practice = true;
        }

        void WatchWire()
        {
            if (wired.Triggered && !clicked && !inner.Breached) Warn(Clicked);
            clicked = wired.Triggered;
        }

        void Unwire()
        {
            if (wired != null && wired.Armed) wired.Disarm();
        }

        /// <summary>Lampe aus: Bei Tag stört sie, und im Dunkeln soll man sie selbst einschalten.</summary>
        void Douse()
        {
            if (mission.Shining) ((Weapon)Arsenal.Current.Gun).ToggleLight();
        }

        /// <summary>Hält den Raum voll Gas, bis die Maske sitzt.</summary>
        void Fumigate()
        {
            // Nach dem Aufräumen läuft der Schritt noch kurz nach, dann bleibt die Luft rein.
            if (haze != null || !float.IsPositiveInfinity(nextAt)) return;
            haze = Instantiate(Arsenal.grenades.gasPrefab.cloud, new Vector3(At(Place.Granaten).center.x, 0.1f, At(Place.Granaten).center.y - 1f), Quaternion.identity);
            haze.Begin(null);
        }

        Line[] Launching()
        {
            bool Held() => Arsenal.Current == Arsenal.launcher && !Arsenal.Switching;
            int Gas() => Arsenal.launcher.Loaded(GrenadeKind.Gas) + Arsenal.launcher.Reserve(GrenadeKind.Gas);
            return new[]
            {
                Do(Act.Spezialgerät, "Granatwerfer nehmen", Held),
                Do(new[] { Act.Spezialgerät }, () => Keys.PadUsed ? "Weiterschalten bis Tränengas" : "Noch einmal drücken, bis Tränengas gewählt ist", () => Held() && Arsenal.launcher.Kind == GrenadeKind.Gas),
                Do(Act.Schießen, "Tränengas verschießen", () => Gas() < Launcher.Chambers / 3 + Launcher.Spare),
                Do(Act.Nachladen, "Trommel nachladen", () => Held() && Arsenal.launcher.Reloading)
            };
        }

        /// <summary>Gegner schlafen, bis sie dran sind. So hört niemand das Üben nebenan.</summary>
        void Wake(int which)
        {
            var enemy = mission.enemies[which];
            // Die Zielperson bleibt als Vorlage liegen, falls sie doch erschossen wird.
            if (which == Suspect) mission.enemies[which] = enemy = Instantiate(suspectModel, suspectModel.transform.parent);
            enemy.gameObject.SetActive(true);
        }

        void WatchSuspect()
        {
            var suspect = mission.enemies[Suspect];
            suspect.Nerve = -1f; // ruhiges Zielen genügt
            if (suspect.Alive) return;
            if (replaceAt == 0f)
            {
                replaceAt = Time.time + 2.5f;
                Current.Lines[0].Done = Current.Lines[1].Done = false;
                Warn(Alive);
            }
            if (Time.time < replaceAt) return;
            replaceAt = 0f;
            Wake(Suspect);
        }
    }
}
