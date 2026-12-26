using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Klettern durch Fenster und der Ruf zum Aufgeben.</summary>
    [Category("Klettern")]
    public sealed class ClimbTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        /// <summary>Stellt den Spieler vor ein Fenster der Vorderseite, das weit genug von allem entfernt ist.</summary>
        Breakable Before()
        {
            Breakable best = null;
            foreach (var pane in Object.FindObjectsByType<Breakable>())
            {
                if (!pane.glass || pane.returnDelay > 0f || Mathf.Abs(pane.transform.position.z) > 0.3f) continue;
                Stand(pane.transform.position + Vector3.back * 0.85f);
                if (Player.motor.CanClimbNow) return pane;
                best = pane;
            }
            return best;
        }

        void Stand(Vector3 at)
        {
            at.y = 0.05f;
            Player.transform.position = at;
            Look.LookAt(new Vector3(at.x, 1.6f, 6f));
            Player.transform.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }

        void Calm()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
        }

        [UnityTest]
        public IEnumerator Durch_ein_heiles_Fenster_ins_Haus()
        {
            Calm();
            yield return new WaitForSeconds(0.3f);
            var pane = Before();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Player.motor.CanClimb, "vor dem Fenster steht der Hinweis");
            Assert.AreEqual("Hinüberklettern", Hud.PromptText);
            Player.motor.SetInput(Vector2.zero, false, false, true);
            yield return Until(() => Player.motor.Climbing, 0.5f, "klettert los");
            float top = 0f;
            for (float t = 0f; t < 3f && Player.motor.Climbing; t += Time.deltaTime)
            {
                top = Mathf.Max(top, Player.transform.position.y);
                yield return null;
            }
            Assert.Greater(top, 0.9f, "über die Fensterbank");
            Assert.AreEqual(1, Player.motor.WindowClimbs, "das war ein Fenster");
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(Player.transform.position.z, 0.2f, "drinnen");
            Assert.Less(Player.transform.position.y, 0.3f, "auf dem Boden");
            Assert.IsFalse(pane.GetComponent<Collider>().enabled, "die Scheibe ist hin");
            Assert.AreEqual(Stance.Stehend, Player.motor.Stance);
            Assert.IsFalse(Player.arsenal.Lowered, "Waffe wieder oben");
            float before = Player.transform.position.x;
            Player.motor.SetInput(Vector2.right, false, false, false);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Mathf.Abs(Player.transform.position.x - before), 0.2f, "läuft weiter");
        }

        [UnityTest]
        public IEnumerator Vor_Waenden_und_Hecken_wird_nur_gesprungen()
        {
            Calm();
            yield return new WaitForSeconds(0.3f);
            // Vorderwand zwischen Tür und Fenster, Hecke am Rand des Grundstücks
            foreach (var (at, way) in new[] { (new Vector3(-12f, 0.05f, 4f), Vector3.left), (new Vector3(0f, 0.05f, -9.9f), Vector3.back) })
            {
                Player.transform.position = at;
                Physics.SyncTransforms();
                Look.LookAt(at + way * 5f + Vector3.up * 1.6f);
                yield return new WaitForSeconds(0.3f);
                Assert.IsFalse(Player.motor.CanClimbNow, "das Grundstück verlässt niemand");
            }
        }

        [UnityTest]
        public IEnumerator Rufen_macht_Angst_und_ist_zu_hoeren()
        {
            var enemy = Only("Wohnzimmer 1", -5.8f, 6.4f, 0f); // schaut weg
            enemy.Nerve = 5f;
            Stand(-6f, 1.4f, new Vector3(-5.8f, 1.4f, 6.4f));
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood);
            Player.Callout.Call();
            Assert.AreEqual(1, Player.Callout.Count);
            Player.Callout.Call();
            Assert.AreEqual(1, Player.Callout.Count, "nicht ohne Atempause");
            yield return null;
            Assert.AreEqual(Mood.Kampf, enemy.Mood, "wer angerufen wird, weiß Bescheid");
            yield return null;
            Assert.GreaterOrEqual(enemy.Fear, 0.55f, "Schreck und Ruf zusammen");
            enemy.Nerve = -1f;
            Player.arsenal.Current.SetAim(true);
            yield return Until(() => enemy.Surrendered, 3f, "gibt auf");
        }

        [UnityTest]
        public IEnumerator Taste_und_gehaltener_Knopf_rufen()
        {
            Calm();
            Player.enabled = true;
            yield return Frames(3);
            yield return Type(Key.Digit5);
            Assert.AreEqual(1, Player.Callout.Count);
            yield return new WaitForSecondsRealtime(1.8f);
            int slot = Player.arsenal.Slot;
            Hold(new GamepadState().WithButton(GamepadButton.North));
            yield return new WaitForSecondsRealtime(0.5f);
            Hold(new GamepadState());
            yield return Frames(3);
            Assert.AreEqual(2, Player.Callout.Count, "halten ruft");
            Assert.AreEqual(slot, Player.arsenal.Slot, "und wechselt nicht die Waffe");
            yield return Tap(GamepadButton.North);
            yield return Frames(3);
            Assert.AreNotEqual(slot, Player.arsenal.Slot, "antippen wechselt");
        }
    }
}
