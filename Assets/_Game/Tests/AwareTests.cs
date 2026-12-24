using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bekommen die Gegner mit, was um sie herum geschieht?</summary>
    [Category("Wache")]
    public sealed class AwareTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        static float Off(Enemy enemy, Vector3 point) => Vector3.Angle(enemy.Gaze, Flat(point - enemy.Head));

        void Place(float x, float z, Vector3 lookAt)
        {
            Stand(x, z, lookAt);
            Player.motor.enabled = true;
        }

        IEnumerator Walk(Vector2 move, float seconds, bool sneak = false)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                Player.motor.SetInput(move, false, sneak, false);
                yield return null;
            }
            Player.motor.SetInput(Vector2.zero, false, sneak, false);
        }

        [UnityTest]
        public IEnumerator In_Ruhe_schaut_niemand_lange_die_Wand_an()
        {
            Stand(0f, -40f, Vector3.back * 60f);
            var short_ = Mission.enemies.ToDictionary(e => e, _ => 0f);
            var turned = Mission.enemies.ToDictionary(e => e, e => new List<float>());
            float total = 0f;
            for (float end = Time.time + 14f; Time.time < end;)
            {
                yield return null;
                total += Time.deltaTime;
                foreach (var enemy in Mission.enemies)
                {
                    if (Sight.Reach(enemy.Head, enemy.Gaze, 8f) < 1.3f) short_[enemy] += Time.deltaTime;
                    turned[enemy].Add(Mathf.Atan2(enemy.Gaze.x, enemy.Gaze.z) * Mathf.Rad2Deg);
                }
            }
            float wall = short_.Values.Sum() / total / Mission.enemies.Length;
            int still = turned.Count(t => t.Value.All(y => Mathf.Abs(Mathf.DeltaAngle(y, t.Value[0])) < 25f));
            Debug.Log($"Wache: Blick an nahe Wand {wall * 100f:0} % der Zeit, starr {still} von {Mission.enemies.Length}, schlimmster {short_.Values.Max() / total * 100f:0} %");
            foreach (var (enemy, seconds) in short_) Debug.Log($"Wache: {enemy.name} Wand {seconds / total * 100f:0} %, {enemy.Mood}");
            Assert.Less(wall, 0.15f);
            Assert.LessOrEqual(still, 1);
            Assert.IsTrue(Mission.enemies.All(e => e.Mood == Mood.Ruhig), "ohne Anlass bleibt es ruhig");
        }

        [UnityTest]
        public IEnumerator Am_Landepunkt_hat_man_seine_Ruhe([Values("Haus", "Hotel", "Buero")] string where)
        {
            if (where != Game.HouseScene)
            {
                yield return SceneManager.LoadSceneAsync(where);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.4f);
            }
            Player.motor.enabled = true;
            for (float end = Time.time + 12f; Time.time < end;)
            {
                yield return null;
                var awake = Mission.enemies.FirstOrDefault(e => e.Mood != Mood.Ruhig);
                Assert.IsNull(awake, awake == null ? "" : $"{awake.name} bei {awake.transform.position}: {awake.Mood}, Spieler {Player.transform.position}, Abstand {Vector3.Distance(awake.Head, Look.cam.transform.position):0}, nach {12f - end + Time.time:0.0} s");
            }
        }

        [UnityTest]
        public IEnumerator Schritte_im_Ruecken_werden_gehoert_und_verfolgt_Schleichen_nicht()
        {
            Feel.enemyNoticeTime = 1000f;
            var enemy = Only("Wohnzimmer 1", -5f, 1.9f, 180f);
            var left = new Vector3(-8f, 1.6f, 6.2f);
            var right = new Vector3(0f, 1.6f, 6.2f);
            Place(-6f, 6.2f, right);
            yield return null;
            yield return Walk(Vector2.up, 1f, true);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood, "Schleichen hört er nicht");
            Place(-6f, 6.2f, right);
            float at = Time.time;
            yield return Walk(Vector2.up, 1f);
            Assert.Greater(Player.transform.position.x, -4f, "der Weg ist frei");
            yield return Until(() => Off(enemy, Look.cam.transform.position) < 30f, 1.5f, "dreht sich um");
            Debug.Log($"Wache: umgedreht nach {Time.time - at:0.0} s");
            Assert.AreEqual(Mood.Aufmerksam, enemy.Mood);
            Look.LookAt(left);
            yield return Walk(Vector2.up, 1f);
            yield return new WaitForSeconds(0.6f);
            Assert.Less(Off(enemy, Look.cam.transform.position), 35f, "folgt dem, der weiterläuft");
        }

        [UnityTest]
        public IEnumerator Wer_hinter_einem_Gegner_laeuft_wird_bemerkt_und_beschossen()
        {
            Feel.enemyDamage = 0f;
            for (int i = 0; i < 3; i++)
            {
                var enemy = Only("Wohnzimmer 1", -5f, 1.9f, 180f);
                Place(-6f, 6.2f, new Vector3(0f, 1.6f, 6.2f));
                float at = Time.time;
                float noticed = 0f;
                yield return Until(() =>
                {
                    Player.motor.SetInput(Time.time < at + 0.9f ? Vector2.up : Vector2.zero, false, false, false);
                    if (enemy.Mood == Mood.Kampf) noticed = Time.time - at;
                    return noticed > 0f;
                }, 3f, "bemerkt");
                Player.motor.SetInput(Vector2.zero, false, false, false);
                Assert.Greater(noticed, 0.4f, "aber nicht im selben Moment");
                yield return Until(() => enemy.ShotsFired > 0, 5f, "schießt");
                Debug.Log($"Wache: von hinten gekommen, bemerkt nach {noticed:0.0} s, Schuss nach {Time.time - at:0.0} s");
                yield return SceneManager.LoadSceneAsync(Scene);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.4f);
            }
        }

        [UnityTest]
        public IEnumerator Treffer_von_hinten_im_Gefecht_dreht_ihn_um()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 4.4f, 0f);
            Stand(-5.6f, 6.6f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf, 3f, "Gefecht");
            Stand(-5.6f, 1.4f, enemy.Head);
            Bone(enemy.dummy, "Brust").TakeHit(new HitInfo { Point = enemy.dummy.chest.position, Normal = Vector3.back, Direction = Vector3.forward, Damage = 5f, ImpactFactor = 1f });
            yield return Until(() => enemy.Sees && Off(enemy, Look.cam.transform.position) < 25f, 1.5f, "dreht sich zum Schützen");
        }

        [UnityTest]
        public IEnumerator Er_geht_nachsehen_oeffnet_die_Tuer_und_kehrt_zurueck()
        {
            var enemy = Only("Büro 1", 2.4f, 12.4f, 150f);
            Stand(0f, -40f, Vector3.back * 60f);
            yield return null;
            int open = Object.FindObjectsByType<Door>().Count(d => d.Open);
            var noise = new Vector3(2.6f, 1f, 8.5f);
            Mission.Noise(noise, 6f);
            if (enemy.Mood == Mood.Ruhig) enemy.Hear(noise, false);
            yield return Until(() => enemy.Searching, 5f, "macht sich auf");
            float nearest = 100f;
            yield return Until(() => { nearest = Mathf.Min(nearest, Flat(enemy.transform.position - noise).magnitude); return !enemy.Searching; }, 16f, "kommt an");
            Debug.Log($"Wache: nachgesehen bis auf {nearest:0.0} m, Türen geöffnet {Object.FindObjectsByType<Door>().Count(d => d.Open) - open}");
            Assert.Less(nearest, 3.2f);
            Assert.Greater(Object.FindObjectsByType<Door>().Count(d => d.Open), open, "Tür aufgemacht");
            yield return Until(() => enemy.Mood == Mood.Ruhig && Flat(enemy.transform.position - new Vector3(2.4f, 0f, 12.4f)).magnitude < 0.9f, 30f, "zurück auf dem Posten");
        }

        [UnityTest]
        public IEnumerator Gefallener_Kamerad_wird_entdeckt()
        {
            var enemy = Only("Wohnzimmer 1", -6f, 6.2f, 270f);
            Stand(0f, -40f, Vector3.back * 60f);
            var friend = Mission.enemies.First(e => e != enemy);
            friend.gameObject.SetActive(true);
            yield return null;
            friend.Post(new Vector3(-3f, 0f, 6.3f), 0f);
            friend.patrol = new Transform[0];
            enemy.enabled = false;
            // Die Physik muss den neuen Platz erst kennen, sonst fällt er am alten um.
            Physics.SyncTransforms();
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Fell(friend.dummy, Vector3.left); // in den Raum, sonst rutscht er manchmal in den Flur
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(Mood.Ruhig, enemy.Mood, "hat es nicht gesehen");
            enemy.enabled = true;
            enemy.Post(enemy.transform.position, 90f);
            float end = Time.time + 3f;
            while (enemy.Mood != Mood.Aufmerksam && Time.time < end) yield return null;
            var body = friend.dummy;
            string Seen(Vector3 at) => $"{at} {Vector3.Angle(enemy.Gaze, Vector3.ProjectOnPlane(at - enemy.Head, Vector3.up)):0}° frei {Sight.Clear(enemy.Head, at + Vector3.up * 0.22f)}";
            Assert.AreEqual(Mood.Aufmerksam, enemy.Mood, $"findet ihn und ist gewarnt. Brust {Seen(body.chest.position)}, Becken {Seen(body.pelvis.position)}, Kopf {Seen(body.head.position)}, Blick aus {enemy.Head} nach {enemy.Gaze}, gemeldet {Mission.Down.Contains(friend)}");
        }
    }
}
