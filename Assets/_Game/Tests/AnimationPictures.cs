using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bewegungen von Waffen, Händen und Figuren als Bildfolgen zum Ansehen.</summary>
    public abstract class MotionPictures : PictureFixture
    {
        protected void Equip(string primary, SpecialKind special = SpecialKind.Türschrotflinte, params string[] parts)
        {
            Arsenal.Loadout.primary = primary;
            Arsenal.Loadout.special = special;
            foreach (var (data, list) in new[] { (Arsenal.primaries.First(p => p.data.name == primary).data, (List<string>)null), (Arsenal.secondary.data, Arsenal.Loadout.secondaryParts) })
                foreach (var part in data.attachments.Where(a => parts.Contains(a.name))) Loadout.Choose(data, list ?? Arsenal.Loadout.PartsOf(data), part);
            Arsenal.Apply(Arsenal.Loadout);
            Weapon = Arsenal.primary;
        }

        /// <summary>Nimmt zu den angegebenen Sekunden ab jetzt je ein Bild auf.</summary>
        protected IEnumerator Film(params float[] moments)
        {
            float start = Time.time;
            foreach (float at in moments)
            {
                while (Time.time < start + at) yield return null;
                yield return Tile();
            }
        }

        protected static IEnumerator Empty(Weapon gun, int left = 0)
        {
            while (gun.Ammo > left)
            {
                gun.SetTrigger(true, true);
                yield return null;
                gun.SetTrigger(false, false);
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
        }

        protected IEnumerator Ready()
        {
            Stand(0f, 5f, new Vector3(-1.4f, 1.5f, 12f));
            yield return new WaitForSeconds(0.8f);
            while (Arsenal.Switching || Arsenal.Current.Gun is Weapon { Ready: false }) yield return null;
        }
    }

    [Category("Animationsbilder")]
    public sealed class ReloadPictures : MotionPictures
    {
        IEnumerator Reload(string name, Weapon gun)
        {
            float time = gun.Stats.reloadTime, charge = gun.data.chargeTime;
            yield return Empty(gun);
            gun.Reload();
            yield return Film(new[] { 0.1f, 0.24f, 0.45f, 0.62f, 0.74f, 0.88f }.Select(t => t * time).Concat(new[] { 0.12f, 0.3f, 0.48f, 0.62f, 0.85f }.Select(t => time + t * charge)).ToArray());
            yield return new WaitForSeconds(0.6f);
            yield return Empty(gun, gun.Ammo - 2);
            gun.Reload();
            yield return Film(new[] { 0.08f, 0.19f, 0.27f, 0.36f, 0.9f }.Select(t => t * time).ToArray());
            SaveSheet(name);
        }

        [UnityTest]
        public IEnumerator Gewehr() { Equip("Sturmgewehr"); yield return Ready(); yield return Reload("80_laden_gewehr", Weapon); }

        [UnityTest]
        public IEnumerator Maschinenpistole() { Equip("Maschinenpistole"); yield return Ready(); yield return Reload("81_laden_mp", Weapon); }

        [UnityTest]
        public IEnumerator Praezisionsgewehr() { Equip("Präzisionsgewehr"); yield return Ready(); yield return Reload("82_laden_dmr", Weapon); }

        [UnityTest]
        public IEnumerator Pistole()
        {
            Equip("Sturmgewehr");
            Arsenal.Select(1);
            yield return Ready();
            yield return Reload("83_laden_pistole", Arsenal.secondary);
        }
    }

    [Category("Animationsbilder2")]
    public sealed class ShellPictures : MotionPictures
    {
        [UnityTest]
        public IEnumerator Pumpflinte()
        {
            Equip("Schrotflinte");
            yield return Ready();
            yield return Tile();
            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
            yield return Film(0.03f, 0.22f, 0.32f, 0.42f);
            yield return Empty(Weapon, 0);
            Weapon.Reload();
            float shell = Weapon.data.shellTime;
            yield return Film(Weapon.ShellLift + 0.06f * shell, Weapon.ShellLift + 0.2f * shell, Weapon.ShellLift + 0.35f * shell, Weapon.ShellLift + 0.5f * shell, Weapon.ShellLift + 0.75f * shell, Weapon.ShellLift + 2.3f * shell, Weapon.ShellLift + 4.95f * shell,
                Weapon.ShellLift + 5.3f * shell, Weapon.ShellLift + 5.5f * shell);
            while (Weapon.Reloading) { if (Weapon.PumpProgress > 0.45f) { yield return Tile(); break; } yield return null; }
            while (Weapon.Reloading) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            // Rohr voll, Halter leer: noch einmal laden füllt ihn auf.
            Weapon.Reload();
            yield return Film(Weapon.ShellLift + 0.2f * shell, Weapon.ShellLift + 0.45f * shell, Weapon.ShellLift + 2.62f * shell);
            SaveSheet("84_laden_flinte");
        }

        [UnityTest]
        public IEnumerator Tuerflinte()
        {
            Equip("Sturmgewehr");
            Arsenal.Select(2);
            yield return Ready();
            var gun = Arsenal.shotgun;
            yield return Tile();
            yield return Empty(gun, 2);
            gun.Reload();
            float shell = gun.data.shellTime;
            yield return Film(Weapon.ShellLift + 0.2f * shell, Weapon.ShellLift + 0.5f * shell, Weapon.ShellLift + 1.2f * shell, Weapon.ShellLift + 2.6f * shell);
            while (gun.Reloading) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            SaveSheet("85_laden_tuerflinte");
        }

        [UnityTest]
        public IEnumerator Gekippt()
        {
            foreach (string gun in new[] { "Sturmgewehr", "Maschinenpistole", "Präzisionsgewehr", "Schrotflinte", "Pistole" })
            {
                Equip(gun == "Pistole" ? "Sturmgewehr" : gun, SpecialKind.Schild, "Laser");
                Arsenal.Select(gun == "Pistole" ? 1 : 0);
                yield return Ready();
                if (gun == "Sturmgewehr") yield return Tile();
                Arsenal.Current.SetCant(true);
                if (gun == "Sturmgewehr") yield return Film(0.06f, 0.13f);
                yield return new WaitForSeconds(0.6f);
                yield return Tile();
                Arsenal.Current.SetCant(false);
                yield return new WaitForSeconds(0.5f);
            }
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.8f);
            Arsenal.Current.SetCant(true);
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            Arsenal.Current.SetCant(false);
            SaveSheet("86_gekippt");
        }
    }

    [Category("Animationsbilder3")]
    public sealed class GearPictures : MotionPictures
    {
        [UnityTest]
        public IEnumerator Werfen()
        {
            Equip("Sturmgewehr");
            yield return Ready();
            var hand = Arsenal.grenades;
            foreach (var kind in new[] { GrenadeKind.Splitter, GrenadeKind.Blend })
            {
                hand.Refill(2, 2, 2);
                hand.Prepare(kind);
                yield return Film(0.06f, 0.12f, 0.17f, 0.22f, 0.4f);
                hand.Throw(kind);
                yield return null;
                yield return Film(0.03f, 0.07f, 0.13f, 0.2f, 0.27f);
                yield return new WaitForSeconds(0.8f);
            }
            SaveSheet("87_werfen");
        }

        [UnityTest]
        public IEnumerator Stossen()
        {
            Equip("Sturmgewehr", SpecialKind.Ramme);
            Arsenal.Select(2);
            yield return Ready();
            yield return Tile();
            Arsenal.Current.SetTrigger(false, true);
            yield return null;
            yield return Film(0.08f, 0.17f, 0.32f, 0.5f);
            Equip("Sturmgewehr", SpecialKind.Schild);
            yield return Ready();
            yield return Tile();
            Arsenal.Current.Bash();
            yield return null;
            yield return Film(0.04f, 0.12f, 0.3f);
            yield return new WaitForSeconds(0.5f);
            var pistol = Arsenal.Current.Gun;
            yield return Empty(pistol, pistol.Ammo - 3);
            pistol.Reload();
            yield return Film(0.12f, 0.35f, 0.7f, 1.2f);
            Equip("Sturmgewehr", SpecialKind.Sprengladung);
            yield return Ready();
            yield return Tile();
            SaveSheet("88_stossen");
        }

        [UnityTest]
        public IEnumerator Ziehen_Wand_und_Tuer()
        {
            Equip("Sturmgewehr");
            yield return Ready();
            Arsenal.Select(1);
            yield return Film(0.06f, 0.13f, 0.22f, 0.3f, 0.45f);
            Arsenal.Select(0);
            yield return Film(0.06f, 0.22f, 0.3f);
            var door = Object.FindObjectsByType<Door>().OrderBy(d => d.transform.position.x).First();
            var at = door.transform.parent.position;
            Stand(at.x, at.z - 0.95f, new Vector3(at.x + 0.3f, 1.1f, at.z));
            yield return new WaitForSeconds(1.2f);
            yield return Tile();
            Player.interaction.SetInput(false);
            Player.interaction.SetInput(true);
            yield return null;
            Player.interaction.SetInput(false);
            yield return Film(0.06f, 0.14f, 0.24f, 0.4f);
            yield return new WaitForSeconds(0.5f);
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten").transform.position;
            foreach (float away in new[] { 0.9f, 0.6f, 0.36f })
            {
                Stand(wall.x, wall.z - away, new Vector3(wall.x, 1.66f, wall.z));
                yield return new WaitForSeconds(0.9f);
                yield return Tile();
            }
            SaveSheet("89_ziehen_wand");
        }
    }

    [Category("Animationsbilder4")]
    public sealed class FigurePictures : MotionPictures
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Gegner()
        {
            Calm();
            var enemies = Mission.enemies.Where(e => e.isActiveAndEnabled).Take(4).ToArray();
            foreach (var other in Mission.enemies) other.enabled = false;
            var agents = enemies.Select(e => e.GetComponent<UnityEngine.AI.NavMeshAgent>()).ToArray();
            foreach (var agent in agents) agent.enabled = false;
            // Vor dem Haus nebeneinander: vorwärts, rückwärts, seitlich, auf der Stelle drehend
            var start = new Vector3(Player.transform.position.x, Player.transform.position.y - 0.05f, Player.transform.position.z);
            for (int i = 0; i < enemies.Length; i++) enemies[i].transform.SetPositionAndRotation(start + new Vector3(-2.4f + i * 1.6f, 0f, 3.6f), Quaternion.Euler(0f, 150f, 0f));
            Stand(start.x, start.z - 0.4f, start + new Vector3(0f, 0.9f, 3.6f), start.y);
            Arsenal.Current.gameObject.SetActive(false);
            var ways = new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.zero };
            for (int frame = 0; frame < 6; frame++)
            {
                for (float end = Time.time + 0.14f; Time.time < end;)
                {
                    for (int i = 0; i < enemies.Length; i++)
                    {
                        enemies[i].transform.position += enemies[i].transform.rotation * ways[i] * (1.6f * Time.deltaTime);
                        if (i == 3) enemies[i].transform.Rotate(0f, 110f * Time.deltaTime, 0f);
                    }
                    yield return null;
                }
                yield return Tile();
            }
            foreach (var enemy in enemies)
            {
                var body = enemy.GetComponent<EnemyBody>();
                body.Aiming = 1f;
                body.AimPoint = Look.cam.transform.position;
            }
            yield return new WaitForSeconds(0.8f);
            foreach (var enemy in enemies) enemy.GetComponent<EnemyBody>().Reload();
            yield return Film(0.15f, 0.35f, 0.6f, 0.85f, 1.05f, 1.4f);
            SaveSheet("90_gegner");
        }
    }
}
