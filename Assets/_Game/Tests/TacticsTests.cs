using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Wie gefährlich Gegner je Stufe wirklich sind.</summary>
    [Category("Gegner")]
    public sealed class DangerTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        /// <summary>Der Spieler steht offen da und wehrt sich nicht. Gemessen wird vom ersten Bemerken bis zum Ende.</summary>
        [UnityTest]
        public IEnumerator So_lange_ueberlebt_man_offen_vor_einem_Gegner([Values(Difficulty.Gelassen, Difficulty.Fordernd, Difficulty.Meisterlich)] Difficulty level)
        {
            Arsenal.Loadout.difficulty = level;
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 0f);
            Stand(-5.6f, 6.4f, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf, 4f, "bemerkt ihn");
            const int lives = 5;
            float taken = 0f, began = Time.time, first = -1f, shown = 0f;
            Feel.healthDelay = 0f;
            Feel.healthTime = 1000f;
            // Leben zählen, ohne dass der Einsatz endet: Schaden je Treffer klein, aber gezählt.
            float hit = Mission.Damage * Arsenal.Loadout.Hurt;
            Feel.enemyDamage *= 0.01f;
            int hits = 0;
            Mission.health.Hurt += _ => { hits++; if (first < 0f) first = Time.time - began; };
            while (hits * hit < 100f * lives && Time.time < began + 45f)
            {
                enemy.Nerve = 50f;
                yield return null;
            }
            shown = (Time.time - began) * 100f / Mathf.Max(1f, hits * hit);
            Debug.Log($"Überleben {level}: {shown:0.0} s im Mittel, erster Treffer nach {first:0.0} s, {hits} Treffer von {enemy.ShotsFired} Schüssen, je {hit:0}");
            Assert.Greater(first, 0.35f, "eine Schrecksekunde bleibt immer");
            if (level == Difficulty.Gelassen) Assert.Greater(shown, 5f);
            if (level == Difficulty.Fordernd) Assert.That(shown, Is.InRange(2f, 5.5f));
            if (level == Difficulty.Meisterlich) Assert.That(shown, Is.InRange(0.9f, 3f));
            taken = shown;
            Assert.Greater(taken, 0f);
        }

        [UnityTest]
        public IEnumerator Wer_wieder_auftaucht_wird_schneller_beschossen()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 0f);
            var quickest = new float[2];
            foreach (var level in new[] { Difficulty.Gelassen, Difficulty.Meisterlich })
            {
                Arsenal.Loadout.difficulty = level;
                float best = 10f;
                for (int tries = 0; tries < 5; tries++)
                {
                    enemy.Post(new Vector3(-5.6f, 0f, 2.2f), 0f);
                    Stand(-5.6f, 6.4f, enemy.Head);
                    yield return Until(() => enemy.Mood == Mood.Kampf && enemy.Sees, 4f, "Gefecht");
                    Player.transform.position += Vector3.up * 20f;
                    Physics.SyncTransforms();
                    yield return new WaitForSeconds(1.4f);
                    int before = enemy.ShotsFired;
                    Stand(-5.6f, 6.4f, enemy.Head);
                    float back = Time.time;
                    yield return Until(() => enemy.ShotsFired > before, 6f, "schießt");
                    best = Mathf.Min(best, Time.time - back);
                }
                quickest[level == Difficulty.Gelassen ? 0 : 1] = best;
            }
            Debug.Log($"Wieder da, schnellster Schuss: Gelassen {quickest[0]:0.00} s, Meisterlich {quickest[1]:0.00} s");
            Assert.Greater(quickest[0], 0.7f);
            Assert.That(quickest[1], Is.InRange(0.15f, 0.6f));
        }
    }

    /// <summary>Wurf eines Gegners als Bildfolge.</summary>
    [Category("Gegnerbilder")]
    public sealed class TacticsPictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Wurf()
        {
            Calm();
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 0f);
            enemy.enabled = false;
            Arsenal.Current.gameObject.SetActive(false);
            Stand(-3.7f, 3.4f, new Vector3(-5.6f, 1.15f, 2.4f));
            enemy.body.Aiming = 1f;
            enemy.body.AimPoint = new Vector3(-5.6f, 1.5f, 8f);
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            int released = 0;
            enemy.body.Throw(() => released++);
            for (int i = 0; i < 7; i++)
            {
                yield return new WaitForSeconds(0.13f);
                yield return Tile();
            }
            SaveSheet("gegner-wurf");
            Assert.AreEqual(1, released);
        }
    }

    /// <summary>Umgehen, nachstoßen, Granaten.</summary>
    [Category("Gegner2")]
    public sealed class TacticsTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        /// <summary>Bringt den Gegner ins Gefecht und versteckt den Spieler dann nebenan.</summary>
        IEnumerator Hide(Enemy enemy, Vector3 seen, float x, float z)
        {
            Stand(seen.x, seen.z, enemy.Head);
            yield return Until(() => enemy.Mood == Mood.Kampf && enemy.Sees, 4f, "Gefecht");
            Stand(x, z, enemy.Head);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Versteckt_sich_der_Spieler_fliegt_eine_Granate()
        {
            Feel.enemyDamage = 0f;
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            foreach (var hostage in Mission.hostages) hostage.gameObject.transform.position += Vector3.up * 30f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 1.2f, 0f);
            bool thrown = false;
            int calls = 0;
            for (int tries = 0; tries < 6 && !thrown; tries++)
            {
                enemy.Post(new Vector3(-5.6f, 0f, 1.2f), 0f);
                yield return Hide(enemy, new Vector3(-5.6f, 0f, 6.6f), 6f, 12f);
                float end = Time.time + 5f;
                while (Time.time < end && !(thrown = Grenade.Hostile.Count > 0)) yield return null;
                calls = tries + 1;
            }
            Assert.IsTrue(thrown, "in sechs Anläufen keine Granate");
            var grenade = Grenade.Hostile[0];
            float left = Time.time;
            var landed = Vector3.zero;
            while (grenade != null)
            {
                landed = grenade.transform.position;
                yield return null;
            }
            Debug.Log($"Granate im {calls}. Anlauf, {Time.time - left:0.0} s in der Luft und am Boden, {Vector3.Distance(landed, new Vector3(-5.6f, 0f, 6.6f)):0.0} m neben dem Ziel");
            Assert.Less(Vector3.Distance(landed, new Vector3(-5.6f, 0f, 6.6f)), 3f);
            Assert.Greater(Time.time - left, 2f, "Zeit zum Weglaufen");
            Assert.IsTrue(enemy.Alive);
        }

        [UnityTest]
        public IEnumerator Ihre_Granate_verletzt_nur_den_Spieler_und_nicht_durch_feste_Waende()
        {
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            foreach (var other in Mission.enemies) other.enabled = false;
            var enemy = Only("Wohnzimmer 1", -5.6f, 5.2f, 0f);
            enemy.enabled = false;
            Stand(-5.6f, 6.6f, enemy.Head);
            yield return null;
            var grenade = Object.Instantiate(Arsenal.grenades.fragPrefab, new Vector3(-3.6f, 0.2f, 6f), Quaternion.identity);
            grenade.hostile = true;
            grenade.fuse = 0.1f;
            grenade.Launch(Vector3.zero);
            yield return new WaitForSeconds(0.25f);
            Debug.Log($"Granate in 2 m: Gesundheit {Mission.health.Value:0.00}");
            Assert.That(Mission.health.Value, Is.InRange(0.01f, 0.6f), "tut weh, tötet aus zwei Metern aber nicht");
            Assert.IsTrue(enemy.Alive);
            Assert.AreEqual(0, Grenade.Hostile.Count);
        }

        [UnityTest]
        public IEnumerator Einer_geht_herum_waehrend_andere_halten_auf_der_ruhigsten_keiner([Values(Difficulty.Gelassen, Difficulty.Meisterlich)] Difficulty level)
        {
            Feel.enemyDamage = 0f;
            Arsenal.Loadout.difficulty = level;
            var enemy = Only("Wohnzimmer 1", -5.6f, 1.2f, 0f);
            var second = Mission.enemies.First(e => e != enemy);
            second.gameObject.SetActive(true);
            yield return null;
            second.Post(new Vector3(-3.4f, 0f, 1.6f), 0f);
            second.patrol = new Transform[0];
            yield return Hide(enemy, new Vector3(-3.4f, 0f, 6.8f), -3f, 8.5f); // im Flur, hinter der Wand
            var both = new[] { enemy, second };
            int most = 0;
            float nearest = 100f, went = -1f, began = Time.time, fire = 0f, limit = level == Difficulty.Gelassen ? 15f : 60f;
            while (Time.time < began + limit && went < 0f)
            {
                if (Time.time > fire)
                {
                    fire = Time.time + 1.5f;
                    Game.I.Noise(Look.cam.transform.position, 25f);
                }
                most = Mathf.Max(most, both.Count(e => e.Advancing));
                nearest = Mathf.Min(nearest, both.Min(e => Vector3.Distance(e.transform.position, Player.transform.position)));
                if (most > 0 && level != Difficulty.Gelassen) went = Time.time - began;
                yield return null;
            }
            Debug.Log($"Umgehen {level}: nach {went:0.0} s, zugleich {most}, am nächsten {nearest:0.0} m");
            if (level == Difficulty.Gelassen) Assert.AreEqual(0, most);
            else Assert.AreEqual(1, most, "genau einer geht los");
        }
    }

    /// <summary>Auf höheren Stufen sind mehr Gegner da, und die Auswahl sagt es vorher.</summary>
    [Category("Gegner3")]
    public sealed class BackupTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        protected override bool Reinforced => true;

        [UnityTest]
        public IEnumerator Verstaerkung_steht_auf_freien_Plaetzen([Values("Haus", "Hotel", "Büro", "Lager", "Institut")] string map, [Values(Difficulty.Gelassen, Difficulty.Meisterlich)] Difficulty level)
        {
            LoadoutStore.Save(new Loadout { difficulty = level });
            string scene = map == "Hotel" ? Game.HotelScene : map == "Büro" ? Game.OfficeScene : map == "Lager" ? Game.WarehouseScene : map == "Institut" ? Game.InstituteScene : Game.HouseScene;
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene);
            yield return null;
            Find();
            Feel.enemyDamage = 0f;
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(level, Mission.Level);
            Debug.Log($"{map} {level}: {Mission.enemies.Length} Gegner, Karte hat {Mission.info.enemies}");
            Assert.AreEqual(Mission.info.EnemiesAt(level), Mission.enemies.Length, "so viele, wie die Auswahl ankündigt");
            Assert.AreEqual(Mission.enemies.Length, Mission.EnemiesLeft);
            foreach (var enemy in Mission.enemies)
            {
                Assert.IsTrue(enemy.agent.isOnNavMesh, enemy.name);
                Assert.IsTrue(enemy.Alive && enemy.isActiveAndEnabled);
                if (!enemy.name.Contains("Verstärkung")) continue;
                Assert.Greater(Vector3.Distance(enemy.transform.position, Mission.Exit), 8f);
                foreach (var other in Mission.enemies)
                    if (other != enemy) Assert.Greater(Vector3.Distance(other.transform.position, enemy.transform.position), 0.9f, $"{enemy.name} und {other.name}");
            }
            // Auch die Neuen fallen, lassen die Waffe los und zählen.
            var last = Mission.enemies[Mission.enemies.Length - 1];
            Fell(last.dummy);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(last.Alive);
            Assert.AreEqual(Mission.enemies.Length - 1, Mission.EnemiesLeft);
        }
    }
}
