using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Hotel")]
    public sealed class HotelTests : MissionFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.HotelScene;

        [UnityTest]
        public IEnumerator Hotel_ist_vollstaendig_und_ueberall_erreichbar()
        {
            Assert.AreEqual(24, Mission.enemies.Length);
            Assert.AreEqual(4, Mission.hostages.Length);
            Assert.AreEqual(8, Mission.hostageSpots.Length);
            Assert.Greater(Mission.enemies.Count(e => e.transform.position.y > 2.5f), 8, "beide Etagen besetzt");
            Assert.AreEqual(4, Mission.hostages.Select(h => Mission.hostageSpots.Single(s => Vector3.Distance(s.position, h.transform.position) < 0.1f)).Distinct().Count(), "jede Geisel hat ihr eigenes Versteck");
            AllReachable();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Spieler_steigt_beide_Treppen_ohne_zu_haken()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            // Die Geiseln stehen sonst zufällig im Weg.
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
            yield return WalkTo(new Vector3(0f, Up, 16.5f));
            yield return WalkTo(new Vector3(-0.9f, Up, 8.2f));
            // Vom Osten aus ist die Hintertreppe der kürzere Weg.
            yield return WalkTo(new Vector3(13f, Up, 10.2f));
            yield return WalkTo(new Vector3(13f, 0f, 10.4f));
            yield return WalkTo(new Vector3(4f, 0f, 8.2f));
        }

        [UnityTest]
        public IEnumerator Treppab_bleibt_man_am_Boden()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Player.motor.enabled = false;
            Player.transform.position = new Vector3(0f, Up + 0.05f, 15.6f);
            Physics.SyncTransforms();
            Player.motor.enabled = true;
            var body = Player.motor.GetComponent<CharacterController>();
            yield return new WaitForSeconds(0.4f);
            int airborne = 0, frames = 0;
            float end = Time.time + 6f;
            while (Player.transform.position.z > 10.4f && Time.time < end)
            {
                Look.LookAt(Look.cam.transform.position + Vector3.back);
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
                frames++;
                if (!body.isGrounded) airborne++;
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Assert.Less(Player.transform.position.y, 0.2f, "unten angekommen");
            Assert.Less(airborne, frames * 0.05f, $"{airborne} von {frames} Bildern in der Luft");
        }

        [UnityTest]
        public IEnumerator Gepanzerter_haelt_mehr_aus_aber_keinen_Kopftreffer()
        {
            var armored = Mission.enemies.Where(e => e.dummy.maxHealth > 100f && e.role == Role.Wache).ToArray();
            Assert.AreEqual(4, armored.Length);
            float damage = Arsenal.primary.data.damage;
            HitInfo Hit(TargetDummy dummy) => new HitInfo { Point = dummy.chest.position, Normal = Vector3.back, Direction = Vector3.forward, Damage = damage, ImpactFactor = 1f };
            for (int i = 0; i < 2; i++) Bone(armored[0].dummy, "Brust").TakeHit(Hit(armored[0].dummy));
            Assert.IsTrue(armored[0].Alive, "zwei Brusttreffer reichen nicht");
            Bone(armored[0].dummy, "Brust").TakeHit(Hit(armored[0].dummy));
            Assert.IsFalse(armored[0].Alive);
            Bone(armored[1].dummy, "Kopf").TakeHit(Hit(armored[1].dummy));
            Assert.IsFalse(armored[1].Alive);
            yield return null;
        }

        /// <summary>Stellt einen Gegner in die Halle, zeigt sich kurz und verschwindet.</summary>
        IEnumerator ShowAndHide(Difficulty level, Enemy enemy)
        {
            Arsenal.Loadout.difficulty = level;
            Feel.enemyDamage = 0f;
            enemy.Post(new Vector3(-3.4f, 0f, 5.6f), 170f);
            Stand(-1.4f, 1.2f, new Vector3(-3.4f, 1.4f, 5.6f));
            yield return Until(() => enemy.Mood == Mood.Kampf, 3f, "bemerkt den Spieler");
            yield return new WaitForSeconds(0.1f);
            Stand(-9f, 8.2f, new Vector3(-12f, 1.4f, 8.2f));
        }

        [UnityTest]
        public IEnumerator Auf_hoeherer_Stufe_drueckt_der_Gegner_nach()
        {
            // Meisterlich: Er geht in Deckung, hält kurz den Winkel und schießt dann blind oder wechselt die Stellung. Das dauert bis zu fünf Sekunden.
            int pressed = 0;
            for (int i = 0; i < 4; i++)
            {
                var enemy = Only("Halle", -3.4f, 5.6f, 170f);
                yield return ShowAndHide(Difficulty.Meisterlich, enemy);
                yield return new WaitForSeconds(0.1f);
                int shots = enemy.ShotsFired;
                var stood = enemy.transform.position;
                yield return new WaitForSeconds(6f);
                if (enemy.ShotsFired > shots || Flat(enemy.transform.position - stood).magnitude > 0.6f) pressed++;
                enemy.enabled = false;
                yield return null;
                enemy.enabled = true;
            }
            Assert.GreaterOrEqual(pressed, 3, "wird aktiv, wenn der Spieler verschwindet");
        }

        [UnityTest]
        public IEnumerator Schwierigkeit_veraendert_Zeiten_Treffer_und_Schuetzen()
        {
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            Assert.AreEqual(Feel.enemyReactionTime, Mission.ReactionTime, 0.001f);
            Assert.AreEqual(Feel.enemyDamage, Mission.Damage, 0.001f);
            float reaction = Mission.ReactionTime, damage = Mission.Damage, chance = Mission.HitChance;
            foreach (var level in new[] { Difficulty.Fordernd, Difficulty.Meisterlich })
            {
                Arsenal.Loadout.difficulty = level;
                Assert.Less(Mission.ReactionTime, reaction);
                Assert.Greater(Mission.Damage, damage);
                Assert.Greater(Mission.HitChance, chance);
                (reaction, damage, chance) = (Mission.ReactionTime, Mission.Damage, Mission.HitChance);
            }
            Assert.Greater(reaction, 0.35f, "auch meisterlich bleibt Zeit zum Handeln");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bild_bleibt_fluessig()
        {
            Feel.enemyDamage = 0f;
            foreach (var door in Object.FindObjectsByType<Door>()) door.Use(Vector3.forward);
            foreach (var (x, z, toX, toZ, floor) in new[] { (0f, 0.8f, 0f, 9f, 0f), (-14f, 8.2f, 14f, 8.2f, Up), (16f, -12f, 0f, 5f, 0f) })
            {
                Stand(x, z, new Vector3(toX, floor + 1.4f, toZ), floor);
                yield return new WaitForSeconds(0.7f);
                var times = new List<float>();
                for (int i = 0; i < 200; i++) { yield return null; times.Add(Time.unscaledDeltaTime * 1000f); }
                times.Sort();
                Debug.Log($"Bildzeit im Hotel bei {x} {z}: Mitte {times[100]:0.0} ms, 95 % unter {times[190]:0.0} ms");
                Assert.Less(times[100], 16.6f);
            }
        }
    }
}
