using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Lager")]
    public sealed class WarehouseTests : InsertionFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.WarehouseScene;
        static Bomb Bomb => Object.FindAnyObjectByType<Bomb>();

        static void Empty()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
        }

        void Place(float x, float z, Vector3 lookAt, float floor = 0f)
        {
            Stand(x, z, lookAt, floor);
            Player.motor.enabled = true;
        }

        [UnityTest]
        public IEnumerator Lagerhalle_ist_vollstaendig_und_ueberall_erreichbar()
        {
            Assert.AreEqual(21, Mission.enemies.Length);
            Assert.AreEqual(2, Mission.hostages.Length);
            Assert.AreEqual(6, Mission.hostageSpots.Length);
            Assert.Greater(Mission.enemies.Count(e => e.transform.position.y > 2.5f), 5, "auch auf Empore und Steg");
            Assert.AreEqual(1, Mission.Objectives.Length);
            Assert.AreEqual(new[] { "Bombe entschärfen" }, Mission.info.goals);
            AllReachable();

            // Vor jedem Bombenplatz kann man stehen und kommt an den Zündkasten heran.
            var bomb = Bomb;
            Assert.AreEqual(8, bomb.spots.Length);
            var path = new NavMeshPath();
            foreach (var spot in bomb.spots)
            {
                bomb.PlaceAt(spot);
                Physics.SyncTransforms();
                Assert.IsTrue(NavMesh.SamplePosition(spot.position + spot.forward * 1.1f - Vector3.up * (spot.position.y % Up), out var hit, 0.4f, NavMesh.AllAreas), spot.name + " verstellt");
                Assert.IsTrue(NavMesh.CalculatePath(new Vector3(0f, 0f, 1f), hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, spot.name + " unerreichbar");
                Stand(hit.position.x, hit.position.z, bomb.fuse.UsePoint, hit.position.y);
                yield return null;
                Player.interaction.SetInput(false);
                Assert.AreEqual("Halten: Bombe entschärfen", Player.interaction.Hint, spot.name);
            }
        }

        [UnityTest]
        public IEnumerator Beide_Stahltreppen_und_der_Rundgang_sind_begehbar()
        {
            Empty();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            yield return WalkTo(new Vector3(1.6f, Up, 21.4f));
            yield return WalkTo(new Vector3(-19.2f, Up, 10f));
            yield return WalkTo(new Vector3(-6f, Up, 0.8f));
            yield return WalkTo(new Vector3(10f, Up, 0.8f));
            yield return WalkTo(new Vector3(13.2f, 0f, 6.8f));
        }

        [UnityTest]
        public IEnumerator Laufsteg_im_Osten_und_der_Weg_hinter_die_Regale_sind_begehbar()
        {
            Empty();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            yield return WalkTo(new Vector3(10f, Up, 0.8f));
            yield return WalkTo(new Vector3(19.2f, Up, 20f));
            yield return WalkTo(new Vector3(1.6f, Up, 21.4f));
            yield return WalkTo(new Vector3(-16f, 0f, 25.6f));
        }

        [UnityTest]
        public IEnumerator Mehrere_Wege_fuehren_hinein()
        {
            Empty();
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            IEnumerator Go(string way, bool low, params Vector3[] points)
            {
                Place(points[0].x, points[0].z, points[1] + Vector3.up * 1.5f);
                Player.motor.TrySetStance(low ? Stance.Geduckt : Stance.Stehend);
                yield return new WaitForSeconds(0.5f);
                foreach (var point in points.Skip(1))
                {
                    float end = Time.time + 9f;
                    while (Flat(point - Player.transform.position).magnitude > 0.25f)
                    {
                        Assert.Less(Time.time, end, $"{way}: hängt bei {Player.transform.position}");
                        Look.LookAt(new Vector3(point.x, Look.cam.transform.position.y, point.z));
                        Player.motor.SetInput(Vector2.up, false, false, false);
                        yield return null;
                    }
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
                Assert.IsTrue(Mission.sky.inside.Contains(Player.transform.position + Vector3.up), way);
            }
            yield return Go("Halb offenes Tor", true, new Vector3(-9.2f, 0f, -1.6f), new Vector3(-9.2f, 0f, 2.2f));
            yield return Go("Vordertür", false, new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 1.6f));
            yield return Go("Rampe", false, new Vector3(21.6f, 0f, 2.6f), new Vector3(21.75f, 0f, 9f), new Vector3(21.6f, 0f, 14f), new Vector3(18.8f, 0f, 14.4f));
            yield return Go("Nebeneingang", false, new Vector3(-21.6f, 0f, 24.5f), new Vector3(-18.8f, 0f, 24.5f));
            yield return Go("Notausgang", false, new Vector3(1.9f, 0f, 29.6f), new Vector3(1.9f, 0f, 26.4f));
        }

        [UnityTest]
        public IEnumerator Aus_der_Grube_kommt_man_wieder_heraus()
        {
            Empty();
            Place(26f, 14f, new Vector3(40f, 1.5f, 14f), -1.05f);
            for (float end = Time.time + 7f; Time.time < end && Player.transform.position.x < 38.6f;)
            {
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
            }
            Assert.Greater(Player.transform.position.x, 38.5f);
            Assert.AreEqual(0f, Player.transform.position.y, 0.15f);
        }

        [UnityTest]
        public IEnumerator Der_Heli_setzt_frei_ab_und_draussen_hat_man_seine_Ruhe()
        {
            yield return Arrive(Game.WarehouseScene);
            Assert.IsTrue(Mission.Arriving);
            var heli = Mission.insertion.heli;
            float begun = Time.time;
            while (Mission.Arriving && Time.time < begun + 10f)
            {
                Assert.IsFalse(Physics.CheckSphere(heli.transform.position, 4.5f, 1, QueryTriggerInteraction.Ignore) && heli.transform.position.y < 9f, "Heli berührt etwas");
                yield return null;
            }
            Assert.AreEqual(0.05f, Player.transform.position.y, 0.06f);
            // Auch auf dem Hof vor dem halb offenen und dem offenen Tor bemerkt einen niemand, solange man draußen bleibt.
            foreach (var (x, z) in new[] { (0f, -12f), (-9.2f, -9f), (27f, 1f) })
            {
                Place(x, z, new Vector3(x < 20f ? x : 21f, 1.5f, x < 20f ? 0f : 14f));
                for (float end = Time.time + (z == -12f ? 12f : 5f); Time.time < end;)
                {
                    yield return null;
                    var awake = Mission.enemies.FirstOrDefault(e => e.Mood != Mood.Ruhig);
                    Assert.IsNull(awake, awake == null ? "" : $"{awake.name} bemerkt {x} {z} aus {Vector3.Distance(awake.Head, Look.cam.transform.position):0} m");
                }
            }
        }

        [UnityTest]
        public IEnumerator Aus_der_Ferne_bleibt_viel_Zeit()
        {
            // Freie Bahn auf der Fahrspur, der Gegner schaut genau her.
            var needed = new Dictionary<float, float>();
            foreach (var (name, distance) in new[] { ("Halle Mitte", 6f), ("Stapler", 12f), ("Band", 17.5f) })
            {
                var enemy = Only(name, -5.4f, 1f + distance, 180f);
                Stand(-5.4f, 1f, new Vector3(-5.4f, 1.5f, 10f));
                float at = Time.time;
                yield return Until(() => enemy.Mood == Mood.Kampf, 25f, $"bemerkt auf {distance} m");
                needed[distance] = Time.time - at;
            }
            Debug.Log("Lager: bemerkt nach " + string.Join(", ", needed.Select(n => $"{n.Key:0.0} m {n.Value:0.0} s")));
            Assert.Less(needed[6f], 2.5f, "nah bleibt er aufmerksam");
            Assert.Greater(needed[17.5f], needed[6f] * 2f);
            Assert.Greater(needed[17.5f], 2.2f);
        }

        [UnityTest]
        public IEnumerator Am_Eingang_schiessen_nicht_alle_auf_einmal([Values(Difficulty.Gelassen, Difficulty.Meisterlich)] Difficulty level)
        {
            Arsenal.Loadout.difficulty = level;
            Feel.enemyDamage = 0f;
            // Aufrecht mitten in der Tür, ohne Deckung: der schlimmste Fall
            Place(0f, 0.7f, new Vector3(0f, 1.5f, 12f));
            Dictionary<Enemy, float> first = new Dictionary<Enemy, float>(), opened = new Dictionary<Enemy, float>();
            var fired = Mission.enemies.ToDictionary(e => e, e => e.ShotsFired);
            float at = Time.time, shot = float.PositiveInfinity;
            while (Time.time < at + 8f)
            {
                yield return null;
                foreach (var enemy in Mission.enemies)
                {
                    if (enemy.Mood == Mood.Kampf && !first.ContainsKey(enemy)) first[enemy] = Time.time - at;
                    if (enemy.ShotsFired > fired[enemy] && !opened.ContainsKey(enemy)) opened[enemy] = Time.time - at;
                    if (enemy.ShotsFired > fired[enemy]) shot = Mathf.Min(shot, Time.time - at);
                }
            }
            foreach (var (enemy, seconds) in first) Debug.Log($"Lager: {enemy.name} aus {Vector3.Distance(enemy.Head, Look.cam.transform.position):0} m nach {seconds:0.0} s");
            Debug.Log($"Lager: {level}, erster Schuss nach {shot:0.0} s, in den ersten 3 s schießen {opened.Count(f => f.Value < 3f)}, gewarnt sind da {first.Count(f => f.Value < 3f)}");
            Assert.Greater(shot, level == Difficulty.Gelassen ? 1.8f : 1f, "Zeit, in Deckung zu gehen");
            if (level == Difficulty.Gelassen) Assert.LessOrEqual(first.Count(f => f.Value < 3f), 2);
            // Auf den höheren Stufen gehen Gewarnte in Deckung. Gefährlich ist, wer wirklich schießt.
            Assert.LessOrEqual(opened.Count(f => f.Value < 3f), level == Difficulty.Gelassen ? 2 : 3, "Die Paletten am Eingang schirmen ab");
        }

        [UnityTest]
        public IEnumerator Bombe_wird_Draht_fuer_Draht_entschaerft_und_behaelt_den_Stand()
        {
            Empty();
            var bomb = Bomb;
            bomb.PlaceAt(bomb.spots.Single(s => s.name == "Terrasse"));
            var spot = bomb.transform;
            var stand = spot.position + spot.forward;
            Stand(stand.x, stand.z, bomb.fuse.UsePoint, Up);
            yield return null;
            Assert.AreEqual("0/3", bomb.Status);
            yield return HoldF(1.5f);
            Assert.AreEqual(1, bomb.Cut);
            Assert.IsFalse(bomb.wires[0].activeSelf);
            Assert.IsTrue(bomb.cut[0].activeSelf && bomb.wires[1].activeSelf);
            float kept = bomb.Defused;
            Assert.That(kept, Is.InRange(0.35f, 0.5f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(kept, bomb.Defused, 0.001f, "Loslassen behält den Stand");
            Assert.AreEqual("Halten: Draht 2 von 3", Player.interaction.Hint);
            yield return HoldF(2.4f);
            Assert.IsTrue(bomb.Done);
            Assert.AreEqual("3/3", bomb.Status);
            Assert.IsFalse(bomb.fuse.Ready);
        }

        [UnityTest]
        public IEnumerator Eigene_Kugeln_loesen_die_Bombe_nicht_aus()
        {
            Empty();
            var bomb = Bomb;
            bomb.PlaceAt(bomb.spots.Single(s => s.name == "Rampe"));
            Stand(17.2f, 22.2f, bomb.transform.position + Vector3.up * 0.1f);
            yield return new WaitForSeconds(0.2f);
            int shots = Mission.Shots;
            for (int i = 0; i < 6; i++)
            {
                Look.LookAt(bomb.transform.position + Vector3.up * 0.1f);
                Weapon.SetTrigger(true, true);
                yield return new WaitForSeconds(0.2f);
                Weapon.SetTrigger(false, false);
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(Mission.Shots, shots);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome);
            Assert.IsFalse(bomb.Failed || bomb.Done || bomb.Expired);
            Assert.AreEqual(0f, bomb.Defused);
        }

        [UnityTest]
        public IEnumerator Frist_beginnt_erst_in_der_Halle_und_endet_ruhig()
        {
            Empty();
            var bomb = Bomb;
            bomb.PlaceAt(bomb.spots.Single(s => s.name == "Kisten"));
            Assert.AreEqual(0f, bomb.Limit, "gelassen ohne Frist");
            Arsenal.Loadout.difficulty = Difficulty.Fordernd;
            Assert.AreEqual(480f, bomb.Limit);
            Stand(0f, -6f, new Vector3(0f, 1.5f, 0f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(bomb.Entered);
            Assert.AreEqual(0f, bomb.Elapsed);
            Stand(-5.4f, 12f, new Vector3(-5.4f, 1.5f, 20f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(bomb.Entered);
            Assert.Greater(bomb.Elapsed, 0.4f);
            Assert.AreEqual("0/3", bomb.Status, "die Uhr sieht man nur an der Bombe");
            bomb.Elapsed = 1.5f;
            Stand(-2.9f, 6f, bomb.fuse.UsePoint);
            yield return null;
            yield return null;
            Assert.AreEqual("7:59", bomb.Status);
            // Im Menü steht die Uhr.
            Game.I.hud.PauseOpen = true;
            float held = bomb.Elapsed;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(held, bomb.Elapsed, 0.05f);
            Game.I.hud.PauseOpen = false;
            Stand(-5.4f, 12f, new Vector3(-5.4f, 1.5f, 20f));
            bomb.Elapsed = 480f - 34.5f;
            yield return null;
            yield return null;
            Assert.AreEqual("0:40", bomb.Status, "zuletzt in ruhigen Zehnerschritten");
            bomb.Elapsed = 479.8f;
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(bomb.Expired);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "erst wird es weiß");
            yield return new WaitForSecondsRealtime(2f);
            Assert.IsTrue(bomb.Failed);
            Assert.AreEqual(Outcome.Abgebrochen, Mission.Outcome);
            Assert.IsTrue(Game.I.hud.ResultOpen);
        }

        [UnityTest]
        public IEnumerator Einsatz_endet_erst_mit_entschaerfter_Bombe()
        {
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome);
            Bomb.Defuse(Bomb.DefuseTime);
            yield return new WaitForSecondsRealtime(2.2f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
        }

        [UnityTest]
        public IEnumerator Regen_bleibt_draussen_und_unter_dem_Vordach_ist_es_trocken()
        {
            Mission.sky.Apply(Daytime.Tag, Weather.Regen);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(Mission.sky.shafts.Showing, "keine Sonne, keine Lichtbahnen");
            var drops = new ParticleSystem.Particle[8000];
            var hall = new Bounds(Mission.sky.inside.center, Mission.sky.inside.size + new Vector3(0.6f, 20f, 0.6f));
            var dock = new Bounds(new Vector3(22.6f, 0f, 14f), new Vector3(5f, 40f, 19f));
            int count = 0;
            foreach (var system in Mission.sky.rain)
            {
                int alive = system.GetParticles(drops);
                count += alive;
                for (int i = 0; i < alive; i++)
                {
                    var at = system.transform.TransformPoint(drops[i].position);
                    Assert.IsFalse(hall.Contains(at) || dock.Contains(at), $"Regen bei {at}");
                }
            }
            Assert.Greater(count, 1000);
            Mission.sky.Apply(Daytime.Abend, Weather.Klar);
            Assert.IsTrue(Mission.sky.shafts.Showing);
        }

        [UnityTest]
        public IEnumerator Die_Halle_klingt_groesser_als_ein_Haus()
        {
            var room = Game.I.sound.room;
            Assert.That(room.decayTime, Is.InRange(1.2f, 2.2f));
            Assert.Less(room.decayHFRatio, 0.7f, "die Höhen verschwinden schnell");
            Assert.Greater(room.minDistance, 20f, "reicht bis in die Ecken");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bild_bleibt_fluessig()
        {
            Feel.enemyDamage = 0f;
            foreach (var door in Object.FindObjectsByType<Door>()) door.Use(Vector3.forward);
            // Ohne Deckel, sonst misst man nur die Bildgrenze.
            int cap = Application.targetFrameRate;
            Application.targetFrameRate = -1;
            foreach (var (x, z, to, floor) in new[] { (0f, 0.8f, new Vector3(1f, 2f, 20f), 0f), (17f, 0.8f, new Vector3(-10f, 1f, 22f), Up), (-19f, 21f, new Vector3(12f, 1f, 8f), Up), (22f, -16f, new Vector3(-4f, 3f, 4f), 0f), (40f, 2f, new Vector3(10f, 2f, 14f), 0f) })
            {
                Stand(x, z, to, floor);
                yield return new WaitForSeconds(0.7f);
                var times = new List<float>();
                for (int i = 0; i < 200; i++) { yield return null; times.Add(Time.unscaledDeltaTime * 1000f); }
                times.Sort();
                Debug.Log($"Bildzeit im Lager bei {x} {z}: Mitte {times[100]:0.0} ms, 95 % unter {times[190]:0.0} ms");
                Assert.Less(times[100], 16.6f);
            }
            Application.targetFrameRate = cap;
        }
    }
}
