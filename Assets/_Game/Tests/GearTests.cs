using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    [Category("Geraet")]
    public sealed class GearTests : RangeFixture
    {
        PlayerMotor Motor => Player.motor;

        [UnityTest]
        public IEnumerator Ducken_Liegen_und_Schleichen_mit_Lehnen_nach_beiden_Seiten()
        {
            var eye = Look.cam.transform;
            foreach (var (stance, sneak, height, lean) in new[] { (Stance.Stehend, true, 1.68f, 1f), (Stance.Geduckt, false, 1.02f, 1f), (Stance.Geduckt, true, 1.02f, 1f), (Stance.Liegend, false, 0.36f, 0.75f), (Stance.Liegend, true, 0.36f, 0.75f) })
            {
                Motor.TrySetStance(stance);
                Motor.SetInput(Vector2.zero, false, sneak, false);
                Look.SetLean(0f);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(height, eye.localPosition.y, 0.02f, stance + " Augenhöhe");
                foreach (float side in new[] { -1f, 1f })
                {
                    Look.SetLean(side);
                    yield return new WaitForSeconds(0.4f);
                    Assert.AreEqual(side * Game.I.feel.leanOffset * lean, eye.localPosition.x, 0.03f, $"{stance} schleichend={sneak} lehnt {side}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Jede_Haltung_hat_ihr_Tempo_und_Schleichen_ist_leise()
        {
            var feel = Game.I.feel;
            float loud = Motor.Loudness;
            foreach (var (stance, sneak, speed) in new[] { (Stance.Stehend, false, feel.walkSpeed), (Stance.Stehend, true, feel.sneakSpeed), (Stance.Geduckt, false, feel.crouchSpeed), (Stance.Liegend, false, feel.proneSpeed) })
            {
                Player.transform.position = new Vector3(0f, 0.05f, -1f);
                Physics.SyncTransforms();
                Motor.TrySetStance(stance);
                Motor.SetInput(Vector2.up, false, sneak, false);
                yield return new WaitForSeconds(0.6f);
                var from = Player.transform.position;
                float start = Time.time;
                yield return new WaitForSeconds(0.4f);
                float measured = Vector3.Distance(from, Player.transform.position) / (Time.time - start);
                Assert.AreEqual(speed, measured, speed * 0.08f, stance + " schleichend=" + sneak);
                if (sneak) Assert.Less(Motor.Loudness, loud * 0.3f);
            }
            // Sprinten richtet auf
            Motor.SetInput(Vector2.up, true, false, false);
            Assert.AreEqual(Stance.Stehend, Motor.Stance);
        }

        [UnityTest]
        public IEnumerator Unter_dem_Tisch_kann_man_nicht_aufstehen()
        {
            Motor.TrySetStance(Stance.Liegend);
            yield return new WaitForSeconds(0.6f);
            Player.transform.position = new Vector3(3.6f, 0.03f, 7.75f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.1f);
            Assert.IsFalse(Motor.TrySetStance(Stance.Stehend));
            Assert.AreEqual(Stance.Liegend, Motor.Stance);
            Player.transform.position = new Vector3(0f, 0.03f, 4f);
            Physics.SyncTransforms();
            yield return null;
            Assert.IsTrue(Motor.TrySetStance(Stance.Stehend));
        }

        IEnumerator Draw(int slot)
        {
            Arsenal.Select(slot);
            yield return new WaitForSeconds(Game.I.feel.swapTime + 0.15f);
            Assert.IsTrue(Arsenal.Current.Ready, "Gegenstand ist bereit");
        }

        void Equip(SpecialKind special)
        {
            Arsenal.Loadout.special = special;
            Arsenal.Apply(Arsenal.Loadout);
        }

        void Stand(Vector3 position)
        {
            Motor.enabled = false;
            Player.transform.position = position;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Waffenwechsel_behaelt_Munition_und_Pistole_schiesst_einzeln()
        {
            Look.LookAt(new Vector3(6.9f, 3f, 8f));
            Weapon.SetTrigger(false, true);
            yield return null;
            int rifle = Weapon.Ammo;
            yield return Draw(1);
            var pistol = Arsenal.secondary;
            Assert.IsTrue(pistol.gameObject.activeSelf);
            Assert.IsFalse(Weapon.gameObject.activeSelf);

            int before = pistol.Ammo;
            pistol.SetTrigger(true, true);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(before - 1, pistol.Ammo, "gehaltene Taste feuert nur einmal");
            pistol.SetTrigger(false, false);

            yield return Draw(0);
            Assert.AreEqual(rifle, Weapon.Ammo);
            // Klick während des Ziehens geht nicht verloren
            Arsenal.Select(1);
            yield return new WaitForSeconds(Game.I.feel.swapTime * 0.6f);
            pistol.SetTrigger(false, true);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(before - 2, pistol.Ammo);
        }

        [UnityTest]
        public IEnumerator Jedes_Anbauteil_wirkt_ist_sichtbar_und_das_Visier_sitzt_auf_der_Schusslinie()
        {
            var eye = Look.cam.transform;
            yield return Draw(1);
            foreach (var weapon in Arsenal.primaries.Prepend(Arsenal.secondary))
            {
                bool first = weapon != Arsenal.secondary;
                if (first)
                {
                    Arsenal.Loadout.primary = weapon.data.name;
                    Arsenal.Apply(Arsenal.Loadout);
                    if (Arsenal.Slot != 0) Arsenal.Select(0);
                    yield return new WaitForSeconds(Game.I.feel.swapTime + 0.15f);
                    Assert.AreEqual(weapon, Arsenal.Current);
                    Assert.IsTrue(weapon.Ready, weapon.label);
                }
                var names = first ? Arsenal.Loadout.PartsOf(weapon.data) : Arsenal.Loadout.secondaryParts;
                foreach (var part in weapon.data.attachments)
                {
                    Loadout.Choose(weapon.data, names, part);
                    Arsenal.Apply(Arsenal.Loadout);
                    var chosen = Loadout.Resolve(weapon.data, names);
                    Assert.Contains(part, chosen);
                    Assert.AreEqual(chosen.Count, chosen.Select(c => c.slot).Distinct().Count(), "je Platz ein Teil");
                    foreach (var fitting in weapon.view.fittings)
                        if (fitting.part != null) Assert.AreEqual(chosen.Contains(fitting.data), fitting.part.activeSelf, $"{weapon.label}: {fitting.data.name}");
                    Assert.IsTrue(weapon.view.fittings.Any(f => f.data == part), $"{weapon.label} hat ein Modell für {part.name}");
                    if (part.magazineSize > 0) Assert.AreEqual(part.magazineSize, weapon.Ammo);
                    Assert.AreEqual(part.suppressed, part.slot == AttachmentSlot.Mündung && weapon.Stats.suppressed);

                    if (part.slot != AttachmentSlot.Visier) continue;
                    weapon.SetAim(true);
                    yield return new WaitForSeconds(0.35f);
                    var optic = weapon.view.fittings.First(f => f.data == part);
                    var local = eye.InverseTransformPoint(optic.sight.position);
                    Assert.Less(new Vector2(local.x, local.y).magnitude, 0.0015f, $"{weapon.label}: {part.name} mittig");
                    if (optic.reticle != null) Assert.IsTrue(optic.reticle.gameObject.activeSelf, part.name + " zeigt das Absehen");
                    float wide = Camera.VerticalToHorizontalFieldOfView(Look.cam.fieldOfView, 16f / 9f);
                    Assert.AreEqual(Game.I.feel.fovAim * weapon.Stats.zoom, wide, 1f);
                    weapon.SetAim(false);
                }
            }
        }

        [UnityTest]
        public IEnumerator Schalldaempfer_ohne_Feuer_und_Griff_senkt_den_Rueckstoss()
        {
            float plain = Weapon.Stats.recoil;
            Loadout.Choose(Weapon.data, Arsenal.Loadout.primaryParts, Weapon.data.attachments.First(a => a.name == "Senkrechter Griff"));
            Arsenal.Apply(Arsenal.Loadout);
            Assert.Less(Weapon.Stats.recoil, plain * 0.8f);
            var bare = Weapon.muzzle;
            Loadout.Choose(Weapon.data, Arsenal.Loadout.primaryParts, Weapon.data.attachments.First(a => a.suppressed));
            Arsenal.Apply(Arsenal.Loadout);
            Assert.AreNotEqual(bare, Weapon.muzzle);
            Weapon.SetTrigger(false, true);
            yield return null;
            yield return null;
            Assert.IsFalse(Weapon.view.flash.activeSelf);
        }

        [UnityTest]
        public IEnumerator Pause_fuehrt_in_alle_Menues_und_die_Anzeige_stimmt()
        {
            var hud = Game.I.hud;
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            void Press(string name)
            {
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = root.Q<Button>(name);
                Assert.IsNotNull(submit.target, name);
                root.Q<Button>(name).SendEvent(submit);
            }

            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
            yield return null;
            yield return null;
            Assert.AreEqual(Weapon.Ammo.ToString(), root.Q<Label>(className: "gear__ammo").text);
            Assert.AreEqual("/ " + Weapon.Stats.magazineSize, root.Q<Label>(className: "gear__size").text);

            // Nach dem Schuss steht die Zahl da, in Ruhe ist das Bild leer.
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(hud.Gear.AmmoVisible);
            yield return new WaitForSecondsRealtime(5.5f);
            Assert.IsFalse(hud.Gear.AmmoVisible || hud.Gear.SlotsVisible, "in Ruhe bleibt nichts stehen");
            Assert.AreEqual(0f, hud.Shown[2] + hud.Shown[3], 0.01f, "Fokus und Gesundheit nur bei Bedarf");

            hud.PauseOpen = true;
            yield return null;
            Press("zur-ausruestung");
            Assert.IsTrue(hud.LoadoutOpen);
            Assert.IsFalse(hud.PauseOpen);
            Press("fertig");
            hud.PauseOpen = true;
            Press("zum-spielgefuehl");
            Assert.IsTrue(hud.PanelOpen);
            Assert.IsFalse(hud.PauseOpen);
            hud.PanelOpen = false;
            hud.PauseOpen = true;
            Press("zuruecksetzen");
            Assert.AreEqual(Weapon.Stats.magazineSize, Weapon.Ammo, "Zurücksetzen füllt auf");
            Assert.IsFalse(hud.MenuOpen);

            foreach (var gun in Arsenal.primaries.Append(Arsenal.secondary))
                foreach (var fitting in gun.view.fittings)
                    Assert.AreEqual(fitting.part != null, fitting.data.icon != null, "Symbol für " + fitting.data.name);
        }

        [UnityTest]
        public IEnumerator Menue_waehlt_speichert_und_laedt_die_Ausruestung()
        {
            var hud = Game.I.hud;
            hud.LoadoutOpen = true;
            yield return null;
            var root = hud.GetComponent<UIDocument>().rootVisualElement;
            IEnumerator Press(string name)
            {
                var button = root.Q<Button>(name);
                Assert.IsNotNull(button, name);
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = button;
                    button.SendEvent(submit);
                }
                yield return null;
                yield return null;
            }
            yield return Press("teil-Zielfernrohr");
            yield return Press("platz-Magazin");
            yield return Press("teil-Magazin 45");
            yield return Press("reiter-1");
            Assert.IsTrue(Arsenal.secondary.gameObject.activeSelf, "Pistole wird gezeigt");
            yield return Press("platz-Mündung");
            yield return Press("teil-Schalldämpfer");
            yield return Press("reiter-2");
            yield return Press("karte-Blendgranaten");
            yield return Press("reiter-3");
            yield return Press("karte-Ramme");
            Assert.IsTrue(Arsenal.ram.gameObject.activeSelf);
            yield return Press("fertig");
            Assert.IsFalse(hud.MenuOpen);

            Assert.AreEqual(45, Weapon.Ammo);
            Assert.AreEqual(3, Arsenal.grenades.Flashes);
            Assert.AreEqual(0, Arsenal.grenades.Frags);
            var saved = LoadoutStore.Load();
            CollectionAssert.IsSubsetOf(new[] { "Zielfernrohr", "Magazin 45" }, saved.primaryParts);
            CollectionAssert.Contains(saved.secondaryParts, "Schalldämpfer");
            Assert.AreEqual(SpecialKind.Ramme, saved.special);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Weapon.Ready, "Gewehr ist nach dem Menü wieder in der Hand");
            Assert.AreEqual(Vector3.one, Weapon.transform.localScale);
        }

        [UnityTest]
        public IEnumerator Splittergranate_fliegt_faellt_Gegner_und_reisst_die_Wand_auf()
        {
            var room = Groups[0];
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
            var target = room.members[1];
            Stand(new Vector3(-2.4f, 0.05f, 4.5f));
            Look.LookAt(target.transform.position + Vector3.up * 1.9f);
            int before = Arsenal.grenades.Frags;
            Arsenal.grenades.Prepare(GrenadeKind.Splitter);
            Arsenal.grenades.Throw(GrenadeKind.Splitter);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(before - 1, Arsenal.grenades.Frags);
            Assert.AreEqual(1, Object.FindObjectsByType<Grenade>().Length);
            yield return new WaitForSeconds(2.4f);
            Assert.AreEqual(0, Object.FindObjectsByType<Grenade>().Length);
            Assert.IsFalse(target.Alive, "Puppe am Einschlag fällt");
            Assert.IsTrue(Weapon.Ready, "Gewehr ist danach wieder bereit");
            foreach (var bone in target.bones) Assert.Less(bone.transform.position.magnitude, 30f, "Ragdoll bleibt in der Halle");

            var near = Object.Instantiate(Arsenal.grenades.fragPrefab, new Vector3(-1.5f, 0.3f, 12.9f), Quaternion.identity);
            near.fuse = 0.1f;
            near.Launch(Vector3.zero);
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(wall.HoleCells, 30, "großes Loch im Trockenbau");
        }

        [UnityTest]
        public IEnumerator Blendgranate_betaeubt_und_blendet_nur_beim_Hinsehen()
        {
            var room = Groups[0];
            Stand(new Vector3(-2.4f, 0.05f, 5.5f));
            for (int pass = 0; pass < 2; pass++)
            {
                bool facing = pass == 0;
                var spot = new Vector3(-2.6f, 0.4f, 9.4f);
                Look.LookAt(facing ? spot : new Vector3(-2.4f, 1.6f, -3f));
                yield return null;
                var flash = Object.Instantiate(Arsenal.grenades.flashPrefab, spot, Quaternion.identity);
                flash.fuse = 0.1f;
                flash.Launch(Vector3.zero);
                yield return new WaitForSeconds(0.2f);
                Assert.IsTrue(room.members.All(m => m.Alive), "Blendgranate tötet nicht");
                Assert.IsTrue(room.members.Any(m => m.Stunned));
                if (facing) Assert.Greater(Game.I.hud.Blindness, 0.2f);
                else Assert.Less(Game.I.hud.Blindness, 0.02f);
                yield return new WaitForSeconds(4.3f);
                Assert.IsTrue(room.members.All(m => !m.Stunned), "erholen sich");
                Assert.AreEqual(0f, Game.I.hud.Blindness, 0.01f);
            }
        }

        static Door NearestDoor(Vector3 position) => Object.FindObjectsByType<Door>().OrderBy(d => Vector3.Distance(d.transform.position, position)).First();

        [UnityTest]
        public IEnumerator Tuerschrotflinte_oeffnet_am_Schloss_aber_nicht_aus_der_Ferne()
        {
            yield return Draw(2);
            var door = NearestDoor(new Vector3(5.2f, 0f, 12f));
            foreach (var (z, opens) in new[] { (6f, false), (10.4f, true) })
            {
                Stand(new Vector3(door.lockPoint.position.x, 0.05f, z));
                Look.LookAt(door.lockPoint.position);
                yield return null;
                int ammo = Arsenal.shotgun.Ammo;
                Arsenal.shotgun.SetTrigger(false, true);
                yield return new WaitForSeconds(0.8f);
                Assert.AreEqual(ammo - 1, Arsenal.shotgun.Ammo);
                Assert.AreEqual(opens, door.Open, "aus " + z);
            }
            Assert.Greater(Mathf.Abs(door.Angle), 70f);
            Assert.Greater(door.leaf.transform.position.z, 12.2f, "fliegt vom Spieler weg auf");
            Player.ResetRange();
            Assert.IsFalse(door.Open);
            Assert.AreEqual(0f, door.transform.localEulerAngles.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator Ramme_oeffnet_Tueren_bricht_Trockenbau_und_wirft_um()
        {
            Equip(SpecialKind.Ramme);
            yield return Draw(2);
            var door = NearestDoor(new Vector3(-6.2f, 0f, 13.4f));
            Stand(new Vector3(-5.7f, 0.05f, 12.5f));
            Look.LookAt(new Vector3(-5.7f, 1.3f, 13.4f));
            yield return null;
            Arsenal.ram.SetTrigger(false, true);
            yield return new WaitForSeconds(0.9f);
            Assert.IsTrue(door.Open);

            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
            Stand(new Vector3(-0.6f, 0.05f, 12.5f));
            Look.LookAt(new Vector3(-0.6f, 1.6f, 13.4f));
            yield return null;
            Arsenal.ram.SetTrigger(false, true);
            yield return new WaitForSeconds(0.9f);
            Assert.Greater(wall.HoleCells, 8);

            var dummy = Groups[0].members[2];
            Stand(dummy.transform.position + new Vector3(0f, 0.05f, -1.1f));
            Look.LookAt(Center(Bone(dummy, "Brust")));
            yield return null;
            Game.I.fx.ClearDecals();
            Arsenal.ram.SetTrigger(false, true);
            yield return new WaitForSeconds(0.9f);
            Assert.IsFalse(dummy.Alive);
            Assert.AreEqual(0, Game.I.fx.ActiveSplats, "stumpfer Schlag blutet nicht");
        }

        [UnityTest]
        public IEnumerator Schild_laesst_die_Pistole_schiessen_nachladen_und_stoesst_zu()
        {
            Equip(SpecialKind.Schild);
            yield return Draw(2);
            var pistol = Arsenal.secondary;
            Assert.IsTrue(Arsenal.shield.gameObject.activeSelf && pistol.gameObject.activeSelf);
            Assert.IsFalse(Arsenal.shield.pistolLeftHand.activeSelf, "linke Hand hält den Schild");
            Look.LookAt(new Vector3(6.9f, 3f, 8f));
            int ammo = pistol.Ammo;
            Arsenal.Current.SetTrigger(false, true);
            yield return null;
            Assert.AreEqual(ammo - 1, pistol.Ammo);
            yield return new WaitForSeconds(0.2f);
            float height = Arsenal.shield.transform.localPosition.y;
            Arsenal.Current.Reload();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Arsenal.shield.pistolLeftHand.activeSelf);
            Assert.Less(Arsenal.shield.transform.localPosition.y, height - 0.2f, "Schild sinkt zum Nachladen");
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(ammo, pistol.Ammo);

            var dummy = Groups[0].members[2];
            Stand(dummy.transform.position + new Vector3(0f, 0.05f, -1.1f));
            Look.LookAt(Center(Bone(dummy, "Brust")));
            yield return null;
            for (int i = 0; i < 3 && dummy.Alive; i++)
            {
                Arsenal.Current.Bash();
                yield return new WaitForSeconds(0.7f);
            }
            Assert.IsFalse(dummy.Alive);
        }

        [UnityTest]
        public IEnumerator Tasten_fuer_Haltung_Waffen_Granaten_und_Menue()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            IEnumerator Hold(float seconds, params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                yield return new WaitForSeconds(seconds);
            }
            try
            {
                Player.enabled = true;
                yield return Hold(0.1f);
                foreach (var (key, stance) in new[] { (Key.C, Stance.Geduckt), (Key.X, Stance.Liegend) })
                {
                    yield return Hold(0.5f, key);
                    Assert.AreEqual(stance, Motor.Stance);
                    yield return Hold(0.4f, Key.LeftAlt, Key.Q);
                    Assert.IsTrue(Motor.Sneaking);
                    Assert.Less(Look.Lean, -0.9f, stance + " mit Alt lehnt links");
                    yield return Hold(0.5f, Key.LeftAlt, Key.E);
                    Assert.Greater(Look.Lean, 0.9f, stance + " mit Alt lehnt rechts");
                    yield return Hold(0.3f);
                }
                yield return Hold(0.3f, Key.X);
                Assert.AreEqual(Stance.Stehend, Motor.Stance, "nochmal X steht auf");

                yield return Hold(0.6f, Key.Digit2);
                Assert.AreEqual(1, Arsenal.Slot);
                yield return Hold(0.6f, Key.Digit3);
                Assert.AreEqual(2, Arsenal.Slot);
                int frags = Arsenal.grenades.Frags;
                yield return Hold(0.4f, Key.G);
                Assert.IsTrue(Arsenal.grenades.Busy);
                Assert.AreEqual(frags, Arsenal.grenades.Frags, "gehalten wird nur ausgeholt");
                yield return Hold(0.5f);
                Assert.AreEqual(frags - 1, Arsenal.grenades.Frags);

                yield return Hold(0.1f, Key.B);
                Assert.IsTrue(Game.I.hud.LoadoutOpen);
                Assert.AreEqual(UnityEngine.CursorLockMode.None, UnityEngine.Cursor.lockState);
                yield return Hold(0.1f);
                yield return Hold(0.1f, Key.Escape);
                Assert.IsFalse(Game.I.hud.MenuOpen, "Esc schließt nur das Menü");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
            }
        }
    }
}
