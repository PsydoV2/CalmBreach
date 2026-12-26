using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace CalmBreach.Tests
{
    /// <summary>Handgriffe für das Übungshaus.</summary>
    public abstract class TutorialFixture : MenuFixture
    {
        protected override string Scene => Game.TutorialScene;
        protected override bool StrongNerves => false;
        protected static Tutorial Tutorial => Mission.tutorial;

        protected static string Title => Root.Q("lektion").Q<Label>(className: "heading").text;

        /// <summary>Überspringt bis zum Schritt mit diesem Titel.</summary>
        protected static IEnumerator SkipTo(string title)
        {
            for (int i = 0; i < 30 && Tutorial.Current.Title != title; i++)
            {
                Tutorial.Skip();
                yield return Frames(2);
            }
            Assert.AreEqual(title, Tutorial.Current.Title);
        }

        /// <summary>Versetzt den Spieler, er kann danach selbst weitergehen.</summary>
        protected void Move(float x, float z, float toX, float toY, float toZ)
        {
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(x, 0.05f, z);
            Physics.SyncTransforms();
            Player.motor.enabled = true;
            Look.LookAt(new Vector3(toX, toY, toZ));
        }
    }

    [Category("Tutorial")]
    public sealed class TutorialTests : TutorialFixture
    {
        Mouse mouse;

        [TearDown]
        public void Unhand()
        {
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            mouse = null;
        }

        void Down(params Key[] keys) => InputSystem.QueueStateEvent(Board, new KeyboardState(keys));
        void Click(params MouseButton[] buttons) => InputSystem.QueueStateEvent(mouse, buttons.Aggregate(new MouseState(), (s, b) => s.WithButton(b)));

        IEnumerator For(float seconds, params Key[] keys)
        {
            Down(keys);
            yield return new WaitForSecondsRealtime(seconds);
            Down();
            yield return Frames(3);
        }

        IEnumerator Trigger()
        {
            Click(MouseButton.Left, MouseButton.Right);
            yield return Frames(2);
            Click(MouseButton.Right);
            yield return new WaitForSeconds(0.22f);
        }

        /// <summary>Zielt und schießt, bis er liegt.</summary>
        IEnumerator Drop(TargetDummy dummy)
        {
            Click(MouseButton.Right);
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 12 && dummy.Alive; i++)
            {
                Look.LookAt(Center(Bone(dummy, "Brust")));
                yield return Trigger();
            }
            Click();
            Assert.IsFalse(dummy.Alive, dummy.name);
        }

        IEnumerator Next(string title)
        {
            float end = Time.realtimeSinceStartup + 6f;
            while (Tutorial.Current.Title != title && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(title, Tutorial.Current.Title, "offen: " + string.Join(", ", Tutorial.Current.Lines.Where(l => !l.Done).Select(l => l.Text())));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(title, Title, "Anzeige");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Der_ganze_Rundgang_ist_mit_Tastatur_und_Maus_zu_schaffen()
        {
            mouse = InputSystem.AddDevice<Mouse>();
            Player.enabled = true;
            yield return Frames(5);
            var start = JsonUtility.ToJson(LoadoutStore.Load());

            yield return Next("Bewegen");
            yield return For(1.5f, Key.W);
            Move(-3.5f, -6.5f, 6f, 1.6f, -6.5f);
            yield return For(1.4f, Key.W, Key.LeftShift);

            yield return Next("Haltung");
            yield return For(0.1f, Key.C);
            yield return For(0.1f, Key.X);
            yield return new WaitForSeconds(0.5f);
            yield return For(0.1f, Key.X);
            yield return new WaitForSeconds(0.8f);
            yield return For(1.6f, Key.S, Key.LeftAlt);

            yield return Next("Lehnen");
            yield return For(0.6f, Key.Q);
            yield return For(0.8f, Key.E);

            yield return Next("Klettern");
            Move(1.2f, -5.4f, 1.2f, 1.2f, 0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Player.motor.CanClimbNow, "die Mauer im Garten ist niedrig genug");
            yield return For(0.1f, Key.Space);
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(Player.transform.position.z, -4.4f, "drüben");
            Assert.AreEqual(0, Player.motor.WindowClimbs, "eine Mauer ist kein Fenster");

            yield return Next("Türen");
            Move(-3.5f, -1.1f, -3.5f, 1.2f, 0f);
            yield return new WaitForSeconds(0.3f);
            yield return For(0.06f, Key.F);

            yield return Next("Schießen");
            Assert.IsFalse(Tutorial.Arrived, "erst hineingehen");
            Move(-2f, 3.8f, -4f, 1.2f, 8f);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(Tutorial.Arrived);
            yield return Drop(Tutorial.lane.members[0]);
            yield return Drop(Tutorial.lane.members[1]);
            yield return For(0.1f, Key.R);

            yield return Next("Rückstoß");
            yield return new WaitForSeconds(1.5f);
            Click(MouseButton.Left);
            yield return new WaitForSeconds(0.8f);
            Click();
            yield return Frames(3);
            Assert.AreEqual("Rückstoß", Tutorial.Current.Title, "geduckt fehlt noch");
            yield return new WaitForSeconds(0.8f);
            yield return For(0.1f, Key.C);
            Click(MouseButton.Left);
            yield return new WaitForSeconds(0.8f);
            Click();
            yield return For(0.1f, Key.C);
            yield return For(0.1f, Key.R);

            yield return Next("Fokus");
            Assert.IsTrue(Tutorial.lane.members.All(m => m.Alive), "die Puppen stehen wieder");
            yield return new WaitForSeconds(1.5f);
            Click(MouseButton.Middle);
            yield return Frames(3);
            Click();
            yield return Frames(3);
            Assert.IsTrue(Game.I.clock.FocusOn);
            yield return Drop(Tutorial.lane.members[1]);
            if (Game.I.clock.FocusOn) Game.I.clock.ToggleFocus();

            yield return Next("Waffen wechseln");
            Assert.IsFalse(Tutorial.gates[0].Open);
            foreach (var key in new[] { Key.Digit2, Key.Digit3, Key.Digit1 })
            {
                yield return For(0.1f, key);
                yield return new WaitForSeconds(1f);
            }

            yield return Next("Gekippt zielen");
            Assert.IsFalse(Tutorial.gates[0].Open);
            Assert.IsFalse(Arsenal.secondary.LightOn, "den Laser schaltet man selbst ein");
            yield return For(0.1f, Key.Digit2);
            yield return new WaitForSeconds(1f);
            yield return For(0.1f, Key.L);
            yield return new WaitForSeconds(0.2f);
            yield return For(0.1f, Key.Digit4);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Arsenal.secondary.LaserShown);
            for (int i = 0; i < 12 && Tutorial.lane.members[0].Alive; i++)
            {
                Look.LookAt(Center(Bone(Tutorial.lane.members[0], "Brust")));
                Click(MouseButton.Left);
                yield return Frames(2);
                Click();
                yield return new WaitForSeconds(0.22f);
            }
            Assert.IsFalse(Tutorial.lane.members[0].Alive);
            yield return For(0.1f, Key.Digit4);
            yield return For(0.1f, Key.Digit1);

            yield return Next("Türkamera");
            Assert.IsTrue(Tutorial.gates[0].Open);
            Move(-3.5f, 11.8f, -3.5f, 1.2f, 13f);
            yield return new WaitForSeconds(0.3f);
            yield return For(2.5f, Key.Z);

            // Wer den Draht übersieht, hört nur ein Klicken und darf noch einmal.
            yield return Next("Verdrahtete Türen");
            var trap = Object.FindAnyObjectByType<DoorTrap>();
            Tutorial.inner.Use(Vector3.forward);
            yield return Frames(3);
            Assert.IsTrue(trap.Triggered && Tutorial.Warning, "Hinweis");
            yield return new WaitForSeconds(1.2f);
            Tutorial.inner.Use(Vector3.forward);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(trap.Armed && !trap.Triggered && !Tutorial.Current.Lines[0].Done, "der Draht hängt wieder");
            var handle = trap.UsePoint;
            Move(handle.x, 12.1f, handle.x, handle.y, handle.z);
            yield return new WaitForSeconds(0.3f);
            yield return For(2f, Key.F);
            Assert.IsTrue(trap.Disarmed);

            yield return Next("Durch Wände schießen");
            yield return new WaitForSeconds(0.8f);
            Move(-3.4f, 11f, -3.4f, 1.2f, 15f);
            yield return Drop(Tutorial.behind.members[0]);

            yield return Next("Eintreten");
            Move(-3.5f, 11.9f, -3.5f, 1.2f, 13f);
            yield return new WaitForSeconds(0.3f);
            yield return For(1.2f, Key.F);

            yield return Next("Granaten");
            Move(-1.6f, 18.4f, -3.6f, 1.6f, 25f);
            yield return new WaitForSeconds(0.3f);
            foreach (var key in new[] { Key.V, Key.H, Key.G })
            {
                yield return For(0.5f, key);
                yield return new WaitForSeconds(1.2f);
            }

            yield return Next("Granatwerfer");
            Assert.IsFalse(Tutorial.gates[2].Open);
            for (int i = 0; i < 3; i++)
            {
                yield return For(0.1f, Key.Digit3);
                yield return new WaitForSeconds(0.9f);
            }
            Assert.AreEqual(GrenadeKind.Gas, Arsenal.launcher.Kind);
            Click(MouseButton.Left);
            yield return Frames(3);
            Click();
            yield return new WaitForSeconds(0.5f);
            yield return For(0.1f, Key.R);

            yield return Next("Tränengas");
            Move(-3.5f, 19.6f, -3.6f, 1.6f, 25f);
            yield return new WaitForSeconds(3f);
            yield return For(0.1f, Key.J);

            yield return Next("Im Dunkeln");
            Assert.AreEqual(0, SmokeCloud.All.Count(c => c.gas), "die Luft ist wieder rein");
            yield return For(0.1f, Key.Digit1);
            yield return new WaitForSeconds(2f);
            var box = Object.FindAnyObjectByType<FuseBox>();
            Move(4.4f, 24.8f, box.UsePoint.x, box.UsePoint.y, box.UsePoint.z);
            yield return new WaitForSeconds(0.3f);
            yield return For(1.6f, Key.F);
            Assert.IsFalse(Mission.sky.Power, "Strom ist aus");
            Move(1.6f, 22.4f, 5f, 1.4f, 22.4f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Mission.Shining, "die Lampe schaltet man selbst ein");
            yield return For(0.1f, Key.L);
            yield return new WaitForSeconds(0.7f);
            yield return For(0.1f, Key.N);

            yield return Next("Festnehmen");
            Assert.IsTrue(Mission.sky.Power, "wieder hell");
            Assert.IsFalse(Game.I.nightVision.On);
            var suspect = Mission.enemies[0];
            Move(4.6f, 19.2f, suspect.Head.x, suspect.Head.y - 0.3f, suspect.Head.z);
            yield return For(0.1f, Key.Digit5);
            Click(MouseButton.Right);
            for (float end = Time.time + 12f; Time.time < end && !suspect.Surrendered;)
            {
                Look.LookAt(suspect.Head + Vector3.down * 0.3f);
                yield return null;
            }
            Assert.IsTrue(suspect.Surrendered, "gibt auf");
            Click();
            yield return new WaitForSeconds(1.2f);
            Move(suspect.transform.position.x, suspect.transform.position.z + 1f, suspect.transform.position.x, 0.9f, suspect.transform.position.z);
            yield return new WaitForSeconds(0.3f);
            yield return For(3f, Key.F);
            Assert.IsTrue(suspect.Arrested);

            yield return Next("Übersicht");
            yield return For(1.6f, Key.Tab);

            yield return Next("Geiseln");
            var hostage = Mission.hostages[0];
            Move(4.7f, 10.2f, hostage.UsePoint.x, hostage.UsePoint.y, hostage.UsePoint.z);
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 6 && !hostage.Free; i++) yield return For(1.5f, Key.F);
            Assert.IsTrue(hostage.Free);
            yield return new WaitForSeconds(2.5f);
            for (int i = 0; i < 5 && !hostage.escort.Waiting; i++)
            {
                Look.LookAt(hostage.UsePoint);
                yield return Frames(3);
                yield return For(0.06f, Key.F);
            }
            Assert.IsTrue(hostage.escort.Waiting, "wartet");

            yield return Next("Zugriff");
            var guard = Mission.enemies[1];
            Assert.IsTrue(guard.isActiveAndEnabled);
            Move(2f, 8.4f, 2f, 1.2f, 7f);
            yield return new WaitForSeconds(1.5f);
            yield return For(0.06f, Key.F);
            yield return new WaitForSeconds(0.6f);
            Fell(Mission.enemies[2].dummy);
            Move(3f, 5.6f, guard.Head.x, guard.Head.y, guard.Head.z);
            yield return Drop(guard.dummy);

            yield return Next("Ziele");
            Move(2.2f, 5f, 1f, 1f, 4f);
            foreach (var thing in new Usable[] { Object.FindAnyObjectByType<Evidence>(), Object.FindAnyObjectByType<BombFuse>() })
            {
                var at = thing.UsePoint;
                var from = Vector3.MoveTowards(new Vector3(at.x, 0f, at.z), new Vector3(3.2f, 0f, 4.4f), 1.1f);
                Move(from.x, from.z, at.x, at.y, at.z);
                yield return new WaitForSeconds(0.3f);
                Look.LookAt(at);
                yield return For(4.5f, Key.F);
            }

            yield return Next("Bereit für den Einsatz");
            Assert.IsTrue(Tutorial.Over);
            Assert.IsTrue(Mission.Objectives.All(o => o.Done));
            yield return Until(() => hostage.escort.Safe, 40f, "die Geisel findet hinaus");
            Assert.IsFalse(Hud.ResultOpen, "keine Auswertung");
            Assert.AreEqual(start, JsonUtility.ToJson(LoadoutStore.Load()), "die eigene Ausrüstung bleibt, wie sie war");

            Down(Key.M);
            for (int i = 0; i < 200 && SceneManager.GetActiveScene().name != Game.RangeScene; i++) yield return null;
            Down();
            yield return Frames(10);
            Assert.AreEqual(Game.RangeScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Hud.MissionsOpen, "gleich die Einsätze");
            Assert.IsTrue(CalmBreach.Tutorial.Seen);
        }

        [UnityTest]
        public IEnumerator Tore_sperren_den_Weg_und_geben_ihn_nach_und_nach_frei()
        {
            yield return new WaitForSeconds(0.5f);
            bool Way(Vector3 to)
            {
                var path = new NavMeshPath();
                return NavMesh.CalculatePath(new Vector3(-3.5f, 0f, 1f), to, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            }
            var rooms = new[] { new Vector3(-1.5f, 0f, 10.5f), new Vector3(-2f, 0f, 19f), new Vector3(3f, 0f, 22.6f), new Vector3(2.4f, 0f, 18f), new Vector3(2.6f, 0f, 10.4f), new Vector3(2.4f, 0f, 5f), new Vector3(3.5f, 0f, -3f) };
            for (int i = 0; i < rooms.Length - 1; i++) Assert.IsFalse(Way(rooms[i]), "Raum " + i + " ist noch zu");
            string[] opens = { "Türkamera", "Granaten", "Im Dunkeln", "Festnehmen", "Geiseln", "Zugriff", "Ziele" };
            for (int i = 0; i < rooms.Length; i++)
            {
                yield return SkipTo(opens[i]);
                foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
                foreach (var door in Object.FindObjectsByType<Door>()) if (!door.Breached) door.Breach(Vector3.forward);
                yield return new WaitForSeconds(2.2f);
                Assert.IsTrue(Way(rooms[i]), opens[i] + " ist erreichbar");
                if (i + 2 < rooms.Length) Assert.IsFalse(Way(rooms[i + 1]), "danach ist noch zu");
            }
            // Und wirklich zu Fuß hindurch
            Move(-3.5f, 1f, -3.5f, 1.6f, 5f);
            foreach (var room in rooms) yield return WalkTo(room);
        }

        [UnityTest]
        public IEnumerator Eine_erschossene_Zielperson_kommt_noch_einmal()
        {
            yield return SkipTo("Festnehmen");
            Move(4.6f, 19.2f, 3.4f, 1.4f, 14.7f);
            yield return Until(() => Tutorial.Arrived, 1f, "im Raum");
            var first = Mission.enemies[0];
            first.Surrender();
            yield return Frames(3);
            Assert.IsTrue(Tutorial.Current.Lines[1].Done);
            Assert.IsFalse(Tutorial.Current.Lines[0].Done, "gerufen hat noch niemand");
            Fell(first.dummy);
            yield return Frames(3);
            Assert.IsTrue(Tutorial.Warning, "ein Hinweis, kein Vorwurf");
            Assert.IsFalse(Tutorial.Current.Lines[1].Done);
            yield return Until(() => Mission.enemies[0] != first, 4f, "Ersatz");
            yield return Frames(3);
            Assert.IsTrue(Mission.enemies[0].Alive && Mission.enemies[0].isActiveAndEnabled);
            Player.Callout.Call();
            Mission.enemies[0].Surrender();
            Mission.enemies[0].Arrest();
            yield return Until(() => Tutorial.Current.Title == "Übersicht", 4f, "geschafft");
        }

        [UnityTest]
        public IEnumerator Niemand_geht_zu_Boden_und_die_Geisel_ist_sicher()
        {
            for (int i = 0; i < 30; i++)
            {
                Health.Hit(Vector3.zero, 40f);
                yield return null;
            }
            Assert.IsFalse(Health.Down);
            Fell(Mission.hostages[0].dummy);
            yield return Frames(3);
            Assert.IsTrue(Mission.hostages[0].dummy.Alive);
            Assert.IsTrue(Tutorial.Warning);
            Assert.IsFalse(Hud.ResultOpen);
        }

        [UnityTest]
        public IEnumerator Im_Pausenmenue_laesst_sich_ueberspringen_und_gehen()
        {
            CalmBreach.Tutorial.File.Delete();
            Player.enabled = true;
            yield return Frames(5);
            Assert.AreEqual(1, Tutorial.Number);
            yield return Type(Key.Escape);
            Assert.IsTrue(Hud.PauseOpen);
            Assert.IsNull(Root.Q<Button>("zur-ausruestung"), "die Ausrüstung ist hier fest");
            Press("ueberspringen");
            yield return Frames(3);
            Assert.IsFalse(Hud.PauseOpen);
            Assert.AreEqual(2, Tutorial.Number);
            yield return Type(Key.B);
            Assert.IsFalse(Hud.LoadoutOpen);
            Assert.IsFalse(CalmBreach.Tutorial.Seen, "wer das Spiel jetzt schließt, sieht es beim nächsten Mal wieder");

            Press("andere-karte");
            for (int i = 0; i < 200 && SceneManager.GetActiveScene().name != Game.RangeScene; i++) yield return null;
            yield return Frames(10);
            Assert.IsTrue(CalmBreach.Tutorial.Seen);
            Assert.AreEqual(Game.RangeScene, SceneManager.GetActiveScene().name, "bleibt auf dem Schießstand");
            Assert.IsFalse(Hud.MissionsOpen);
            Assert.IsNotNull(Root.Q<Button>("tutorial"), "dort jederzeit wieder zu starten");
        }

        [UnityTest]
        public IEnumerator Alle_Texte_passen_auch_zum_Gamepad()
        {
            foreach (bool pad in new[] { false, true })
            {
                Keys.PadUsed = pad;
                foreach (var step in (System.Collections.Generic.List<CalmBreach.Tutorial.Step>)typeof(Tutorial).GetField("steps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Tutorial))
                {
                    string note = Keys.Fill(step.Note());
                    Assert.IsFalse(note.Contains("{") || note.Contains("–"), note);
                    foreach (var line in step.Lines)
                    {
                        Assert.IsNotEmpty(line.Text());
                        foreach (var key in line.Keys) Assert.AreNotEqual("–", Keys.Name(key), $"{step.Title}: {key}");
                    }
                }
            }
            yield return null;
        }
    }

    /// <summary>Der allererste Start des Spiels.</summary>
    [Category("Tutorial")]
    public sealed class FirstStartTests : MenuFixture
    {
        protected override bool Newcomer => true;

        [UnityTest]
        public IEnumerator Beim_ersten_Mal_beginnt_das_Spiel_mit_dem_Tutorial_danach_auf_dem_Schiessstand()
        {
            Assert.AreEqual(Game.TutorialScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Mission.Training);
            yield return SceneManager.LoadSceneAsync(Game.RangeScene);
            yield return Frames(5);
            Assert.AreEqual(Game.TutorialScene, SceneManager.GetActiveScene().name, "abgebrochen zählt nicht");

            Find();
            for (int i = 0; i < 30 && !Mission.tutorial.Over; i++)
            {
                Mission.tutorial.Skip();
                yield return Frames(2);
            }
            Assert.IsTrue(Tutorial.Seen);
            yield return SceneManager.LoadSceneAsync(Game.RangeScene);
            yield return Frames(5);
            Assert.AreEqual(Game.RangeScene, SceneManager.GetActiveScene().name);
            Assert.IsNull(Mission);
            Find();
            Assert.IsTrue(Look.cam.enabled);
        }
    }

    [Category("Tutorialbilder")]
    public sealed class TutorialPictures : TutorialFixture
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Bilder()
        {
            Calm();
            yield return new WaitForSecondsRealtime(0.5f);
            Look.LookAt(new Vector3(-3.5f, 1.8f, 0f));
            yield return Capture("tut_start");
            var views = new (string title, float x, float z, float toX, float toY, float toZ)[]
            {
                ("Haltung", 5f, -8f, -1f, 1.8f, 0f), ("Schießen", -2f, 1.2f, -4.2f, 1.1f, 8f), ("Fokus", -2f, 3.8f, -3.6f, 1.1f, 8f), ("Türkamera", -2f, 9.8f, -3.5f, 1.2f, 13f), ("Verdrahtete Türen", -3.3f, 11.9f, -3.2f, 1.05f, 13f), ("Eintreten", -1f, 13.6f, -5f, 1.1f, 17f),
                ("Granaten", -1.4f, 18f, -4f, 1.1f, 24f), ("Im Dunkeln", 0.9f, 22.6f, 6f, 1.1f, 21f), ("Festnehmen", 5f, 19.2f, 3f, 1.1f, 14f), ("Geiseln", 1.8f, 12.2f, 4.5f, 0.9f, 8.6f),
                ("Zugriff", 3.6f, 11.6f, 2f, 1.2f, 7f), ("Zugriff", 4.4f, 6.2f, 2.3f, 1.2f, 1.5f), ("Ziele", 2f, 6.2f, 3.6f, 0.8f, 0.5f), ("Bereit für den Einsatz", 4.6f, 5.8f, 1f, 0.8f, 2.4f)
            };
            foreach (var (title, x, z, toX, toY, toZ) in views)
            {
                yield return SkipTo(title);
                Stand(x, z, new Vector3(toX, toY, toZ));
                yield return new WaitForSecondsRealtime(1.6f);
                Look.LookAt(new Vector3(toX, toY, toZ));
                yield return null;
                yield return Tile();
            }
            SaveSheet("tut_raeume");
            Keys.PadUsed = true;
            Root.Q("lektion").parent.MarkDirtyRepaint();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("tut_gamepad");
            Hud.PauseOpen = true;
            yield return Capture("tut_pause");
            Hud.PauseOpen = false;
        }
    }

    /// <summary>Grundriss für sich, weil er die Kamera umbaut.</summary>
    [Category("Tutorialbilder")]
    public sealed class TutorialPlan : TutorialFixture
    {
        [UnityTest]
        public IEnumerator Grundriss()
        {
            Calm();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Plan("tut_plan", 11f, 17f, 0f);
        }
    }
}
