using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Misst über eine halbe Minute, was alle gewarnten Gegner tun, während der Spieler an einer Stelle steht und schießt.</summary>
    public abstract class FirefightTests : MissionFixture
    {
        protected abstract string Map { get; }
        protected override string Scene => Game.HouseScene;
        protected override bool Reinforced => true;

        [UnityTest]
        public IEnumerator Gefecht([Values(Difficulty.Fordernd, Difficulty.Meisterlich)] Difficulty level)
        {
            string map = Map;
            LoadoutStore.Save(new Loadout { difficulty = level });
            string scene = map == "Hotel" ? Game.HotelScene : map == "Büro" ? Game.OfficeScene : map == "Lager" ? Game.WarehouseScene : map == "Institut" ? Game.InstituteScene : Game.HouseScene;
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene);
            yield return null;
            Find();
            Feel.enemyDamage = 0f;
            yield return new WaitForSeconds(0.6f);
            Mission.ThreatDice = 1f;
            foreach (var enemy in Mission.enemies) enemy.Nerve = 50f;
            // In der Nähe der meisten Gegner, auf dem Erdgeschoss, mit etwas Abstand zu jedem
            var middle = Mission.enemies.Where(e => e.transform.position.y < 1f).OrderByDescending(e => Mission.enemies.Count(o => Vector3.Distance(o.transform.position, e.transform.position) < 12f)).First().transform.position;
            var stand = middle;
            for (int i = 0; i < 200; i++)
            {
                var wish = middle + Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward * (3f + i * 0.03f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(wish, out var spot, 0.5f, -1) || Mission.enemies.Any(e => Vector3.Distance(e.transform.position, spot.position) < 3f)) continue;
                stand = spot.position;
                break;
            }
            Stand(stand.x, stand.z, stand + Vector3.up * 1.5f + Vector3.forward * 5f);
            float began = Time.time, nextShot = 0f, busy = 0f, open = 0f, covered = 0f, rushing = 0f, nearest = 100f, held = 0f, peeking = 0f;
            string closest = "";
            var fired = Mission.enemies.ToDictionary(e => e, e => e.ShotsFired);
            var last = Mission.enemies.ToDictionary(e => e, e => Vector3.Distance(e.transform.position, stand));
            HashSet<Enemy> alerted = new HashSet<Enemy>(), near = new HashSet<Enemy>();
            var sides = new Dictionary<int, HashSet<CoverSpot>> { [-1] = new HashSet<CoverSpot>(), [0] = new HashSet<CoverSpot>(), [1] = new HashSet<CoverSpot>() };
            while (Time.time < began + 24f)
            {
                yield return null;
                if (Time.time > nextShot)
                {
                    nextShot = Time.time + 1.2f;
                    Game.I.Noise(Look.cam.transform.position, 25f);
                }
                foreach (var enemy in Mission.enemies)
                {
                    float distance = Vector3.Distance(enemy.transform.position, stand), closing = (last[enemy] - distance) / Mathf.Max(0.001f, Time.deltaTime);
                    last[enemy] = distance;
                    if (enemy.Mood == Mood.Ruhig) continue;
                    alerted.Add(enemy);
                    busy += Time.deltaTime;
                    if (enemy.InCover) held += Time.deltaTime;
                    if (enemy.Peeking)
                    {
                        peeking += Time.deltaTime;
                        sides[enemy.Spot.Side].Add(enemy.Spot);
                    }
                    if (enemy.Mood == Mood.Kampf && distance < 18f) near.Add(enemy);
                    if (distance < nearest)
                    {
                        nearest = distance;
                        closest = $"{enemy.name}, {enemy.Mood}, umgeht {enemy.Advancing}, sucht {enemy.Searching}, Deckung {enemy.InCover}";
                    }
                    if (closing > 0.8f) rushing += Time.deltaTime;
                    if (Sight.Clear(enemy.dummy.chest.position + Vector3.up * 0.2f, Look.cam.transform.position)) open += Time.deltaTime;
                    else covered += Time.deltaTime;
                }
            }
            int shots = fired.Sum(f => f.Key.ShotsFired - f.Value), shooters = fired.Count(f => f.Key.ShotsFired > f.Value);
            Debug.Log($"Gefecht {map} {level}: {alerted.Count} gewarnt, {near.Count} beteiligt, {shooters} schossen, {shots} Schüsse; läuft auf ihn zu {rushing / busy * 100f:0} %, sichtbar {open / busy * 100f:0} %, in Deckung {held / busy * 100f:0} %, davon heraus {peeking / Mathf.Max(0.1f, held) * 100f:0} % (Plätze: {sides[-1].Count} links, {sides[1].Count} rechts, {sides[0].Count} darüber), nächster {nearest:0.0} m ({closest})");
            Assert.Greater(alerted.Count, 2);
            Assert.Greater(sides[-1].Count + sides[1].Count, 0, "lehnt sich jemand");
            Assert.Greater(shooters, near.Count / 3, "sie erwidern das Feuer");
            Assert.Less(rushing / busy, 0.15f, "kaum einer rennt auf ihn zu");
            Assert.Greater(nearest, 1.2f, "niemand läuft in ihn hinein");
        }
    }

    [Category("Gefecht")] public sealed class HouseFirefight : FirefightTests { protected override string Map => "Haus"; }
    [Category("Gefecht2")] public sealed class HotelFirefight : FirefightTests { protected override string Map => "Hotel"; }
    [Category("Gefecht3")] public sealed class OfficeFirefight : FirefightTests { protected override string Map => "Büro"; }
    [Category("Gefecht4")] public sealed class WarehouseFirefight : FirefightTests { protected override string Map => "Lager"; }
    [Category("Gefecht5")] public sealed class InstituteFirefight : FirefightTests { protected override string Map => "Institut"; }

    /// <summary>Ein einzelner Gegner im Schusswechsel.</summary>
    [Category("Deckung")]
    public sealed class CoverTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        static readonly Vector3 Spot = new Vector3(-5.6f, 0f, 6.6f);

        Enemy Begin(Difficulty level)
        {
            Feel.enemyDamage = 0f;
            Arsenal.Loadout.difficulty = level;
            var enemy = Only("Wohnzimmer 1", -5.6f, 1.2f, 0f);
            Stand(Spot.x, Spot.z, enemy.Head);
            return enemy;
        }

        [UnityTest]
        public IEnumerator Er_geht_in_Deckung_und_schiesst_von_dort([Values(Difficulty.Fordernd, Difficulty.Meisterlich)] Difficulty level)
        {
            var enemy = Begin(level);
            Game.I.Noise(Look.cam.transform.position, 25f);
            float began = Time.time;
            yield return Until(() => enemy.InCover, 8f, "findet Deckung");
            float reached = Time.time - began, hidden = 0f, seen = 0f, nearest = 100f;
            int peeks = 0, before = enemy.ShotsFired, fromCover = 0, last = enemy.ShotsFired;
            var ways = new HashSet<string>();
            bool was = false;
            float settled = 0f;
            for (float end = Time.time + 25f; Time.time < end;)
            {
                yield return null;
                if (enemy.ShotsFired > last && enemy.InCover) fromCover += enemy.ShotsFired - last;
                last = enemy.ShotsFired;
                nearest = Mathf.Min(nearest, Vector3.Distance(enemy.transform.position, Spot));
                if (enemy.Peeking && !was)
                {
                    peeks++;
                    ways.Add(enemy.Spot.Side < 0 ? "links" : enemy.Spot.Side > 0 ? "rechts" : enemy.Spot.Low ? "kniend" : "stehend");
                }
                was = enemy.Peeking;
                settled = enemy.InCover && !enemy.Peeking ? settled + Time.deltaTime : 0f;
                if (settled < 0.5f) continue;
                hidden += Time.deltaTime;
                if (Sight.Clear(enemy.Head, Look.cam.transform.position)) seen += Time.deltaTime;
            }
            Debug.Log($"Deckung {level}: nach {reached:0.0} s, {peeks}-mal heraus ({string.Join(", ", ways)}), {last - before} Schüsse, davon {fromCover} aus der Deckung, versteckt zu sehen {seen / Mathf.Max(0.1f, hidden) * 100f:0} %, nie näher als {nearest:0.0} m");
            Assert.Greater(peeks, 3);
            Assert.Greater(fromCover, 5);
            Assert.Less(seen / Mathf.Max(0.1f, hidden), 0.2f, "versteckt heißt versteckt");
            Assert.Greater(nearest, 2.5f, "rennt nicht auf ihn zu");
        }

        [UnityTest]
        public IEnumerator Eine_Granate_treibt_ihn_heraus()
        {
            var enemy = Begin(Difficulty.Meisterlich);
            Game.I.Noise(Look.cam.transform.position, 25f);
            yield return Until(() => enemy.InCover, 8f, "findet Deckung");
            var grenade = Object.Instantiate(Arsenal.grenades.fragPrefab, enemy.transform.position + enemy.transform.forward * 0.6f + Vector3.up * 0.7f, Quaternion.identity);
            grenade.damage = 0f;
            var old = enemy.Spot.Position;
            grenade.Launch(Vector3.down);
            float began = Time.time, ran = -1f, away = 0f, shown = 0f;
            while (grenade != null)
            {
                if (enemy.Fleeing && ran < 0f) ran = Time.time - began;
                away = Vector3.Distance(enemy.transform.position, old);
                if (enemy.Fleeing && Sight.Clear(enemy.Head, Look.cam.transform.position)) shown += Time.deltaTime;
                yield return null;
            }
            Debug.Log($"Granate: rennt nach {ran:0.0} s los, {away:0.0} m weit weg, dabei {shown:0.0} s zu sehen");
            Assert.Greater(ran, 0f, "rennt weg");
            Assert.Greater(away, 1.8f);
        }

        [UnityTest]
        public IEnumerator Umgangen_sucht_er_neue_Deckung()
        {
            var enemy = Begin(Difficulty.Meisterlich);
            Game.I.Noise(Look.cam.transform.position, 25f);
            yield return Until(() => enemy.InCover && !enemy.Peeking, 8f, "findet Deckung");
            var old = enemy.Spot;
            // Drei Meter hinter ihn, so dass er offen dasteht
            var back = -enemy.transform.forward;
            bool found = false;
            for (int i = 0; i < 48 && !found; i++)
            {
                var at = enemy.transform.position + Quaternion.Euler(0f, i % 12 * 30f, 0f) * back * (1.6f + i / 12 * 0.6f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var spot, 0.3f, -1) || !Sight.Clear(spot.position + Vector3.up * 1.6f, old.Position + Vector3.up * 0.9f)) continue;
                Stand(spot.position.x, spot.position.z, enemy.Head);
                found = true;
            }
            Assert.IsTrue(found, "Platz hinter ihm");
            Debug.Log($"Umgangen: Gegner {enemy.transform.position}, Spieler {Player.transform.position}");
            Game.I.Noise(Look.cam.transform.position, 25f);
            yield return Until(() => enemy.Spot != old, 6f, $"gibt den Platz auf, sieht ihn: {enemy.Sees}, heraus {enemy.Peeking}, wacht nach {enemy.Danger}, Blick {enemy.Gaze}, Kopf {enemy.Head}");
        }

        [UnityTest]
        public IEnumerator Auf_der_ruhigsten_Stufe_bleibt_alles_beim_Alten()
        {
            var enemy = Begin(Difficulty.Gelassen);
            Game.I.Noise(Look.cam.transform.position, 25f);
            for (float end = Time.time + 6f; Time.time < end;)
            {
                Assert.IsFalse(enemy.InCover || enemy.Fleeing);
                yield return null;
            }
        }
    }

    [Category("Deckungsbilder")]
    public sealed class CoverPictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Aus_der_Deckung()
        {
            Feel.enemyDamage = 0f;
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            Arsenal.Current.gameObject.SetActive(false);
            var views = new (string room, float x, float z, float yaw, float px, float pz)[]
            {
                ("Wohnzimmer 1", -5.6f, 1.2f, 0f, -5.6f, 6.2f), ("Wohnzimmer 1", -3.4f, 6.4f, 180f, -5.2f, 1.4f)
            };
            int taken = 0;
            foreach (var (room, x, z, yaw, px, pz) in views)
            {
                var enemy = Only(room, x, z, yaw);
                Stand(px, pz, enemy.Head);
                Game.I.Noise(Look.cam.transform.position, 25f);
                float since = 0f;
                bool done = false;
                int here = 0;
                for (float end = Time.time + 22f; Time.time < end && here < 4;)
                {
                    yield return null;
                    since = enemy.Peeking ? since + Time.deltaTime : 0f;
                    if (since <= 0f) done = false;
                    if (done || since < 0.4f || !Sight.Clear(enemy.Head, Look.cam.transform.position)) continue;
                    done = true;
                    Look.LookAt(enemy.Head + Vector3.down * 0.3f);
                    yield return null;
                    yield return Tile();
                    here++;
                    taken++;
                }
            }
            Debug.Log($"Deckungsbilder: {taken}");
            Assert.Greater(taken, 2);
            SaveSheet("gegner-deckung");
        }

        /// <summary>Seitlich herausgelehnt, aus der Nähe gesehen.</summary>
        [UnityTest]
        public IEnumerator Um_die_Ecke_gelehnt()
        {
            LoadoutStore.Save(new Loadout { difficulty = Difficulty.Meisterlich });
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Game.OfficeScene);
            yield return null;
            Find();
            Feel.enemyDamage = 0f;
            Mission.ThreatDice = 1f;
            foreach (var enemy in Mission.enemies) enemy.Nerve = 50f;
            Arsenal.Current.gameObject.SetActive(false);
            var ground = Mission.enemies.Where(e => e.transform.position.y < 1f).ToArray();
            var shown = new HashSet<CoverSpot>();
            foreach (var start in ground.Take(6))
            {
                var stand = start.transform.position;
                for (int i = 0; i < 120; i++)
                {
                    var wish = start.transform.position + Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward * (4f + i * 0.03f);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(wish, out var spot, 0.5f, -1)) continue;
                    stand = spot.position;
                    break;
                }
                Look.enabled = true;
                Stand(stand.x, stand.z, start.Head);
                float fire = 0f;
                for (float end = Time.time + 7f; Time.time < end && shown.Count < 8;)
                {
                    yield return null;
                    if (Time.time > fire)
                    {
                        fire = Time.time + 1.2f;
                        Game.I.Noise(Look.cam.transform.position, 25f);
                    }
                    var eye = Look.cam.transform.position;
                    var leaning = ground.FirstOrDefault(e => e.Alive && e.Peeking && e.Spot.Side != 0 && !shown.Contains(e.Spot) && Mathf.Abs(e.body.TiltNow) > 0.9f && Sight.Clear(e.Head, eye));
                    if (leaning == null) continue;
                    shown.Add(leaning.Spot);
                    var way = eye - leaning.Head;
                    Look.enabled = false;
                    Look.cam.transform.position = leaning.Head + way.normalized * Mathf.Min(way.magnitude, 3.2f);
                    Look.cam.transform.LookAt(leaning.Head + Vector3.down * 0.35f);
                    yield return Tile();
                    Look.enabled = true;
                }
            }
            Debug.Log($"Deckungsbilder: {shown.Count} gelehnt, {shown.Count(s => s.Side < 0)} links");
            Assert.Greater(shown.Count, 1);
            SaveSheet("gegner-lehnen");
        }
    }
}
