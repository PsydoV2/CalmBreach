using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Einstellungen, Tasten und Gamepad auf dem Schießstand.</summary>
    [Category("Menue")]
    public sealed class MenuTests : MenuFixture
    {
        [UnityTest]
        public IEnumerator Einstellungen_wirken_sofort_und_ueberleben_das_Neuladen()
        {
            Hud.PauseOpen = true;
            Press("einstellungen");
            Assert.IsTrue(Hud.SettingsOpen);
            Assert.IsFalse(Hud.PauseOpen);
            yield return null;
            Root.Q<Slider>("regler-volumeMaster").value = 0.4f;
            Root.Q<Slider>("regler-volumeSteps").value = 0.2f;
            Assert.AreEqual(0.4f, Feel.volumeMaster, 0.001f);
            yield return null;
            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f, "gleich zu hören");
            Press("einstellung-bild");
            Root.Q<Slider>("regler-fovHip").value = 90f;
            Root.Q<Slider>("regler-helligkeit").value = 0.5f;
            Press("wahl-qualitaet-0");
            Press("wahl-abgleich-1");
            Assert.AreEqual(0, QualitySettings.vSyncCount);
            Press("wahl-bildrate-weniger");
            Assert.AreEqual(165, Application.targetFrameRate);
            var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Assert.AreEqual(1, pipeline.msaaSampleCount);
            Assert.Less(pipeline.renderScale, 0.9f);
            Press("einstellung-steuerung");
            Press("wahl-zielen-1");
            Press("wahl-umkehren-1");
            Press("einstellungen-zurueck");
            Assert.IsTrue(Hud.PauseOpen, "zurück in die Pause");
            Hud.PauseOpen = false;

            // Im Editor behält das Asset geänderte Werte. Erst fremde Werte zeigen, dass wirklich aus der Datei gelesen wird.
            Feel.volumeMaster = Feel.volumeSteps = 1f;
            Feel.fovHip = 60f;
            Feel.volumeShot = 0.33f;
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            Find();
            Assert.AreEqual(0.4f, Feel.volumeMaster, 0.001f);
            Assert.AreEqual(0.2f, Feel.volumeSteps, 0.001f);
            Assert.AreEqual(90f, Feel.fovHip, 0.001f);
            Assert.AreEqual(0.33f, Feel.volumeShot, 0.001f, "Was hier nie geändert wurde, bleibt wie im Reglerfenster");
            Assert.AreEqual(0.5f, Settings.Now.brightness, 0.001f);
            Assert.IsNotNull(GameObject.Find("Helligkeit"));
            Assert.IsTrue(Settings.Now.aimToggle && Settings.Now.invertY);
            Assert.AreEqual(Quality.Niedrig, Settings.Now.quality);
            Assert.AreEqual(1, pipeline.msaaSampleCount);
            Assert.AreEqual(0, QualitySettings.vSyncCount);

            Hud.SettingsOpen = true;
            Press("einstellung-bild");
            Press("standard");
            Assert.AreEqual(75f, Feel.fovHip, 0.001f);
            Assert.AreEqual(4, pipeline.msaaSampleCount);
            Assert.AreEqual(1f, pipeline.renderScale, 0.001f);
            Assert.AreEqual(0.4f, Feel.volumeMaster, 0.001f, "nur dieser Reiter");
            Assert.IsTrue(Settings.Now.vSync);
            Assert.AreEqual(0, QualitySettings.vSyncCount, "ohne Fenster nie mit Abgleich");
        }

        [UnityTest]
        public IEnumerator Beide_Oberflaechen_zeigen_denselben_Wert()
        {
            Hud.SettingsOpen = true;
            yield return null;
            Root.Q<Slider>("regler-mouseSensitivity").value = 1.2f;
            Hud.SettingsOpen = false;
            Hud.PauseOpen = false;
            Hud.PanelOpen = true;
            var tuner = Root.Q("regler").Q<Slider>("mouseSensitivity");
            Assert.AreEqual(1.2f, tuner.value, 0.001f, "Reglerfenster kennt die Einstellung");
            tuner.value = 0.7f;
            yield return null;
            Assert.AreEqual(0.7f, Feel.mouseSensitivity, 0.001f);
            Hud.PanelOpen = false;
            Hud.SettingsOpen = true;
            Press("einstellung-steuerung");
            Assert.AreEqual(0.7f, Root.Q<Slider>("regler-mouseSensitivity").value, 0.001f, "und umgekehrt");
            Settings.Adopt(Feel);
            Assert.AreEqual(0.7f, Settings.File.Load().feel.Single(t => t.field == "mouseSensitivity").value, 0.001f);
        }

        [UnityTest]
        public IEnumerator Umbelegen_wirkt_klaert_Konflikte_und_bleibt()
        {
            Player.enabled = true;
            Hud.SettingsOpen = true;
            Press("einstellung-tasten");
            yield return Frames(2);

            Press("taste-Nachladen-0");
            Assert.IsTrue(Keys.Listening);
            yield return Type(Key.K);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("<Keyboard>/k", Keys.Of(Act.Nachladen).Now[0]);
            Assert.AreEqual("K", Root.Q<Button>("taste-Nachladen-0").text);
            Assert.IsFalse(Keys.Listening);

            // E gehört schon dem Lehnen
            Press("taste-Springen-1");
            yield return Type(Key.E);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("", Keys.Of(Act.Springen).Now[1], "erst fragen");
            StringAssert.Contains("Nach rechts lehnen", Root.Q("tasten-hinweis").Q<Label>().text);
            Press("antwort-Lassen");
            Press("taste-Springen-0");
            yield return Type(Key.E);
            yield return new WaitForSecondsRealtime(0.4f);
            Press("antwort-Tauschen");
            Assert.AreEqual("<Keyboard>/e", Keys.Of(Act.Springen).Now[0]);
            Assert.AreEqual("<Keyboard>/space", Keys.Of(Act.LehnenRechts).Now[0]);

            // Esc bricht nur das Warten ab
            Press("taste-Licht-0");
            yield return Type(Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(Keys.Listening);
            Assert.IsTrue(Hud.SettingsOpen);
            Assert.AreEqual("<Keyboard>/l", Keys.Of(Act.Licht).Now[0]);

            Hud.SettingsOpen = false;
            Hud.PauseOpen = false;
            yield return Frames(3);
            Weapon.SetTrigger(true, true);
            yield return new WaitForSeconds(0.2f);
            Weapon.SetTrigger(false, false);
            Assert.Less(Weapon.Ammo, Weapon.Stats.magazineSize);
            yield return Type(Key.R);
            Assert.IsFalse(Weapon.Reloading, "R ist frei");
            yield return Type(Key.K);
            Assert.IsTrue(Weapon.Reloading, "K lädt nach");

            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            Find();
            Assert.AreEqual("<Keyboard>/k", Keys.Of(Act.Nachladen).Now[0], "gespeichert");
            Assert.AreEqual("K", Keys.Name(Act.Nachladen));
            Hud.SettingsOpen = true;
            Press("einstellung-tasten");
            Press("taste-standard-Nachladen");
            Assert.IsTrue(Keys.IsStandard(Act.Nachladen));
            Assert.IsFalse(Keys.IsStandard(Act.Springen));
            Press("standard");
            Assert.IsTrue(Keys.All.All(e => Keys.IsStandard(e.Act)));
        }

        [UnityTest]
        public IEnumerator Knopf_am_Gamepad_laesst_sich_umbelegen()
        {
            Player.enabled = true;
            Hud.SettingsOpen = true;
            Press("einstellung-tasten");
            yield return Frames(2);
            Press("taste-Licht-2");
            var stick = new GamepadState { leftStick = new Vector2(0f, 1f) };
            Hold(stick);
            yield return Frames(3);
            Assert.IsTrue(Keys.Listening, "Sticks zählen nicht als Knopf");
            yield return Tap(GamepadButton.RightStick);
            yield return new WaitForSecondsRealtime(0.4f);
            StringAssert.Contains("Fokus", Root.Q("tasten-hinweis").Q<Label>().text, "R3 gehört dem Fokus");
            Press("antwort-Tauschen");
            Assert.AreEqual("<Gamepad>/rightStickPress", Keys.Of(Act.Licht).Now[2]);
            Assert.AreEqual("<Gamepad>/dpad/down", Keys.Of(Act.Fokus).Now[2]);
        }

        [UnityTest]
        public IEnumerator Hinweise_folgen_dem_Geraet_und_der_Belegung()
        {
            Player.enabled = true;
            yield return Type(Key.LeftShift);
            var cap = Root.Q(className: "tips").Q<KeyCap>();
            Assert.AreEqual("M", cap.text);
            Keys.Set(Act.Einsätze, 0, "<Keyboard>/j");
            Assert.AreEqual("J", cap.text);
            Assert.AreEqual("Leertaste", Keys.Name(Act.Springen));
            // Die gedachte Tastatur kennt kein Layout, die echte schon: Auf einer deutschen heißt diese Taste Y.
            if (InputSystem.devices.OfType<Keyboard>().FirstOrDefault(k => k.native) is Keyboard real)
            {
                real.MakeCurrent();
                Debug.Log($"Türkamera auf {real.keyboardLayout}: {Keys.Name(Act.Türkamera)}");
                Assert.AreEqual(real.zKey.displayName.ToUpper(), Keys.Name(Act.Türkamera));
                Board.MakeCurrent();
            }
            yield return Tap(GamepadButton.LeftStick);
            Assert.IsTrue(Keys.PadUsed);
            Assert.AreEqual("Menü", cap.text);
            Assert.AreEqual("A", Keys.Name(Act.Springen));
            Assert.AreEqual("X stößt zu", Keys.Fill("{Benutzen} stößt zu"));
            yield return Type(Key.LeftShift);
            Assert.IsFalse(Keys.PadUsed);
            Assert.AreEqual("J", cap.text);
        }

        [UnityTest]
        public IEnumerator Gamepad_steuert_den_Spieler()
        {
            Player.enabled = true;
            yield return Frames(2);
            float yaw = Player.transform.eulerAngles.y;
            Hold(new GamepadState { rightStick = new Vector2(1f, 0f) });
            yield return new WaitForSecondsRealtime(0.5f);
            float turned = Mathf.DeltaAngle(yaw, Player.transform.eulerAngles.y);
            Assert.That(turned, Is.InRange(40f, 130f), "dreht nach Zeit, nicht nach Bildern");
            Hold(new GamepadState { rightStick = new Vector2(0.09f, 0f) });
            yield return new WaitForSecondsRealtime(0.3f);
            yaw = Player.transform.eulerAngles.y;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, Player.transform.eulerAngles.y), 0.05f, "Totzone");

            Look.LookAt(Look.cam.transform.position + Vector3.forward * 5f);
            var from = Player.transform.position;
            Hold(new GamepadState { leftStick = new Vector2(0f, 1f) });
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Vector3.Distance(from, Player.transform.position), Feel.walkSpeed * 0.3f, "Stick läuft");
            Assert.IsFalse(Player.motor.Sneaking);
            Hold(new GamepadState { leftStick = new Vector2(0f, 0.4f) });
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Player.motor.Sneaking, "sachte gedrückt schleicht");
            Hold(new GamepadState { leftStick = new Vector2(0f, -1f) }.WithButton(GamepadButton.LeftShoulder));
            yield return new WaitForSeconds(0.4f);
            Assert.Less(Look.Lean, -0.9f, "LB lehnt");

            int ammo = Weapon.Ammo;
            Hold(new GamepadState { rightTrigger = 1f, leftTrigger = 1f });
            float shaken = 0f;
            for (int i = 0; i < 6; i++) { yield return null; shaken = Mathf.Max(shaken, Rumble.Level.magnitude); }
            Assert.Greater(shaken, 0.05f, "sanfter Stoß");
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Weapon.Ammo, ammo, "RT schießt");
            Assert.Greater(Weapon.AimBlend, 0.9f, "LT zielt");
            Hold(new GamepadState());
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(0f, Rumble.Level.magnitude, "klingt aus");
            yield return Tap(GamepadButton.West);
            Assert.IsTrue(Weapon.Reloading, "X lädt nach");
            Weapon.Refill();

            yield return Tap(GamepadButton.East);
            Assert.AreEqual(Stance.Geduckt, Player.motor.Stance, "B antippen");
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance);
            Hold(Knob(GamepadButton.East));
            yield return new WaitForSecondsRealtime(0.6f);
            Hold(new GamepadState());
            yield return Frames(2);
            Assert.AreEqual(Stance.Liegend, Player.motor.Stance, "B halten");
            yield return Tap(GamepadButton.East);
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance);

            yield return Tap(GamepadButton.North);
            Assert.AreEqual(1, Arsenal.Slot, "Y wechselt die Waffe");
            yield return new WaitForSeconds(0.6f);
            int frags = Arsenal.grenades.Frags;
            Hold(Knob(GamepadButton.DpadUp));
            yield return new WaitForSeconds(0.4f);
            Hold(new GamepadState());
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(frags - 1, Arsenal.grenades.Frags, "Steuerkreuz wirft");
            yield return Tap(GamepadButton.RightStick);
            Assert.IsTrue(Game.I.clock.FocusOn, "R3 Fokus");
            Game.I.clock.EndFocus();
        }

        [UnityTest]
        public IEnumerator Jede_Aktion_ist_erreichbar()
        {
            foreach (var entry in Keys.All)
            {
                Assert.AreSame(entry, Keys.Of(entry.Act), "Reihenfolge");
                Assert.IsTrue(entry.Standard[0] != "", entry.Name);
                Keys.PadUsed = true;
                Assert.AreNotEqual("–", Keys.Name(entry.Act), entry.Name + " am Gamepad");
                Keys.PadUsed = false;
                for (int slot = 0; slot < Keys.SlotCount; slot++) Assert.IsFalse(Keys.Taken(entry.Act, slot, entry.Standard[slot], out var other, out _), $"{entry.Name} und {other}");
            }
            // Auf dem Schießstand zeigt die Pause alle Tasten.
            Hud.PauseOpen = true;
            yield return null;
            var shown = Root.Q("pause").Query<Label>(className: "key").ToList().Select(l => l.text).ToList();
            foreach (var entry in Keys.All.Where(e => e.Act != Act.VorigeWaffe)) CollectionAssert.Contains(shown, Keys.Name(entry.Act), entry.Name);
        }

        [UnityTest]
        public IEnumerator Umschalten_statt_halten()
        {
            Settings.Now.aimToggle = Settings.Now.leanToggle = Settings.Now.crouchHold = true;
            Player.enabled = true;
            yield return Frames(2);
            yield return Type(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Look.Lean, 0.9f, "bleibt gelehnt");
            yield return Type(Key.E);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, Look.Lean, 0.05f);
            InputSystem.QueueStateEvent(Board, new KeyboardState(Key.C));
            yield return Frames(3);
            Assert.AreEqual(Stance.Geduckt, Player.motor.Stance);
            InputSystem.QueueStateEvent(Board, new KeyboardState());
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance, "Loslassen steht auf");
            Hold(new GamepadState { leftTrigger = 1f });
            yield return Frames(2);
            Hold(new GamepadState());
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Weapon.AimBlend, 0.9f, "zielt weiter");
            Hud.PauseOpen = true;
            yield return Frames(2);
            Hud.PauseOpen = false;
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Weapon.AimBlend, 0.1f, "nach dem Menü nicht mehr");
        }

        [UnityTest]
        public IEnumerator Zielhilfe_bremst_nur_ueber_Gegnern()
        {
            var dummy = Groups[0].members[1];
            Look.LookAt(Center(Bone(dummy, "Brust")));
            yield return null;
            Assert.Less(StickLook.Drag(Look.cam.transform), 1f);
            Settings.Now.aimHelp = false;
            Assert.AreEqual(1f, StickLook.Drag(Look.cam.transform));
            Settings.Now.aimHelp = true;
            Look.LookAt(Look.cam.transform.position + Vector3.up * 5f + Vector3.forward);
            yield return null;
            Assert.AreEqual(1f, StickLook.Drag(Look.cam.transform));
        }

        [UnityTest]
        public IEnumerator Menues_gehen_mit_Stick_A_und_B()
        {
            Player.enabled = true;
            yield return Frames(2);
            yield return Tap(GamepadButton.Start);
            Assert.IsTrue(Hud.PauseOpen);
            yield return Frames(3);
            Assert.AreEqual("weiter", Hud.Focused?.name);
            Assert.AreEqual(DisplayStyle.Flex, Root.Q(className: "focus-frame").resolvedStyle.display, "Rahmen ist zu sehen");
            yield return Tap(GamepadButton.DpadDown);
            yield return Tap(GamepadButton.DpadDown);
            Assert.AreEqual("einstellungen", Hud.Focused.name);
            yield return Tap(GamepadButton.South);
            Assert.IsTrue(Hud.SettingsOpen);
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance);
            yield return Frames(3);
            Assert.AreEqual("einstellung-ton", Hud.Focused.name);
            yield return Tap(GamepadButton.DpadRight);
            Assert.IsInstanceOf<Slider>(Hud.Focused);
            var slider = (Slider)Hud.Focused;
            float before = slider.value;
            yield return Tap(GamepadButton.DpadLeft);
            Assert.Less(slider.value, before, "links macht leiser");
            Assert.AreSame(slider, Hud.Focused);
            yield return Tap(GamepadButton.RightShoulder);
            Assert.IsTrue(Root.Q<Button>("einstellung-bild").ClassListContains("pause__item--on"), "RB blättert");

            // Weit unten in der langen Liste scrollt die Ansicht mit.
            Press("einstellung-tasten");
            yield return Frames(3);
            Hold(new GamepadState { leftStick = new Vector2(1f, 0f) });
            yield return Frames(2);
            Hold(new GamepadState());
            yield return Frames(2);
            for (int i = 0; i < 20; i++) yield return Tap(GamepadButton.DpadDown);
            var list = Hud.Focused.GetFirstAncestorOfType<ScrollView>();
            Assert.IsNotNull(list);
            Assert.Greater(list.scrollOffset.y, 100f);
            Assert.IsTrue(list.contentViewport.worldBound.Overlaps(Hud.Focused.worldBound));

            yield return Tap(GamepadButton.East);
            Assert.IsTrue(Hud.PauseOpen, "B führt zurück");
            yield return Tap(GamepadButton.East);
            Assert.IsFalse(Hud.MenuOpen);
            yield return Frames(3);
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance, "der Knopf duckt nicht zugleich");
            Assert.IsNull(Hud.Focused);
        }

        [UnityTest]
        public IEnumerator Jeder_Knopf_ist_mit_dem_Gamepad_zu_erreichen()
        {
            Extend(4);
            Player.enabled = true;
            yield return Frames(3);
            foreach (var (open, screen) in new (System.Action, string)[]
            {
                (() => Hud.PauseOpen = true, "pause"), (() => Hud.MissionsOpen = true, "einsaetze"), (() => Hud.LoadoutOpen = true, "ausruestung"), (() => Hud.PanelOpen = true, "regler")
            })
            {
                open();
                Keys.PadUsed = true;
                yield return Frames(4);
                Assert.IsNotNull(Hud.Focused, screen);
                var seen = new System.Collections.Generic.HashSet<VisualElement> { Hud.Focused };
                foreach (var direction in new[] { GamepadButton.DpadDown, GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.DpadRight, GamepadButton.DpadDown, GamepadButton.DpadLeft })
                    for (int i = 0; i < 9; i++)
                    {
                        yield return Tap(direction);
                        if (direction == GamepadButton.DpadRight && Hud.Focused is Slider) break;
                        seen.Add(Hud.Focused);
                    }
                Assert.Greater(seen.Count, 6, screen);
                Hud.PauseOpen = Hud.MissionsOpen = Hud.LoadoutOpen = Hud.PanelOpen = false;
                yield return Frames(3);
            }
        }

        [UnityTest]
        public IEnumerator Vier_Einsaetze_passen_und_mehr_lassen_sich_scrollen()
        {
            foreach (int count in new[] { 4, 6 })
            {
                Extend(count);
                Hud.MissionsOpen = true;
                yield return Frames(4);
                var list = Root.Q<ScrollView>(className: "mission__list");
                var view = list.contentViewport.worldBound;
                var cards = Root.Query<Button>(className: "mission__card").ToList();
                Assert.AreEqual(count, cards.Count);
                for (int i = 0; i < 4; i++)
                {
                    Assert.GreaterOrEqual(cards[i].worldBound.height, 150f * view.width / 384f * 0.9f);
                    Assert.LessOrEqual(cards[i].worldBound.yMax, view.yMax + 1f, "Karte " + i);
                    foreach (var label in cards[i].Query<Label>().ToList().Where(l => l.resolvedStyle.display != DisplayStyle.None))
                        Assert.LessOrEqual(label.worldBound.yMax, cards[i].worldBound.yMax + 1f, label.text);
                }
                Assert.AreEqual(count > 4, list.verticalScroller.resolvedStyle.display == DisplayStyle.Flex, "Laufleiste nur bei Bedarf");
                Assert.LessOrEqual(Root.Q<Button>("zurueck").worldBound.yMax, Root.worldBound.yMax);
                Press("einsatz-2");
                yield return Frames(2);
                var goals = Root.Query<Label>(className: "mission__goal").ToList().Select(l => l.text).ToList();
                CollectionAssert.AreEqual(new[] { "Beweise sichern", "Zielperson festnehmen" }, goals);
                Assert.IsFalse(Root.Q(className: "mission__facts").Query<Label>().ToList().Any(l => l.text.StartsWith("Geisel")), "ohne Geiseln keine Angabe");
                Hud.MissionsOpen = false;
            }
        }
    }

    /// <summary>Bestwerte nach einem Einsatz.</summary>
    [Category("Menue")]
    public sealed class RecordTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        IEnumerator Finish()
        {
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return Until(() => Hud.ResultOpen, 5f, "Auswertung");
        }

        [UnityTest]
        public IEnumerator Nur_Geschafftes_zaehlt_und_Neues_wird_gelobt()
        {
            yield return new WaitForSeconds(0.3f);
            Health.Hit(Vector3.zero, 1000f);
            yield return Until(() => Hud.ResultOpen, 3f, "abgebrochen");
            Assert.AreEqual(Outcome.Abgebrochen, Mission.Outcome);
            Assert.IsEmpty(Records.File.Load().list, "Zurückziehen zählt nicht und steht nirgends");

            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            Find();
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Solide, 300f, 0.3f);
            Mission.CountShot(HitResult.Body);
            yield return Finish();
            var best = Records.File.Load().Of(Game.HouseScene, Difficulty.Gelassen);
            Assert.AreEqual(2, best.count);
            Assert.Less(best.seconds, 60f);
            Assert.AreEqual(1f, best.accuracy, 0.001f);
            Assert.AreEqual(Rank.Meisterhaft, best.rank);
            var news = Root.Query<Label>(className: "result__news").ToList().Select(l => l.text).Where(t => t != "").ToList();
            CollectionAssert.AreEquivalent(new[] { "Neuer Bestwert, bisher 30 %", "Neue Bestzeit, bisher 5:00" }, news);
            StringAssert.StartsWith("Meisterhaft", Hud.Rank);
            Assert.IsNull(Records.File.Load().Of(Game.HouseScene, Difficulty.Fordernd), "jede Stufe für sich");

            // Schlechter als der Bestwert: nichts davon wird erwähnt, nichts geht verloren.
            var gain = Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Solide, 500f, 0.2f);
            Assert.IsFalse(gain.First || gain.Rank || gain.Time || gain.Accuracy);
            Assert.AreEqual(3, gain.Count);
            Assert.AreEqual(Rank.Meisterhaft, Records.File.Load().Of(Game.HouseScene, Difficulty.Gelassen).rank);
        }

        [UnityTest]
        public IEnumerator Auswahl_zeigt_die_Bestwerte_der_Stufe()
        {
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Meisterhaft, 251f, 0.71f);
            Records.Note(Game.HouseScene, Difficulty.Fordernd, Rank.Souverän, 300f, -1f);
            yield return SceneManager.LoadSceneAsync(Game.RangeScene);
            yield return null;
            Find();
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            Hud.MissionsOpen = true;
            string Bests() => string.Join(" ", Root.Q(className: "mission__bests").Query<Label>().ToList().Select(l => l.text));
            Assert.AreEqual("Bester Rang Meisterhaft Bestzeit 4:11 Trefferquote 71 % Geschafft einmal", Bests());
            Assert.AreEqual("Meisterhaft, Gelassen", Root.Q("einsatz-0").Q<Label>(className: "mission__rank").text);
            Press("stufe-1");
            Assert.AreEqual("Bester Rang Souverän Bestzeit 5:00 Geschafft einmal", Bests());
            Press("stufe-2");
            StringAssert.Contains("noch offen", Bests());
        }
    }
}
