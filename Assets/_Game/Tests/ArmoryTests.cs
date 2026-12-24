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
    /// <summary>Weitere Primärwaffen, Helm und Weste, Speicherplätze.</summary>
    [Category("Kammer")]
    public sealed class ArmoryTests : RangeFixture
    {
        VisualElement Root => Game.I.hud.GetComponent<UIDocument>().rootVisualElement;

        IEnumerator Press(string name)
        {
            var button = Root.Q<Button>(name);
            Assert.IsNotNull(button, name);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            yield return null;
            yield return null;
        }

        void Take(string primary)
        {
            Arsenal.Loadout.primary = primary;
            Arsenal.Apply(Arsenal.Loadout);
        }

        [UnityTest]
        public IEnumerator Jede_Primaerwaffe_faellt_eine_Puppe_mit_hoechstens_drei_Treffern()
        {
            int index = 0;
            foreach (var gun in Arsenal.primaries)
            {
                Take(gun.data.name);
                // Es gibt mehr Waffen als Puppen, gefallene stehen dafür wieder auf.
                if (index == Groups[0].members.Length) Groups[0].ResetAll();
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(gun, Arsenal.Current);
                Weapon = gun;
                var dummy = Groups[0].members[index++ % Groups[0].members.Length];
                var player = Player.transform;
                Player.motor.enabled = false;
                player.position = dummy.transform.position + new Vector3(0f, 0.05f, -4f);
                Physics.SyncTransforms();
                yield return Aim();
                int shots = 0;
                while (dummy.Alive && shots < 4)
                {
                    yield return Shoot(dummy, "Brust");
                    yield return new WaitForSeconds(0.3f);
                    shots++;
                }
                Weapon.SetAim(false);
                Assert.That(shots, Is.InRange(1, 3), gun.label);
                if (gun.data.name == "Präzisionsgewehr" || gun.data.name == "Schrotflinte") Assert.AreEqual(1, shots);
            }
        }

        [UnityTest]
        public IEnumerator Westen_und_Helme_wirken()
        {
            var loadout = Arsenal.Loadout;
            var health = Player.health;
            float Hurt(Vest vest, Helmet helmet)
            {
                loadout.vest = vest;
                loadout.helmet = helmet;
                Arsenal.Apply(loadout);
                float before = health.Value;
                health.Hit(Player.transform.position + Vector3.forward, 10f);
                return before - health.Value;
            }
            Assert.AreEqual(0.1f, Hurt(Vest.Standard, Helmet.Nachtsicht), 0.001f);
            Assert.Greater(Hurt(Vest.Leicht, Helmet.Nachtsicht), 0.11f);
            float light = Arsenal.SpeedFactor;
            Assert.Less(Hurt(Vest.Schwer, Helmet.Nachtsicht), 0.07f);
            Assert.Less(Arsenal.SpeedFactor, light * 0.9f);
            Assert.Less(Hurt(Vest.Standard, Helmet.Visier), 0.09f);
            Assert.Less(loadout.Dazzle, 0.5f);

            Game.I.nightVision.Toggle();
            Assert.IsFalse(Game.I.nightVision.On, "Visierhelm hat keine Nachtsicht");
            Hurt(Vest.Standard, Helmet.Nachtsicht);
            Game.I.nightVision.Toggle();
            Assert.IsTrue(Game.I.nightVision.On);
            Hurt(Vest.Standard, Helmet.Gehörschutz);
            yield return null;
            Assert.IsFalse(Game.I.nightVision.On, "Helmwechsel nimmt das Gerät ab");
            Assert.IsTrue(Game.I.sound.KeenEars);
        }

        [UnityTest]
        public IEnumerator Speicherplaetze_sichern_benennen_und_laden()
        {
            Game.I.hud.LoadoutOpen = true;
            yield return null;
            yield return Press("waffe-Maschinenpistole");
            yield return Press("platz-Magazin");
            yield return Press("teil-Trommel 60");
            yield return Press("reiter-4");
            Assert.IsTrue(Arsenal.outfit.gameObject.activeSelf);
            yield return Press("platz-Helm");
            yield return Press("karte-Horchhelm");
            yield return Press("platz-Weste");
            yield return Press("karte-Leichte Weste");
            Assert.IsTrue(Arsenal.outfit.vests[0].activeSelf);
            yield return Press("reiter-5");
            Assert.IsFalse(Root.Q<Button>("laden-1").enabledSelf, "leerer Platz lässt sich nicht laden");
            yield return Press("sichern-1");
            Root.Q<TextField>("name-1").value = "Leise";

            Arsenal.Loadout.time = Daytime.Nacht;
            yield return Press("reiter-0");
            yield return Press("waffe-Präzisionsgewehr");
            yield return Press("reiter-4");
            yield return Press("karte-Schwere Weste");
            Assert.AreEqual(10, Arsenal.primary.Ammo);
            Assert.AreEqual("Maschinenpistole", LoadoutStore.Load().presets[1].gear.primary, "Speicherplatz bleibt unberührt");

            yield return Press("reiter-5");
            yield return Press("laden-1");
            yield return Press("fertig");
            var saved = LoadoutStore.Load();
            Assert.AreEqual("Leise", saved.presets[1].name);
            Assert.AreEqual("Maschinenpistole", saved.primary);
            Assert.AreEqual(Vest.Leicht, saved.vest);
            Assert.AreEqual(Helmet.Gehörschutz, saved.helmet);
            Assert.AreEqual(Daytime.Nacht, saved.time, "Laden ändert nur die Ausrüstung");
            Assert.AreEqual(60, Arsenal.primary.Ammo);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Arsenal.primary.Ready && Arsenal.primary.data.name == "Maschinenpistole");
            Assert.IsFalse(Arsenal.outfit.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Tippen_im_Namensfeld_schliesst_das_Menue_nicht()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
            }
            try
            {
                Player.enabled = true;
                yield return null;
                Game.I.hud.LoadoutOpen = true;
                yield return null;
                yield return Press("reiter-5");
                Root.Q<TextField>("name-0").Focus();
                yield return null;
                Assert.IsTrue(Game.I.hud.Typing);
                yield return Tap(Key.B);
                Assert.IsTrue(Game.I.hud.LoadoutOpen, "B gehört zum Namen");
                yield return Tap(Key.Escape);
                Assert.IsFalse(Game.I.hud.LoadoutOpen);
                Assert.IsFalse(Game.I.hud.Typing);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
            }
        }
    }
}
