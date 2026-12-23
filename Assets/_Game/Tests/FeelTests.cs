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
            yield return new WaitForSecondsRealtime(0.07f);
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "läuft weich wieder an");
        }

        [UnityTest]
        public IEnumerator Geraeumtes_Zimmer_bleibt_in_Echtzeit_und_alle_stehen_wieder_auf()
        {
            yield return Aim();
            var room = Groups[0];
            foreach (var dummy in room.members)
            {
                yield return Shoot(dummy, "Kopf");
                Assert.IsFalse(dummy.Alive, dummy.name);
                Assert.AreEqual(1f, Time.timeScale, 0.01f, "keine Zeitlupe");
            }

            yield return new WaitForSeconds(room.standUpDelay + 0.6f);
            Assert.AreEqual(room.members.Length, room.AliveCount);
            foreach (var bone in room.members[0].bones) Assert.IsTrue(bone.body.isKinematic);
            Assert.AreEqual(1f, room.members[0].pelvis.localScale.x, 0.001f);
            Assert.AreEqual(0.96f, room.members[0].pelvis.position.y, 0.02f);
        }

        [UnityTest]
        public IEnumerator Schuss_geht_durch_Tuer_und_Trockenbau_und_hinterlaesst_offene_Loecher()
        {
            Weapon.SetAim(true);
            var hidden = Groups[4];
            foreach (int index in new[] { 0, 1 })
            {
                var dummy = hidden.members[index];
                var chest = Center(Bone(dummy, "Brust"));
                // Davor stellen, damit nichts anderes in der Schusslinie steht
                Player.motor.enabled = false;
                Player.transform.position = new Vector3(chest.x, 0.05f, 11.8f);
                Physics.SyncTransforms();
                yield return null;
                var eye = Weapon.eye.position;
                Physics.Raycast(eye, chest - eye, out var front, 10f, Layers.ShotMask);
                var panel = front.collider.GetComponent<PerforatedPanel>();
                Assert.IsNotNull(panel, "Puppe steht verdeckt, davor ist " + front.collider.name);

                float health = dummy.Health;
                yield return Shoot(dummy, "Brust");
                Assert.Less(dummy.Health, health, panel.name + " wird durchschossen");
                Assert.Greater(panel.HoleCells, 0);
                Assert.IsTrue(panel.IsOpen(front.point + (chest - eye).normalized * 0.02f), "Loch ist offen");

                int cells = panel.HoleCells;
                for (int i = 0; i < 6; i++)
                {
                    Look.LookAt(front.point + new Vector3((i - 2.5f) * 0.08f, 0.3f, 0f));
                    Weapon.SetTrigger(false, true);
                    yield return new WaitForSeconds(0.12f);
                }
                Assert.Greater(panel.HoleCells, cells + 5, "weitere Treffer reißen mehr heraus");
                Player.ResetRange();
                Assert.AreEqual(0, panel.HoleCells);
            }
        }

        [UnityTest]
        public IEnumerator Stahl_und_Beton_halten_Kugeln_auf()
        {
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(2.6f, 0.05f, 20f);
            var dummy = Groups[3].members[0];
            dummy.transform.position = new Vector3(2.6f, 0f, 23.6f);
            Physics.SyncTransforms();
            yield return Aim();
            Look.LookAt(new Vector3(2.6f, 1.5f, 22.5f));
            Weapon.SetTrigger(false, true);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(dummy.maxHealth, dummy.Health);
        }

        [UnityTest]
        public IEnumerator Treffer_bluten_und_lassen_sich_abschalten()
        {
            yield return Aim();
            yield return Shoot(Groups[0].members[1], "Brust");
            Assert.Greater(Game.I.fx.ActiveSplats, 3, "Spritzer auf Wand und Boden");
            Game.I.fx.ClearDecals();
            Game.I.feel.bloodAmount = 0f;
            yield return Shoot(Groups[0].members[1], "Brust");
            Assert.AreEqual(0, Game.I.fx.ActiveSplats);
        }

        [UnityTest]
        public IEnumerator Lehnen_versetzt_die_Kamera_und_stoppt_vor_der_Wand()
        {
            var eye = Weapon.eye;
            foreach (float side in new[] { -1f, 1f })
            {
                Look.SetLean(side);
                yield return new WaitForSeconds(0.35f);
                Assert.AreEqual(side * Game.I.feel.leanOffset, eye.localPosition.x, 0.02f);
                Assert.AreEqual(-side * Game.I.feel.leanAngle, Mathf.DeltaAngle(0f, eye.localEulerAngles.z), 1f);
            }
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(6.45f, 0.05f, -1f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.1f);
            Assert.Less(eye.position.x, 6.9f, "Kamera bleibt vor der Wand");
            Look.SetLean(0f);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(0f, eye.localPosition.x, 0.01f);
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
            yield return Aim();
            // Ein Stück mit freier Schusslinie, manche stehen hinter einer Puppe
            var eye = Weapon.eye.position;
            var vase = Object.FindObjectsByType<Breakable>().First(b =>
                Physics.Raycast(eye, b.GetComponentInChildren<Renderer>().bounds.center - eye, out var hit, 60f, Layers.ShotMask) && hit.collider.GetComponentInParent<Breakable>() == b);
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
                yield return new WaitForSeconds(0.25f);
                Assert.AreEqual(6f * Game.I.feel.mouseSensitivity, Mathf.DeltaAngle(yaw, Player.transform.eulerAngles.y), 0.15f, "Maus dreht");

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
                Assert.Greater(Vector3.Distance(from, Player.transform.position), Game.I.feel.walkSpeed * 0.34f, "W läuft");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSeconds(0.3f);
                Assert.Greater(Look.Lean, 0.9f, "E lehnt nach rechts");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return new WaitForSeconds(0.5f);
                Assert.Less(Look.Lean, -0.9f, "Q lehnt nach links");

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
