using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Alles rund um einen Einsatz: Szenenwechsel, Rückfragen, Neustart, Unterbrechungen.</summary>
    [Category("Ablauf")]
    public sealed class ProcedureTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        IEnumerator Enable()
        {
            Player.enabled = true;
            yield return Frames(3);
        }

        IEnumerator HoldKey(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(Board, new KeyboardState(key));
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(Board, new KeyboardState());
            yield return Frames(2);
        }

        [UnityTest]
        public IEnumerator Neustart_braucht_Halten_und_schreibt_Punkte_gut()
        {
            yield return Enable();
            Fell(Mission.enemies[0].dummy);
            Fell(Mission.enemies[1].dummy);
            yield return null;
            int worth = Mission.WorthNow, before = Career.Now.points;
            Assert.Greater(worth, 0);
            var mission = Mission;
            yield return HoldKey(Key.T, 0.3f);
            Assert.AreSame(mission, Mission, "ein Tippen startet nicht neu");
            Assert.AreEqual(before, Career.Now.points);
            yield return HoldKey(Key.T, 1.1f);
            yield return Frames(3);
            Assert.AreNotSame(mission, Mission);
            Assert.AreEqual(before + worth, Career.Now.points, "das Geschaffte zählt");
            Assert.AreEqual(0, Mission.WorthNow);
        }

        [UnityTest]
        public IEnumerator Pausenmenue_fragt_vor_dem_Abbruch_nach()
        {
            Hud.PauseOpen = true;
            foreach (string way in new[] { "zuruecksetzen", "andere-karte", "beenden" })
            {
                Press(way);
                yield return null;
                Assert.IsTrue(Hud.PauseOpen);
                Assert.AreEqual(DisplayStyle.Flex, Root.Q<Button>("ja").parent.parent.resolvedStyle.display, way);
                Press("nein");
                yield return null;
                Assert.IsFalse(Hud.Unask(), "Rückfrage ist zu");
            }
            Press("andere-karte");
            Assert.IsTrue(Hud.Unask(), "Esc verneint zuerst nur die Rückfrage");
            Assert.IsTrue(Hud.PauseOpen);
        }

        [UnityTest]
        public IEnumerator Ausruesten_geht_nur_vor_dem_Aufbruch()
        {
            yield return Enable();
            Assert.IsFalse(Mission.Underway);
            yield return Type(Key.B);
            Assert.IsTrue(Hud.LoadoutOpen, "am Fahrzeug noch frei");
            yield return Type(Key.B);
            Assert.IsFalse(Hud.LoadoutOpen);
            Player.transform.position = Mission.Exit + new Vector3(0f, 0.05f, 5.5f);
            Physics.SyncTransforms();
            yield return Frames(3);
            Assert.IsTrue(Mission.Underway);
            yield return Type(Key.B);
            Assert.IsFalse(Hud.LoadoutOpen, "unterwegs füllt niemand Granaten nach");
            yield return Frames(5);
            Assert.IsNotNull(Hud.Told, "der Grund steht da");
            Hud.PauseOpen = true;
            Assert.IsFalse(Root.Q<Button>("zur-ausruestung").enabledSelf);
        }

        [UnityTest]
        public IEnumerator Ein_Schuss_oder_Wurf_ist_schon_der_Aufbruch()
        {
            Arsenal.grenades.Refill(1, 1, 1);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(Mission.Underway);
            Arsenal.grenades.Prepare(GrenadeKind.Rauch);
            Arsenal.grenades.Throw(GrenadeKind.Rauch);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Mission.Underway);
        }

        [UnityTest]
        public IEnumerator Fensterwechsel_haelt_das_Spiel_an()
        {
            yield return Enable();
            Assert.IsFalse(Hud.MenuOpen);
            Player.SendMessage("OnApplicationFocus", false);
            yield return Frames(2);
            Assert.IsTrue(Hud.PauseOpen);
            Assert.AreEqual(0f, Time.timeScale, 0.01f);
            Player.SendMessage("OnApplicationFocus", true);
            yield return Frames(2);
            Assert.IsTrue(Hud.PauseOpen, "läuft nicht von selbst weiter");
        }

        [UnityTest]
        public IEnumerator Vorhang_deckt_den_Szenenwechsel()
        {
            Passage.Swift = false;
            for (int i = 0; i < 400 && Passage.Covered > 0f; i++) yield return null;
            Assert.AreEqual(0f, Passage.Covered);
            var before = Mission;
            Mission.Begin(Game.I.missions[0]);
            Assert.IsTrue(Passage.Busy);
            Assert.IsTrue(Mission.Quiet, "niemand schießt durch den Vorhang");
            Passage.To(Game.HotelScene);
            float last = 0f, top = 0f;
            for (int i = 0; i < 2000 && Game.I != null && Mission == before; i++)
            {
                Assert.GreaterOrEqual(Passage.Covered, last, "geht ohne Sprung zu");
                last = top = Passage.Covered;
                yield return null;
            }
            Assert.AreEqual(1f, top, 0.001f, "ganz zu, bevor die Szene wechselt");
            for (int i = 0; i < 2000 && (Game.I == null || Mission == null || Mission == before); i++) yield return null;
            Assert.AreEqual(Game.HouseScene, SceneManager.GetActiveScene().name, "der erste Weg gilt");
            Assert.IsFalse(Passage.Busy);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(0f, Passage.Covered);
            Assert.AreEqual(DisplayStyle.None, Root.Q("vorhang").resolvedStyle.display);
        }
    }
}
