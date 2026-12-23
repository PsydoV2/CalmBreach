using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Haus")]
    public sealed class FocusTests : RangeFixture
    {
        static TimeController Clock => Game.I.clock;

        /// <summary>Strecke des Spielers je echter Sekunde beim Geradeauslaufen.</summary>
        IEnumerator Walk(float[] speed)
        {
            Player.motor.SetInput(Vector2.up, false, false, false);
            yield return new WaitForSecondsRealtime(0.5f);
            float z = Player.transform.position.z, at = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(0.5f);
            speed[0] = (Player.transform.position.z - z) / (Time.realtimeSinceStartup - at);
            Player.motor.SetInput(Vector2.zero, false, false, false);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest]
        public IEnumerator Fokus_bremst_die_Welt_staerker_als_den_Spieler()
        {
            Look.LookAt(new Vector3(0f, 1.6f, 30f));
            var speed = new float[1];
            yield return Walk(speed);
            float normal = speed[0];
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Von allein gibt es keine Zeitlupe");

            Clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Game.I.feel.focusWorld, Time.timeScale, 0.01f);
            yield return Walk(speed);
            Assert.AreEqual(Game.I.feel.focusPlayer, speed[0] / normal, 0.08f, "Der Spieler geht langsam, aber schneller als die Welt");

            Clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
        }

        [UnityTest]
        public IEnumerator Vorrat_leert_sich_laedt_nach_und_haelt_in_der_Pause_an()
        {
            Game.I.feel.focusTime = 0.8f;
            Game.I.feel.focusRecharge = 1f;
            Clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(Clock.Charge, Is.InRange(0.4f, 0.8f));

            Player.enabled = false;
            Clock.Paused = Clock.Held = true;
            yield return null;
            float before = Clock.Charge;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(before, Clock.Charge, 0.001f);
            Clock.Paused = Clock.Held = false;

            yield return new WaitForSecondsRealtime(0.8f);
            Assert.IsFalse(Clock.FocusOn, "Leer endet der Fokus von selbst");
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.Greater(Clock.Charge, 0.95f);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);
        }

        [UnityTest]
        public IEnumerator Im_Fokus_schiesst_man_schneller_als_die_Welt_laeuft_und_Hitstop_bleibt()
        {
            Clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(0.4f);
            Look.LookAt(new Vector3(0f, 1.6f, 30f));
            int before = Weapon.Ammo;
            float at = Time.time;
            Weapon.SetTrigger(true, true);
            yield return null;
            while (Weapon.Ammo > before - 5 && Time.time < at + 3f) { Weapon.SetTrigger(true, false); yield return null; }
            Weapon.SetTrigger(false, false);
            Assert.AreEqual(before - 5, Weapon.Ammo);
            Assert.Less(Time.time - at, 4f * (60f / Weapon.data.roundsPerMinute) * 0.75f);

            Clock.Hitstop(60f);
            Assert.Less(Time.timeScale, 0.05f);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(Game.I.feel.focusWorld, Time.timeScale, 0.01f);
        }
    }
}
