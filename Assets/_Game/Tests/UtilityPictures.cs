using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Hält die Taste der Türkamera, auch während ein Bild entsteht.</summary>
    sealed class PeekKey : MonoBehaviour
    {
        public DoorCamera Device;
        public bool Held;

        void Update() => Device.Drive(Held, Vector2.zero);

        public static PeekKey On(DoorCamera device)
        {
            var key = device.gameObject.AddComponent<PeekKey>();
            key.Device = device;
            return key;
        }
    }

    /// <summary>Bilder der Pumpflinte, des Rauchs, der Sprengladung und der Türkamera zum Ansehen.</summary>
    [Category("Geraet2bilder")]
    public sealed class UtilityPictures : PictureFixture
    {
        static Door LeftDoor => Object.FindObjectsByType<Door>().OrderBy(d => d.transform.position.x).First();

        void Equip(string primary, SpecialKind special = SpecialKind.Türschrotflinte, params string[] parts)
        {
            Arsenal.Loadout.primary = primary;
            Arsenal.Loadout.special = special;
            var data = Arsenal.primaries.First(p => p.data.name == primary).data;
            foreach (var part in data.attachments.Where(a => parts.Contains(a.name))) Loadout.Choose(data, Arsenal.Loadout.PartsOf(data), part);
            Arsenal.Apply(Arsenal.Loadout);
            Weapon = Arsenal.primary;
        }

        IEnumerator Shell()
        {
            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
        }

        [UnityTest]
        public IEnumerator Pumpflinte()
        {
            Equip("Schrotflinte");
            Stand(0f, 5f, new Vector3(-1.4f, 1.3f, 12f));
            yield return new WaitForSeconds(0.7f);
            yield return Tile();
            yield return Shell();
            yield return new WaitForSeconds(0.05f);
            yield return Tile();
            yield return new WaitForSeconds(0.22f);
            yield return Tile();
            yield return new WaitForSeconds(0.7f);
            yield return Shell();
            yield return new WaitForSeconds(0.9f);
            Weapon.Reload();
            yield return new WaitForSeconds(0.34f);
            yield return Tile();
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            yield return new WaitForSeconds(3f);
            Weapon.SetAim(true);
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            Weapon.SetAim(false);
            Equip("Schrotflinte", SpecialKind.Türschrotflinte, "Rotpunkt", "Schalldämpfer", "Senkrechter Griff", "Rohr 9", "Lampe");
            yield return new WaitForSeconds(0.7f);
            Weapon.SetAim(true);
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            Weapon.SetAim(false);
            yield return new WaitForSeconds(0.5f);
            SaveSheet("60_pumpflinte");
        }

        [UnityTest]
        public IEnumerator Menue()
        {
            Equip("Schrotflinte", SpecialKind.Sprengladung, "Holovisier", "Choke", "Rohr 9", "Laser");
            Arsenal.Loadout.grenades = GrenadeKit.Rauch;
            Arsenal.Apply(Arsenal.Loadout);
            Game.I.hud.LoadoutOpen = true;
            yield return Capture("61_menue_flinte");
            foreach (int tab in new[] { 2, 3 })
            {
                var button = Game.I.hud.GetComponent<UIDocument>().rootVisualElement.Q<Button>("reiter-" + tab);
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
                yield return Capture(tab == 2 ? "62_menue_granaten" : "63_menue_spezial");
            }
            Game.I.hud.LoadoutOpen = false;
            Game.I.hud.PauseOpen = true;
            yield return Capture("64_tasten");
        }

        [UnityTest]
        public IEnumerator Rauch()
        {
            Arsenal.Loadout.grenades = GrenadeKit.Vielseitig;
            Arsenal.Apply(Arsenal.Loadout);
            Stand(-2.4f, 3.5f, new Vector3(-2.4f, 1.2f, 12f));
            yield return new WaitForSeconds(0.5f);
            Arsenal.grenades.Prepare(GrenadeKind.Rauch);
            yield return new WaitForSeconds(0.45f);
            yield return Tile();
            Arsenal.grenades.Throw(GrenadeKind.Rauch);
            float end = Time.time + 6f;
            while (SmokeCloud.All.Count == 0 && Time.time < end) yield return null;
            foreach (float wait in new[] { 0.6f, 1.4f, 3f, 3f })
            {
                yield return new WaitForSeconds(wait);
                yield return Tile();
            }
            var can = SmokeCloud.All[0].transform.position;
            Stand(can.x, can.z - 0.6f, can + new Vector3(0.4f, 1.2f, 4f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Game.I.nightVision.Toggle();
            yield return new WaitForSeconds(0.9f);
            yield return Tile();
            Game.I.nightVision.Toggle();
            Stand(-2.4f, 3.5f, new Vector3(-2.4f, 1.2f, 12f));
            yield return new WaitForSeconds(4.4f);
            yield return Tile();
            SaveSheet("65_rauch");
        }

        [UnityTest]
        public IEnumerator Sprengladung()
        {
            Equip("Sturmgewehr", SpecialKind.Sprengladung);
            Arsenal.Select(2);
            var charge = Arsenal.charge;
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
            var behind = Groups.SelectMany(g => g.members).First(m => m.transform.position.z > wall.transform.position.z && Mathf.Abs(m.transform.position.x - wall.transform.position.x) < 2.6f);
            float x = Mathf.Clamp(behind.transform.position.x, wall.transform.position.x - 2f, wall.transform.position.x + 2f), z = wall.transform.position.z;
            Stand(x, z - 1.2f, new Vector3(x, 1.3f, z));
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            float end = Time.time + 0.5f;
            while (Time.time < end) { charge.SetTrigger(true, false); yield return null; }
            yield return Tile();
            end = Time.time + 2f;
            while (charge.Placed == null && Time.time < end) { charge.SetTrigger(true, false); yield return null; }
            charge.SetTrigger(false, false);
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            Stand(x, z - 3.6f, new Vector3(x, 1.2f, z));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            charge.SetTrigger(true, true);
            yield return null;
            charge.SetTrigger(false, false);
            while (Object.FindAnyObjectByType<PlacedCharge>() != null) yield return null;
            yield return new WaitForSeconds(0.05f);
            yield return Tile();
            yield return new WaitForSeconds(0.35f);
            yield return Tile();
            yield return new WaitForSeconds(1.2f);
            yield return Tile();
            Stand(x, z - 1.9f, new Vector3(behind.transform.position.x, 0.4f, behind.transform.position.z));
            yield return new WaitForSeconds(0.1f);
            yield return Tile();
            // Aufstehen
            while (behind.Floored) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            SaveSheet("66_sprengladung");

            var door = LeftDoor;
            var at = door.transform.parent.position;
            Stand(at.x, at.z - 1.2f, new Vector3(at.x, 1.2f, at.z));
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            end = Time.time + 2f;
            while (charge.Placed == null && Time.time < end) { charge.SetTrigger(true, false); yield return null; }
            charge.SetTrigger(false, false);
            Stand(at.x, at.z - 3f, new Vector3(at.x, 1.2f, at.z));
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            charge.Placed.Ignite(0.01f);
            yield return new WaitForSeconds(0.12f);
            yield return Tile();
            yield return new WaitForSeconds(1.5f);
            yield return Tile();
            SaveSheet("67_tuersprengung");
        }

        [UnityTest]
        public IEnumerator Tuerkamera()
        {
            var peek = Player.interaction.doorCamera;
            var at = LeftDoor.transform.parent.position;
            Stand(at.x, at.z - 1.2f, new Vector3(at.x, 1.2f, at.z));
            Player.interaction.SetInput(false);
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            PeekKey.On(peek).Held = true;
            foreach (float wait in new[] { 0.25f, 0.12f, 0.12f, 0.15f, 0.2f, 1f })
            {
                yield return new WaitForSeconds(wait);
                yield return Tile();
            }
            SaveSheet("68_tuerkamera");
        }
    }

    /// <summary>Türkamera und Loch im Haus, am Abend, in der Nacht und mit Nachtsicht.</summary>
    [Category("Geraet2bilder")]
    public sealed class UtilityHousePictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Haus()
        {
            Calm();
            var key = PeekKey.On(Player.interaction.doorCamera);
            var frame = DoorNear(0f, 0f).transform.parent;
            var inward = Mathf.Sign(Vector3.Dot(frame.forward, Vector3.forward)) * frame.forward;
            var from = frame.position - inward * 1.2f;
            IEnumerator Peek()
            {
                key.Held = true;
                yield return new WaitForSeconds(1.8f);
                yield return Tile();
                key.Held = false;
                yield return new WaitForSeconds(1.5f);
            }
            Stand(from.x, from.z, frame.position + Vector3.up * 1.1f, frame.position.y);
            Player.interaction.SetInput(false);
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            yield return Peek();
            Mission.sky.Apply(Daytime.Nacht, Weather.Klar);
            yield return new WaitForSeconds(0.3f);
            yield return Tile();
            yield return Peek();
            Game.I.nightVision.Toggle();
            yield return new WaitForSeconds(0.9f);
            yield return Peek();
            Game.I.nightVision.Toggle();
            yield return new WaitForSeconds(0.9f);
            Object.Instantiate(Arsenal.grenades.smokePrefab.cloud, new Vector3(-5.6f, 0.1f, 4.6f), Quaternion.identity).Begin(null);
            Mission.sky.Apply(Daytime.Abend, Weather.Klar);
            Stand(-2.4f, 6.6f, new Vector3(-6f, 1.2f, 3.5f));
            yield return new WaitForSeconds(5f);
            yield return Tile();
            SaveSheet("69_haus");
        }
    }
}
