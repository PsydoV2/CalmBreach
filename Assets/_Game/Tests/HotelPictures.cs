using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aus dem Hotel zum Ansehen.</summary>
    [Category("Hotelbilder")]
    public sealed class HotelPictures : PictureFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.HotelScene;

        [UnityTest]
        public IEnumerator Unten()
        {
            Calm();
            yield return Shot("k1_aussen", 1.5f, -12.6f, -0.5f, 2.6f, 0f);
            yield return Shot(null, 0f, 0.5f, 0f, 1.3f, 7f);
            yield return Shot(null, -3.6f, 6.8f, 3f, 1f, 1f);
            yield return Shot(null, -5.5f, 6.9f, -13f, 1f, 1.5f);
            yield return Shot(null, 5.5f, 5f, 14f, 1f, 3.4f);
            yield return Shot(null, 14.3f, 0.6f, 7f, 1f, 5f);
            yield return Shot(null, -14.6f, 8.2f, 6f, 1.3f, 8.2f);
            SaveSheet("k2_unten");
            yield return Shot(null, -8.4f, 9.6f, -13.5f, 1f, 13.5f);
            yield return Shot(null, -8.5f, 14.7f, -13.8f, 0.9f, 17f);
            yield return Shot(null, -7.5f, 9.7f, -4f, 1f, 16f);
            yield return Shot(null, 0f, 9.5f, 0f, 2f, 15f);
            yield return Shot(null, 8.2f, 9.6f, 4f, 0.9f, 13f);
            yield return Shot(null, 8.2f, 14f, 3.6f, 0.9f, 17.3f);
            yield return Shot(null, 11.6f, 14.2f, 9f, 0.7f, 17f);
            yield return Shot(null, 12.4f, 9.6f, 13.9f, 1.5f, 16f);
            SaveSheet("k3_unten");
            yield return Plan("k4_grundriss_unten", 9f, 9.6f, 0f);
        }

        [UnityTest]
        public IEnumerator Oben()
        {
            Calm();
            yield return Shot(null, 0f, 9.4f, 0f, 0.4f, 15f, Up);
            yield return Shot(null, 1.9f, 17.2f, -1f, 0.3f, 11f, Up);
            yield return Shot(null, 14.5f, 8.2f, -6f, 1.3f, 8.2f, Up);
            yield return Shot(null, -12f, 6.9f, -12.5f, 0.8f, 1f, Up);
            yield return Shot(null, 0f, 6.9f, 1f, 0.8f, 1f, Up);
            yield return Shot(null, 6.6f, 0.6f, 5f, 0.9f, 6.6f, Up);
            yield return Shot(null, -10.9f, 9.6f, -12f, 0.8f, 16f, Up);
            yield return Shot(null, -14.4f, 17.3f, -9f, 0.8f, 12f, Up);
            SaveSheet("k5_oben");
            yield return Shot(null, -6.4f, 9.6f, -5f, 0.8f, 16f, Up);
            yield return Shot(null, 7.4f, 9.6f, 4.8f, 0.9f, 16f, Up);
            yield return Shot(null, 11.7f, 17.3f, 9f, 0.9f, 14.3f, Up);
            yield return Shot(null, 12.4f, 10f, 14.3f, 0f, 15f, Up);
            SaveSheet("k6_oben");
            yield return Plan("k7_grundriss_oben", 9f, 9.6f, Up);
        }

        [UnityTest]
        public IEnumerator Gepanzert()
        {
            Calm();
            var enemy = Only("Salon 1", 9.8f, 4.9f, 250f);
            yield return Shot(null, 8f, 5.6f, 9.8f, 1.2f, 4.9f);
            enemy.Post(new Vector3(9.8f, 0f, 4.9f), 70f);
            yield return Shot(null, 8f, 5.6f, 9.8f, 1.2f, 4.9f);
            SaveSheet("k8_gepanzert");
        }
    }

    [Category("Hotelbilder")]
    public sealed class MissionPictures : PictureFixture
    {
        [UnityTest]
        public IEnumerator Tafel_und_Auswahl()
        {
            yield return Shot("k9_start", 0f, -1f, -1.2f, 1.4f, 5f);
            var board = Object.FindAnyObjectByType<MissionBoard>().transform;
            var front = board.position + board.forward * 2.2f;
            yield return Shot("k10_tafel", front.x, front.z, board.position.x, 1.35f, board.position.z);
            Game.I.hud.MissionsOpen = true;
            yield return Capture("k11_auswahl");
            Game.I.hud.MissionsOpen = false;
            Arsenal.Loadout.mission = Game.HotelScene;
            Arsenal.Loadout.time = Daytime.Nacht;
            Arsenal.Loadout.weather = Weather.Regen;
            Game.I.hud.MissionsOpen = true;
            yield return Capture("k12_nacht");
        }
    }
}
