using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Tab im Einsatz: was noch offen ist.</summary>
    public abstract class OverviewFixture : MenuFixture
    {
        /// <summary>Zeilen als "Zahl|Aufgabe|Zusatz".</summary>
        protected static string[] Lines => Root.Q("uebersicht").Query(className: "overview__line").ToList()
            .Select(l => string.Join("|", l.Query<Label>().ToList().Select(t => t.text))).ToArray();

        protected void Down(params Key[] keys) => InputSystem.QueueStateEvent(Board, new KeyboardState(keys));
    }

    [Category("Uebersicht")]
    public sealed class OfficeOverviewTests : OverviewFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Tab_zeigt_was_noch_offen_ist_und_das_Spiel_laeuft_weiter()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Player.enabled = true;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(0f, Hud.OverviewAlpha, "ohne Taste nichts");

            Down(Key.Tab);
            yield return new WaitForSecondsRealtime(4f);
            Assert.Greater(Hud.OverviewAlpha, 0.99f, "bleibt, solange man hält");
            Assert.IsFalse(Hud.MenuOpen, "kein Menü");
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
            Assert.IsTrue(Hud.Gear.AmmoVisible && Hud.Gear.SlotsVisible, "Munition und Granaten dazu");
            Assert.AreEqual(new[] { "3|Geiseln befreien|von 3", "19|Gegner|von 19", "3|Beweise sichern|von 3", "1|Zielperson festnehmen|" }, Lines);

            var target = Object.FindAnyObjectByType<ArrestTarget>();
            foreach (var enemy in Mission.enemies.Where(e => e != target.person).Take(4)) Fell(enemy.dummy);
            Mission.hostages[0].Untie(5f);
            Object.FindObjectsByType<Evidence>()[0].Use(2f);
            target.person.enabled = true;
            target.person.Surrender();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(new[] { "2|Geiseln befreien|von 3, 1 auf dem Weg nach draußen", "15|Gegner|von 19, 1 festzunehmen", "2|Beweise sichern|von 3", "1|Zielperson festnehmen|gibt auf" }, Lines);
            yield return Capture("t1_uebersicht");
            target.person.Arrest();
            yield return Frames(3);
            Assert.AreEqual("0|Zielperson festnehmen|erledigt", Lines[3]);

            Down(Key.Tab, Key.W);
            var from = Player.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Vector3.Distance(from, Player.transform.position), 0.4f, "man geht dabei weiter");

            Down();
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(0f, Hud.OverviewAlpha, 0.01f, "losgelassen ist es weg");

            yield return Type(Key.Tab);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.Greater(Hud.OverviewAlpha, 0.99f, "antippen zeigt es ein paar Sekunden");
            yield return new WaitForSecondsRealtime(2.8f);
            Assert.AreEqual(0f, Hud.OverviewAlpha, 0.01f);
        }

        [UnityTest]
        public IEnumerator Am_Gamepad_zeigt_Halten_die_Uebersicht_und_Antippen_die_Nachtsicht()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Arsenal.Loadout.helmet = Helmet.Nachtsicht;
            Player.enabled = true;
            yield return Frames(3);
            bool before = Game.I.nightVision.On;
            yield return Tap(GamepadButton.Select);
            yield return Frames(2);
            Assert.AreNotEqual(before, Game.I.nightVision.On, "antippen schaltet");
            Assert.AreEqual(0f, Hud.OverviewAlpha, 0.01f);
            Hold(Knob(GamepadButton.Select));
            yield return new WaitForSecondsRealtime(1f);
            Assert.Greater(Hud.OverviewAlpha, 0.9f, "halten zeigt die Übersicht");
            Hold(new GamepadState());
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreNotEqual(before, Game.I.nightVision.On, "und schaltet nicht zurück");
            Assert.AreEqual(0f, Hud.OverviewAlpha, 0.01f);
        }
    }

    [Category("Uebersicht")]
    public sealed class WarehouseOverviewTests : OverviewFixture
    {
        protected override string Scene => Game.WarehouseScene;

        [UnityTest]
        public IEnumerator Bombe_nennt_auf_Nachfrage_die_Restzeit()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Player.enabled = true;
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            Down(Key.Tab);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual("1|Bombe entschärfen|", Lines[2], "ohne Frist keine Uhr");
            Arsenal.Loadout.difficulty = Difficulty.Fordernd;
            yield return Frames(3);
            Assert.AreEqual("1|Bombe entschärfen|noch 8:00", Lines[2]);
            yield return Capture("t2_uebersicht_lager");
            Object.FindAnyObjectByType<Bomb>().Defuse(10f);
            yield return Frames(3);
            Assert.AreEqual("0|Bombe entschärfen|erledigt", Lines[2]);
        }
    }
}
