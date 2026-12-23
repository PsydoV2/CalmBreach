using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Verhalten")]
    public sealed class FeelTests : RangeFixture
    {
        [UnityTest]
        public IEnumerator Schuss_faellt_im_selben_Frame_und_Rueckstoss_faengt_sich()
        {
            yield return Aim();
            int before = Weapon.Ammo;
            var start = Look.cam.transform.forward;
            Weapon.SetTrigger(false, true);
            yield return null;
            Assert.AreEqual(before - 1, Weapon.Ammo);

            float peak = 0f;
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                peak = Mathf.Max(peak, Vector3.Angle(start, Look.cam.transform.forward));
                yield return null;
            }
            Assert.Greater(peak, 0.2f, "Rückstoß ist sichtbar");
            yield return new WaitForSeconds(0.7f);
            Assert.Less(Vector3.Angle(start, Look.cam.transform.forward), 0.08f, "Blick kehrt von selbst zurück");
        }

        [UnityTest]
        public IEnumerator Dauerfeuer_haelt_die_Feuerrate()
        {
            Look.LookAt(new Vector3(6.9f, 3f, 8f));
            int start = Weapon.Ammo;
            float from = Time.time;
            Weapon.SetTrigger(true, true);
            yield return new WaitForSeconds(1.5f);
            Weapon.SetTrigger(false, false);
            float rate = (start - Weapon.Ammo - 1) / (Time.time - from) * 60f;
            Assert.AreEqual(Weapon.data.roundsPerMinute, rate, 45f);
        }

        [UnityTest]
        public IEnumerator Brusttreffer_faellen_in_zwei_bis_drei_Schuss_und_Ragdoll_fliegt_in_Schussrichtung()
        {
            var dummy = Groups[0].members[0];
            yield return Aim();
            int shots = 0;
            var chestBefore = Center(Bone(dummy, "Brust"));
            var direction = (chestBefore - Weapon.eye.position).normalized;
            while (dummy.Alive && shots < 5)
            {
                yield return Shoot(dummy, "Brust");
                shots++;
            }
            Assert.IsFalse(dummy.Alive);
            Assert.That(shots, Is.InRange(1, 3));
            yield return new WaitForSeconds(1f);
            var moved = Center(Bone(dummy, "Brust")) - chestBefore;
            Assert.Greater(Vector3.Dot(moved, direction), 0.4f, "fällt nach hinten weg, Bewegung " + moved);
            Assert.Less(moved.y, -0.5f, "liegt am Boden");
            Assert.Less(moved.magnitude, 5f, "explodiert nicht");
            foreach (var bone in dummy.bones) Assert.Greater(bone.transform.position.y, -0.1f, bone.name + " fällt nicht durch den Boden");
        }

        [UnityTest]
        public IEnumerator Kopftreffer_faellt_sofort_mit_Hitstop_und_Marker()
        {
            var dummy = Groups[3].members[0];
            yield return Aim();
            Look.LookAt(Center(Bone(dummy, "Kopf")));
            Weapon.SetTrigger(false, true);
            yield return null;
            Assert.IsFalse(dummy.Alive);
            Assert.IsTrue(Game.I.clock.InHitstop);
            Assert.Greater(Game.I.hud.MarkerAlpha, 0.5f);

            float start = Time.unscaledTime;
            while (Game.I.clock.InHitstop) yield return null;
            Assert.AreEqual(0.04f, Time.unscaledTime - start, 0.02f);
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "einzelnes Ziel löst keine Zeitlupe aus");
        }

        [UnityTest]
        public IEnumerator Letzte_Puppe_im_Zimmer_loest_Zeitlupe_aus_und_alle_stehen_wieder_auf()
        {
            yield return Aim();
            var room = Groups[0];
            for (int i = 0; i < room.members.Length; i++)
            {
                Assert.AreEqual(1f, Game.I.clock.SlowFactor, 0.01f, "vorher keine Zeitlupe");
                Look.LookAt(Center(Bone(room.members[i], "Kopf")));
                Weapon.SetTrigger(false, true);
                yield return null;
                Assert.IsFalse(room.members[i].Alive, room.members[i].name);
                if (i < room.members.Length - 1) yield return new WaitForSeconds(0.25f);
            }

            Assert.AreEqual(Game.I.feel.slowScale, Game.I.clock.SlowFactor, 0.02f);
            float start = Time.unscaledTime;
            while (Game.I.clock.SlowFactor < 0.999f && Time.unscaledTime - start < 2f) yield return null;
            Assert.AreEqual(0.5f, Time.unscaledTime - start, 0.06f);

            yield return new WaitForSeconds(3.6f);
            Assert.AreEqual(room.members.Length, room.AliveCount);
            foreach (var bone in room.members[0].bones) Assert.IsTrue(bone.body.isKinematic);
            Assert.AreEqual(1f, room.members[0].pelvis.localScale.x, 0.001f);
            Assert.AreEqual(0.96f, room.members[0].pelvis.position.y, 0.02f);
        }

        [UnityTest]
        public IEnumerator Ruckler_verschluckt_keinen_Klick()
        {
            int before = Weapon.Ammo;
            Weapon.SetTrigger(false, true);
            System.Threading.Thread.Sleep(400);
            yield return null;
            yield return null;
            Assert.AreEqual(before - 1, Weapon.Ammo);
        }

        [UnityTest]
        public IEnumerator Leeres_Magazin_laedt_selbst_nach_und_schiesst_weiter()
        {
            Look.LookAt(new Vector3(6.9f, 3f, 8f));
            Weapon.SetTrigger(true, true);
            float limit = Time.time + 8f;
            while (!Weapon.Reloading && Time.time < limit) yield return null;
            Assert.AreEqual(0, Weapon.Ammo);
            Weapon.SetTrigger(false, false);
            float start = Time.time;
            while (Weapon.Reloading && Time.time < limit) yield return null;
            Assert.AreEqual(Weapon.data.reloadTime + Weapon.data.chargeTime, Time.time - start, 0.06f);
            Assert.AreEqual(Weapon.data.magazineSize, Weapon.Ammo);
        }

        [UnityTest]
        public IEnumerator Huelsen_fliegen_sichtbar_und_Deko_zerbricht()
        {
            var vase = Object.FindObjectsByType<Breakable>().OrderByDescending(b => b.transform.position.z).First();
            yield return Aim();
            Look.LookAt(vase.GetComponentInChildren<Renderer>().bounds.center);
            Weapon.SetTrigger(false, true);
            yield return null;
            yield return null;
            Assert.IsFalse(vase.GetComponentInChildren<Renderer>().enabled);
            Assert.AreEqual(1, Object.FindObjectsByType<Casing>().Length);
        }

        [UnityTest]
        public IEnumerator Regler_aendern_die_Config_sofort()
        {
            Game.I.hud.PanelOpen = true;
            yield return null;
            var root = Game.I.hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            var sliders = UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Slider>(root).ToList().Where(s => !string.IsNullOrEmpty(s.label)).ToList();
            Assert.AreEqual(GameFeelConfig.Entries().Count(), sliders.Count);
            sliders.First(s => s.name == "hitstopKillMs").value = 90f;
            yield return null;
            Assert.AreEqual(90f, Game.I.feel.hitstopKillMs, 0.01f);
        }

        [UnityTest]
        public IEnumerator Maus_und_Tastatur_steuern_den_Spieler()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Player.enabled = true;
                yield return null;
                yield return null;
                float yaw = Player.transform.eulerAngles.y;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(100f, 0f) });
                yield return null;
                yield return null;
                Assert.AreEqual(6f, Mathf.DeltaAngle(yaw, Player.transform.eulerAngles.y), 0.5f, "Maus dreht");

                int ammo = Weapon.Ammo;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Assert.Less(Weapon.Ammo, ammo, "Linksklick schießt");

                var from = Player.transform.position;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSeconds(0.5f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.Greater(Vector3.Distance(from, Player.transform.position), 1.5f, "W läuft");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                yield return null;
                yield return null;
                Assert.IsTrue(Game.I.hud.PanelOpen, "Tab öffnet die Regler");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
            }
        }
    }
}
