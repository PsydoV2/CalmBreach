using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    public abstract class InsertionFixture : PictureFixture
    {
        protected static Insertion Insertion => Mission.insertion;

        protected IEnumerator Arrive(string scene, Daytime time = Daytime.Abend, Weather weather = Weather.Klar)
        {
            LoadoutStore.Save(new Loadout { time = time, weather = weather });
            Mission.Arrive = true;
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
            Find();
        }
    }

    /// <summary>Anflug, Abseilen, Überspringen und der Neustart ohne Umweg.</summary>
    [Category("Einsatz")]
    public sealed class InsertionTests : InsertionFixture
    {
        [UnityTest]
        public IEnumerator Abseilen_setzt_vor_der_Tuer_ab_und_erst_dann_beginnt_der_Einsatz()
        {
            foreach (var scene in new[] { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.InstituteScene })
            {
                yield return Arrive(scene);
                Assert.IsTrue(Mission.Arriving && Mission.Quiet, scene);
                Assert.Greater(Player.transform.position.y, 9f);
                Assert.IsFalse(Arsenal.Current.gameObject.activeSelf, "Hände am Seil");
                float begun = Time.time, last = 100f;
                while (Mission.Arriving && Time.time < begun + 10f)
                {
                    Assert.LessOrEqual(Player.transform.position.y, last + 0.12f, "es geht nur abwärts");
                    last = Player.transform.position.y;
                    Assert.AreEqual(0f, Mission.Seconds);
                    yield return null;
                }
                Assert.That(Time.time - begun, Is.InRange(4f, 7f));
                Assert.AreEqual(0.05f, Player.transform.position.y, 0.05f);
                Assert.Greater(Look.cam.transform.forward.z, 0.95f, "Blick zur Tür");
                yield return new WaitForSeconds(0.7f);
                Assert.IsTrue(Arsenal.Current.Ready && Arsenal.Current.gameObject.activeSelf, "Waffe ist da");
                Assert.IsFalse(Mission.Quiet);
                Assert.Greater(Mission.Seconds, 0.3f);
                var from = Player.transform.position;
                for (float end = Time.time + 0.5f; Time.time < end;)
                {
                    Player.motor.SetInput(Vector2.up, false, false, false);
                    yield return null;
                }
                Assert.Greater(Vector3.Distance(from, Player.transform.position), 1f, "läuft wieder selbst");
                Player.motor.SetInput(Vector2.zero, false, false, false);
                yield return new WaitForSeconds(6.5f);
                Assert.IsFalse(Insertion.Flying, "Heli ist weg");
            }
        }

        [UnityTest]
        public IEnumerator Ueberspringen_geht_jederzeit_und_der_Neustart_fliegt_nicht()
        {
            foreach (float wait in new[] { 0.1f, 1.5f, 3.5f, 4.8f })
            {
                yield return Arrive(Game.HouseScene);
                yield return new WaitForSeconds(wait);
                Assert.IsTrue(Mission.Arriving);
                Insertion.Skip();
                Assert.IsFalse(Mission.Arriving);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(0f, Player.transform.position.y, 0.12f, "am Boden nach " + wait);
                Assert.IsTrue(Arsenal.Current.Ready);
            }
            Mission.Restart();
            yield return null;
            yield return null;
            Find();
            Assert.IsFalse(Mission.Arriving || Insertion.Flying, "Neustart ohne Heli");
            Assert.AreEqual(0f, Player.transform.position.y, 0.12f);
            Assert.IsFalse(Mission.Arrive);
        }

        [UnityTest]
        public IEnumerator Anflug_klingt_kraeftig_ohne_zu_uebersteuern()
        {
            // Vögel und Wind sollen die Messung nicht stören
            Feel.volumeAmbience = 0f;
            yield return Arrive(Game.HouseScene);
            yield return Record(14f);
            Stop("anflug");
            AssertClean("Anflug");
            float near = Loudness(2.5f, 5f), away = Loudness(13f, 14f);
            Debug.Log($"Umgebung Heli: nah {20f * Mathf.Log10(near):0.0} dB, Spitze {20f * Mathf.Log10(Peak()):0.0} dB, weg {20f * Mathf.Log10(away):0.0} dB");
            Assert.That(near, Is.InRange(0.03f, 0.3f));
            Assert.Less(away, near * 0.1f, "danach ist wieder Ruhe");
        }
    }

    [Category("Einsatzbilder")]
    public sealed class InsertionPictures : InsertionFixture
    {
        [UnityTest]
        public IEnumerator Bilder_vom_Haus()
        {
            yield return Arrive(Game.HouseScene);
            Look.LookAt(Insertion.target);
            foreach (float at in new[] { 0.4f, 1.4f, 2.6f, 3.75f, 4.5f, 5.3f })
            {
                yield return Moment(at);
                yield return Tile();
            }
            SaveSheet("40_anflug_haus");
            yield return new WaitForSeconds(0.6f);
            Look.LookAt(Insertion.heli.position + Vector3.up);
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Look.LookAt(Insertion.heli.position + Vector3.up);
            yield return new WaitForSeconds(1.2f);
            Look.LookAt(Insertion.heli.position + Vector3.up);
            yield return new WaitForSeconds(0.1f);
            yield return Tile();
            SaveSheet("41_abflug");
        }

        [UnityTest]
        public IEnumerator Bilder_vom_Hotel_bei_Nacht()
        {
            yield return Arrive(Game.HotelScene, Daytime.Nacht, Weather.Regen);
            Look.LookAt(Insertion.target);
            foreach (float at in new[] { 0.6f, 2.6f, 4.4f })
            {
                yield return Moment(at);
                yield return Tile();
            }
            Look.LookAt(Insertion.heli.position + Vector3.up * 0.8f);
            yield return null;
            yield return Tile();
            SaveSheet("42_anflug_hotel");
        }

        IEnumerator Moment(float at)
        {
            float begun = Insertion.Clock;
            while (Insertion.Active && Insertion.Clock < at) yield return null;
            Assert.LessOrEqual(begun, at);
        }
    }
}
