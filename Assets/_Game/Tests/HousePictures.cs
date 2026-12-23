using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aus dem Einsatzhaus zum Ansehen.</summary>
    [Category("Haus")]
    public sealed class HousePictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        void Stand(float x, float z, float toX, float toY, float toZ)
        {
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(x, 0.05f, z);
            Physics.SyncTransforms();
            Look.LookAt(new Vector3(toX, toY, toZ));
        }

        IEnumerator Shot(string name, float x, float z, float toX, float toY, float toZ)
        {
            Stand(x, z, toX, toY, toZ);
            yield return new WaitForSeconds(0.12f);
            Look.LookAt(new Vector3(toX, toY, toZ));
            yield return null;
            if (name == null) yield return Tile();
            else yield return Capture(name);
        }

        static void Calm()
        {
            Game.I.feel.enemyDamage = 0f;
            Game.I.feel.enemyNoticeTime = 1000f;
        }

        [UnityTest]
        public IEnumerator Zimmer()
        {
            Calm();
            yield return Shot("h1_aussen", 1.2f, -9.4f, 0f, 2.2f, 0f);
            yield return Shot(null, 0f, 0.5f, 0f, 1.3f, 7f);
            yield return Shot(null, -2f, 1.2f, -6f, 1.1f, 6f);
            yield return Shot(null, -7.5f, 1.4f, -3f, 1.1f, 6f);
            yield return Shot(null, 2f, 3.6f, 6.5f, 1f, 0.8f);
            yield return Shot(null, 7.6f, 1.2f, 3f, 1f, 3.4f);
            yield return Shot(null, 2.1f, 4.4f, 6.5f, 0.9f, 6.8f);
            SaveSheet("h2_zimmer");
            yield return Shot(null, -7.6f, 8.5f, 6f, 1.3f, 8.5f);
            yield return Shot(null, -3f, 9.8f, -6.4f, 0.9f, 13f);
            yield return Shot(null, -7.4f, 10.2f, -3f, 1f, 13.4f);
            yield return Shot(null, -0.7f, 9.8f, -0.9f, 0.9f, 13.6f);
            yield return Shot(null, 1.4f, 10.6f, 6f, 1f, 13f);
            yield return Shot(null, 7.4f, 9.9f, 3.4f, 1f, 13f);
            SaveSheet("h3_zimmer");

            // Grundriss: Kamera von oben, Dach und Decke liegen vor der nahen Schnittebene
            Look.enabled = false;
            Arsenal.Current.gameObject.SetActive(false);
            var cam = Look.cam;
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.nearClipPlane = 30f - 2.3f;
            cam.farClipPlane = 40f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 30f, 7f), Quaternion.Euler(90f, 0f, 0f));
            yield return Capture("h4_grundriss");
        }

        [UnityTest]
        public IEnumerator Einsatz()
        {
            Calm();
            var living = Game.I.mission.enemies.First(e => e.name == "Gegner Wohnzimmer 1");
            living.Post(new Vector3(-5.6f, 0f, 6.2f), 160f);
            yield return Shot(null, -4.9f, 4.95f, -5.6f, 1.2f, 6.2f);
            Game.I.feel.enemyNoticeTime = 0.35f;
            yield return new WaitForSeconds(0.9f);
            Look.LookAt(living.dummy.chest.position);
            yield return null;
            yield return Tile();
            float end = Time.time + 6f;
            while (!living.gun.flash.activeSelf && Time.time < end) yield return null;
            Game.I.feel.enemyDamage = 11f;
            Player.health.Hit(living.transform.position, 30f);
            yield return null;
            yield return Tile();
            living.body.Hiding = true;
            living.enabled = false;
            yield return new WaitForSeconds(0.6f);
            yield return Shot(null, -4.9f, 4.95f, living.transform.position.x, 0.7f, living.transform.position.z);
            living.body.Hiding = false;
            living.body.Kneeling = true;
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            Game.I.feel.enemyDamage = 0f;
            Game.I.clock.ToggleFocus();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(null, -2.2f, 3f, -5f, 1.1f, 6.2f);
            SaveSheet("h5_gegner");
            yield return Capture("h6_fokus");
            Game.I.clock.EndFocus();
            yield return new WaitForSecondsRealtime(0.6f);

            Game.I.feel.enemyNoticeTime = 1000f;
            foreach (var enemy in Game.I.mission.enemies) enemy.gameObject.SetActive(false);
            var hostage = Game.I.mission.hostages[0];
            yield return Shot(null, -4.9f, 11.95f, -4.7f, 0.7f, 13.2f);
            float hold = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < hold) { Player.interaction.SetInput(true); yield return null; }
            yield return Tile();
            hostage.Untie(3f);
            yield return new WaitForSeconds(0.45f);
            yield return Tile();
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            Player.interaction.SetInput(false);
            yield return Shot(null, 5.8f, 13f, 7f, 0.8f, 12.7f);
            Stand(0f, -1.15f, 0f, 1.4f, 0f);
            yield return new WaitForSeconds(0.1f);
            while (!Player.interaction.leg.gameObject.activeSelf) { Player.interaction.SetInput(true); yield return null; }
            yield return new WaitForSeconds(0.12f);
            yield return Tile();
            Player.interaction.SetInput(false);
            SaveSheet("h7_geisel");
        }

        [UnityTest]
        public IEnumerator Auswertung()
        {
            foreach (var enemy in Game.I.mission.enemies)
                Bone(enemy.dummy, "Kopf").TakeHit(new HitInfo { Point = enemy.Head, Normal = Vector3.back, Direction = Vector3.forward, Damage = 1000f, ImpactFactor = 1f });
            foreach (var hostage in Game.I.mission.hostages) hostage.Untie(5f);
            Stand(-2f, 1.2f, -6f, 1.1f, 6f);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Capture("h8_auswertung");
        }
    }
}
