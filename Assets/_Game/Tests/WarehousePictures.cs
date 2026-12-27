using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aus der Lagerhalle zum Ansehen.</summary>
    [Category("Lagerbilder")]
    public sealed class WarehousePictures : PictureFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.WarehouseScene;

        [UnityTest]
        public IEnumerator Aussen()
        {
            Calm();
            yield return Shot("l1_aussen", 1.5f, -13.5f, -1f, 3.4f, 0f);
            yield return Shot(null, 0f, -12f, -38f, 5f, 12f);
            yield return Shot(null, 0f, -8f, -40f, 2f, -40f);
            yield return Shot(null, 24f, -6f, 26f, 1f, 12f);
            yield return Shot(null, 21.2f, 4.6f, 21.8f, 1.2f, 20f);
            yield return Shot(null, 29f, -13f, 5f, 3f, 5f);
            yield return Shot(null, -23f, -3f, -21f, 2f, 20f);
            yield return Shot(null, 30f, 27f, 16f, 3f, 14f);
            yield return Shot(null, -9.2f, -3.4f, -9.2f, 1f, 6f);
            SaveSheet("l2_aussen");
            yield return Shot("l12_containerecken", 38.2f, 11.4f, 41f, 2.7f, 11.6f);
        }

        [UnityTest]
        public IEnumerator Halle()
        {
            Calm();
            yield return Shot("l3_halle", 0f, 1f, 1f, 2.6f, 20f);
            yield return Shot("l4_steg", 17f, 0.8f, -8f, -1.6f, 19f, Up);
            yield return Shot(null, -5.4f, 1.2f, -5.4f, 1.8f, 20f);
            yield return Shot(null, -14.8f, 1.6f, -14.8f, 2.2f, 20f);
            yield return Shot(null, 19f, 14f, 0f, 1.8f, 12f);
            yield return Shot(null, 6.4f, 1.8f, 15f, 1.6f, 14f);
            yield return Shot(null, -6f, 19.6f, 10f, 2f, 4f);
            yield return Shot(null, 3.6f, 21.6f, 11f, 1.2f, 23.8f);
            yield return Shot(null, 17.6f, 26f, 8f, 1.6f, 14f);
            yield return Shot(null, 2f, 11.5f, 4f, 1.1f, 15f);
            SaveSheet("l5_halle");
        }

        [UnityTest]
        public IEnumerator Raeume()
        {
            Calm();
            yield return Shot(null, -12.4f, 21.4f, -17f, 0.9f, 27f);
            yield return Shot(null, -19.2f, 22f, -13f, 1f, 27f);
            yield return Shot(null, -5f, 22.8f, -10f, 0.9f, 26.6f);
            yield return Shot(null, -11f, 25.2f, -5f, 0.9f, 23f);
            yield return Shot(null, -3.4f, 21.2f, -1.2f, 1f, 27f);
            yield return Shot(null, 2.8f, 26.8f, 1.2f, 1f, 18f);
            yield return Shot(null, -12.2f, 22.9f, -17.4f, 0.8f, 27f, Up);
            yield return Shot(null, -4.2f, 23f, -9f, 0.9f, 27f, Up);
            yield return Shot(null, -18f, 21.4f, 4f, 0.6f, 18f, Up);
            yield return Shot(null, 3f, 27f, -3f, 0.7f, 22f, Up);
            SaveSheet("l6_raeume");
            yield return Shot(null, -19.2f, 1f, -14f, 0f, 20f, Up);
            yield return Shot(null, -12f, 21.4f, 8f, -1.5f, 6f, Up);
            yield return Shot(null, 19.2f, 22f, 2f, -1f, 8f, Up);
            yield return Shot(null, 13.2f, 6.6f, 13.2f, 2.4f, 0f);
            SaveSheet("l7_oben");
        }

        [UnityTest]
        public IEnumerator Grundriss()
        {
            Calm();
            yield return Plan("l8_grundriss_unten", 14f, 15f, 0f);
        }

        [UnityTest]
        public IEnumerator Grundriss_oben()
        {
            Calm();
            yield return Plan("l9_grundriss_oben", 14f, 15f, Up);
        }

        [UnityTest]
        public IEnumerator Bombe()
        {
            Calm();
            var bomb = Object.FindAnyObjectByType<Bomb>();
            Arsenal.Loadout.difficulty = Difficulty.Fordernd;
            foreach (var spot in bomb.spots)
            {
                bomb.PlaceAt(spot);
                var stand = spot.position + spot.forward * 1.25f;
                yield return Shot(null, stand.x, stand.z, spot.position.x, spot.position.y + 0.15f - (spot.position.y > 2.5f ? Up : 0f), spot.position.z, spot.position.y > 2.5f ? Up : 0f);
            }
            SaveSheet("l10_bombenplaetze");
            bomb.PlaceAt(bomb.spots[0]);
            var near = bomb.spots[0].position + bomb.spots[0].forward * 0.75f;
            bomb.Defuse(Bomb.DefuseTime * 0.4f);
            yield return Shot("l11_bombe", near.x, near.z, bomb.spots[0].position.x, bomb.spots[0].position.y + 0.1f, bomb.spots[0].position.z);
        }

        [UnityTest]
        public IEnumerator Himmel()
        {
            Calm();
            foreach (var (time, weather) in new[] { (Daytime.Tag, Weather.Klar), (Daytime.Abend, Weather.Regen), (Daytime.Abend, Weather.Nebel), (Daytime.Nacht, Weather.Klar) })
            {
                Mission.sky.Apply(time, weather);
                yield return new WaitForSeconds(0.8f);
                yield return Shot(null, 3f, -13f, -1f, 3f, 0f);
                yield return Shot(null, 0f, 1f, 1f, 2.4f, 20f);
            }
            SaveSheet("l12_himmel");
            foreach (var weather in new[] { Weather.Regen })
            {
                Mission.sky.Apply(Daytime.Tag, weather);
                yield return new WaitForSeconds(1f);
                yield return Shot(null, 21f, 4.4f, 23f, 1.4f, 22f);
                yield return Shot(null, 17f, 14f, 30f, 1.5f, 13f);
                SaveSheet("l13_regen");
            }
        }

        [UnityTest]
        public IEnumerator Gefecht()
        {
            Feel.enemyDamage = 0f;
            Only("Halle Mitte", -1.8f, 10.3f, 200f);
            var target = new Vector3(-1.8f, 1.2f, 10.3f);
            Stand(-0.6f, 4.4f, target);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < 4; i++)
            {
                Look.LookAt(Mission.enemies.First(e => e.gameObject.activeSelf).Head + Vector3.right * 0.7f);
                Weapon.SetTrigger(true, true);
                yield return new WaitForSeconds(0.12f);
                yield return Capture(null);
                Weapon.SetTrigger(false, false);
                yield return new WaitForSeconds(0.8f);
            }
            SaveSheet("l14_gefecht");
        }
    }
}
