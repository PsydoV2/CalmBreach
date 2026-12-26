using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Schildträger, Scharfschütze und verdrahtete Türen.</summary>
    public abstract class RoleFixture : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        /// <summary>Schildträger im Wohnzimmer, der Spieler steht vier Meter vor ihm.</summary>
        protected Enemy Bearer(Difficulty level = Difficulty.Fordernd)
        {
            Arsenal.Loadout.difficulty = level;
            var enemy = Only("Esszimmer", -5.6f, 2.2f, 0f);
            Assert.AreEqual(Role.Schildträger, enemy.role);
            Stand(-5.6f, 6.4f, enemy.Head);
            return enemy;
        }

        protected static Vector3 At(TargetDummy dummy, string bone) => Center(Bone(dummy, bone));

        /// <summary>Ein Schuss genau dorthin, ohne Streuung und Rückstoß.</summary>
        protected IEnumerator Snap(Vector3 point)
        {
            Weapon.Ready = true;
            Look.LookAt(point);
            Physics.SyncTransforms();
            int before = Weapon.Ammo;
            for (float end = Time.time + 3f; Weapon.Ammo == before && Time.time < end;)
            {
                Look.LookAt(point);
                Weapon.SetTrigger(true, true);
                yield return null;
                Weapon.SetTrigger(false, false);
            }
            Assert.Less(Weapon.Ammo, before, "geschossen");
        }
    }

    [Category("Rollen")]
    public sealed class ShieldBearerTests : RoleFixture
    {
        [UnityTest]
        public IEnumerator Schild_haelt_von_vorn_alles_auf_und_deckt_nicht_die_Beine()
        {
            Feel.enemyDamage = 0f;
            var enemy = Bearer();
            enemy.agent.speed = 0f;
            yield return Until(() => enemy.Mood == Mood.Kampf, 5f, "bemerkt ihn");
            yield return new WaitForSeconds(0.8f);
            int hurt = 0;
            enemy.dummy.Hurt += _ => hurt++;
            Feel.bulletAssist = 0f;
            Weapon.SetAim(true);
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 3; i++)
            {
                yield return Snap(enemy.shield.transform.position + Vector3.up * 0.1f);
                yield return new WaitForSeconds(0.9f);
            }
            Assert.AreEqual(0, hurt, "nichts kommt durch");
            Assert.IsTrue(enemy.Alive);
            // Kopf und Brust liegen hinter dem Schild.
            foreach (string part in new[] { "Kopf", "Brust", "Becken" })
            {
                var eye = Look.cam.transform.position;
                var goal = At(enemy.dummy, part);
                Physics.SyncTransforms();
                Assert.IsTrue(Physics.Linecast(eye, goal, out var hit, 1 << Layers.Target));
                Assert.IsNotNull(hit.collider.GetComponent<EnemyShield>(), part + " ist gedeckt, getroffen: " + hit.collider.name);
            }
            float end = Time.time + 6f;
            while (hurt == 0 && enemy.Alive && Time.time < end)
            {
                yield return Snap(At(enemy.dummy, "Unterschenkel links") + Vector3.down * 0.05f);
                yield return new WaitForSeconds(0.3f);
            }
            Assert.IsTrue(hurt > 0 || !enemy.Alive, "die Beine sind frei");
        }

        [UnityTest]
        public IEnumerator Dauerfeuer_klappt_den_Schild_zur_Seite()
        {
            Feel.enemyDamage = 0f;
            var enemy = Bearer();
            yield return Until(() => enemy.Mood == Mood.Kampf, 5f, "bemerkt ihn");
            yield return new WaitForSeconds(0.8f);
            for (int i = 0; i < 12 && !enemy.Staggered; i++) enemy.shield.TakeHit(new HitInfo { Point = enemy.shield.transform.position, Normal = Vector3.forward, Direction = Vector3.back, Damage = 34f });
            Assert.IsTrue(enemy.Staggered);
            yield return new WaitForSeconds(0.35f);
            Physics.SyncTransforms();
            Physics.Linecast(Look.cam.transform.position, At(enemy.dummy, "Kopf"), out var hit, 1 << Layers.Target);
            Assert.IsNull(hit.collider.GetComponent<EnemyShield>(), "für einen Moment offen");
            Assert.IsNotNull(hit.collider.GetComponentInParent<TargetDummy>());
            yield return new WaitForSeconds(EnemyShield.StaggerTime + 0.5f);
            Assert.IsFalse(enemy.Staggered);
        }

        [UnityTest]
        public IEnumerator Nur_das_Scharfschuetzengewehr_geht_durch()
        {
            Feel.enemyDamage = 0f;
            foreach (string gun in new[] { "Leichtes MG", "Scharfschützengewehr" })
            {
                Arsenal.Loadout.primary = gun;
                Arsenal.Apply(Arsenal.Loadout);
                Arsenal.Select(0);
                Weapon = Arsenal.primary;
                yield return new WaitForSeconds(1.4f);
                var enemy = Bearer();
                enemy.agent.speed = 0f;
                yield return Until(() => enemy.Mood == Mood.Kampf, 5f, "bemerkt ihn");
                yield return new WaitForSeconds(0.8f);
                int hurt = 0;
                enemy.dummy.Hurt += _ => hurt++;
                yield return Snap(At(enemy.dummy, "Brust"));
                yield return null;
                Assert.AreEqual(gun == "Scharfschützengewehr", hurt > 0 || !enemy.Alive, gun);
            }
        }

        [UnityTest]
        public IEnumerator Er_rueckt_langsam_vor_schiesst_und_laesst_den_Schild_fallen()
        {
            Feel.enemyDamage = 0f;
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            var enemy = Only("Esszimmer", -7f, 1.1f, 40f);
            Stand(-2.7f, 6.7f, enemy.Head);
            float from = Vector3.Distance(enemy.transform.position, Player.transform.position), pace = 0f;
            var last = enemy.transform.position;
            yield return Until(() => enemy.Mood == Mood.Kampf, 8f, "bemerkt ihn");
            float end = Time.time + 9f;
            while (Time.time < end)
            {
                yield return null;
                pace = Mathf.Max(pace, Flat(enemy.transform.position - last).magnitude / Mathf.Max(0.001f, Time.deltaTime));
                last = enemy.transform.position;
            }
            Assert.Greater(enemy.ShotsFired, 1);
            Assert.Less(pace, 1.9f, "nie im Laufschritt");
            Assert.IsFalse(enemy.shield.Dropped);
            Fell(enemy.dummy);
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(enemy.shield.Dropped);
            Assert.Less(enemy.shield.transform.position.y, 0.6f, "liegt am Boden");
            Assert.AreEqual(Layers.Debris, enemy.shield.gameObject.layer);
            Debug.Log($"Schildträger: von {from:0.0} m, höchstens {pace:0.0} m/s, {enemy.ShotsFired} Schüsse");
        }

        [UnityTest]
        public IEnumerator Blendgranate_und_Umgehen_helfen()
        {
            Feel.enemyDamage = 0f;
            var enemy = Bearer();
            yield return Until(() => enemy.Mood == Mood.Kampf, 5f, "bemerkt ihn");
            yield return new WaitForSeconds(0.8f);
            enemy.dummy.Stun(3f);
            yield return new WaitForSeconds(0.5f);
            Physics.SyncTransforms();
            Physics.Linecast(Look.cam.transform.position, At(enemy.dummy, "Kopf"), out var hit, 1 << Layers.Target);
            Assert.IsNull(hit.collider.GetComponent<EnemyShield>(), "geblendet offen");
            enemy.dummy.Recover();
            yield return new WaitForSeconds(1f);
            // Von der Seite ist er offen, und er braucht eine Weile, bis er herum ist.
            var side = enemy.transform.position + enemy.transform.right * 2f;
            Stand(side.x, side.z, enemy.Head);
            float turned = Time.time;
            yield return Until(() => Vector3.Angle(enemy.transform.forward, Flat(Player.transform.position - enemy.transform.position)) < 20f, 5f, "dreht sich mit");
            Assert.Greater(Time.time - turned, 0.9f);
        }
    }

    [Category("Rollen")]
    public sealed class SniperTests : RoleFixture
    {
        protected override string Scene => Game.WarehouseScene;

        /// <summary>Ein Platz am Boden der Halle, weit weg und trotzdem in seinem Blick, auch wenn er die Stellung wechselt.</summary>
        static Vector3 FarSpot(Enemy enemy)
        {
            Vector3 best = default;
            float most = 0f;
            for (float x = -18f; x <= 18f; x += 0.75f)
                for (float z = 3f; z <= 19f; z += 0.75f)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 0f, z), out var spot, 0.2f, NavMesh.AllAreas) || spot.position.y > 0.5f) continue;
                    var eye = spot.position + Vector3.up * 1.62f;
                    float far = Vector3.Distance(eye, enemy.Head);
                    if (far < most || far > 38f || Vector3.Angle(enemy.transform.forward, Flat(eye - enemy.Head)) > 45f) continue;
                    if (!Sight.Clear(enemy.Head, eye) || !Sight.Clear(enemy.Head, eye + Vector3.down * 0.5f)) continue;
                    if (enemy.places.Any(p => !Sight.Clear(enemy.Head + p.position - enemy.transform.position, eye) || !Sight.Clear(enemy.Head + p.position - enemy.transform.position, eye + Vector3.down * 0.5f))) continue;
                    most = far;
                    best = spot.position;
                }
            return best;
        }

        [UnityTest]
        public IEnumerator Er_sieht_weit_und_kuendigt_jeden_Schuss_an([Values(Difficulty.Gelassen, Difficulty.Meisterlich)] Difficulty level)
        {
            Arsenal.Loadout.difficulty = level;
            Feel.enemyDamage *= 0.01f;
            float full = Mission.Damage * 100f;
            var enemy = Mission.enemies.First(e => e.name == "Gegner Galerie");
            Assert.AreEqual(Role.Scharfschütze, enemy.role);
            foreach (var other in Mission.enemies) other.gameObject.SetActive(other == enemy);
            int hits = 0;
            float health = Health.Value, least = 1f;
            Health.Hurt += _ => hits++;
            var there = FarSpot(enemy);
            Stand(there.x, there.z, enemy.Head);
            float range = Vector3.Distance(Look.cam.transform.position, enemy.Head);
            Debug.Log($"Scharfschütze {level}: {range:0} m weit, Platz {there}");
            Assert.Greater(range, 20f);
            yield return Until(() => enemy.Mood == Mood.Kampf, 12f, "bemerkt ihn von weitem");
            var spot = enemy.transform.position;
            // Jeder dritte bis fünfte Schuss geht knapp vorbei, deshalb notfalls ein paar mehr.
            for (int shot = 0; shot < 3 || hits == 0 && shot < 8; shot++)
            {
                int before = enemy.ShotsFired;
                float seen = -1f;
                float end = Time.time + 12f;
                while (enemy.ShotsFired == before && Time.time < end)
                {
                    if (seen < 0f && enemy.scope.Shown > 0.15f) seen = Time.time;
                    if (enemy.scope.Shown < 0.02f) seen = -1f;
                    yield return null;
                }
                Assert.Greater(enemy.ShotsFired, before, "schießt");
                Assert.Greater(seen, 0f, "das Glas blitzt vorher");
                Assert.Greater(Time.time - seen, level == Difficulty.Gelassen ? 1.3f : 0.8f, "Zeit, um aus der Bahn zu gehen");
                Debug.Log($"Scharfschütze {level}: {Time.time - seen:0.00} s Vorwarnung");
                yield return new WaitForSeconds(0.4f);
                least = Mathf.Min(least, Health.Value);
            }
            Assert.Greater(hits, 0, "steht man still, trifft er");
            float hit = full * enemy.gun.force * Arsenal.Loadout.Hurt;
            Debug.Log($"Scharfschütze {level}: {hit:0} Schaden je Treffer");
            Assert.Less(hit, 100f, "nie mit einem Schuss");
            if (level == Difficulty.Gelassen) Assert.Less(Flat(enemy.transform.position - spot).magnitude, 0.3f, "bleibt auf seinem Posten");

            // Wer aus der Bahn geht, bricht das Zielen ab.
            yield return Until(() => enemy.Steady > 0.3f, 12f, "zielt wieder");
            int fired = enemy.ShotsFired;
            Player.transform.position += Vector3.up * 30f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(fired, enemy.ShotsFired);
            Assert.Less(enemy.Steady, 0.05f);
        }
    }

    [Category("Fallen")]
    public sealed class DoorTrapTests : RoleFixture
    {
        DoorTrap Rig(out Vector3 before)
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var door = DoorNear(-4f, 9f);
            var frame = door.transform.parent;
            // Ladung auf der Seite, die weiter vom Eingang weg liegt.
            int side = Vector3.Dot(frame.forward, Vector3.forward) > 0f ? 1 : -1;
            if (Mathf.Abs(frame.forward.z) < 0.5f) side = 1;
            var trap = Mission.SetTrap(door, side);
            before = frame.position - frame.forward * side * 0.95f;
            return trap;
        }

        [UnityTest]
        public IEnumerator Oeffnen_zuendet_nach_einem_Klicken()
        {
            var trap = Rig(out var before);
            Stand(before.x, before.z, trap.Door.leaf.transform.position);
            yield return null;
            float full = Health.Value;
            trap.Door.Use(Flat(trap.Door.leaf.transform.position - before));
            Assert.IsTrue(trap.Triggered);
            float at = Time.time;
            yield return new WaitForSeconds(DoorTrap.Delay * 0.8f);
            Assert.AreEqual(full, Health.Value, "erst klickt es nur");
            yield return Until(() => Health.Value < full, 1f, "geht hoch");
            Assert.Greater(Time.time - at, 0.6f);
            Assert.Greater(Health.Value, 0f, "auf Gelassen überlebt man es");
            Assert.IsFalse(trap.Armed);
        }

        [UnityTest]
        public IEnumerator Durchtrennt_ist_sie_harmlos()
        {
            var trap = Rig(out var before);
            Stand(before.x, before.z, trap.clue.position);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.AreSame(trap, Player.interaction.Thing, "an der Klinke zu bemerken");
            StringAssert.Contains("Draht", Player.interaction.Hint);
            yield return HoldF(DoorTrap.CutTime + 0.3f);
            Assert.IsTrue(trap.Disarmed);
            Assert.AreEqual(1, Mission.TrapsDisarmed);
            Assert.IsFalse(trap.wire.gameObject.activeSelf);
            Assert.IsFalse(trap.Door.Open, "beim Durchtrennen bleibt die Tür zu");
            float full = Health.Value;
            trap.Door.Use(Flat(trap.Door.leaf.transform.position - before));
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(full, Health.Value);
        }

        [UnityTest]
        public IEnumerator Von_weitem_merkt_man_nichts_und_Gegner_loesen_sie_nicht_aus()
        {
            var trap = Rig(out var before);
            var door = trap.Door.leaf.transform.position;
            var away = before + (before - Flat(door)).normalized * 0.9f;
            Stand(away.x, away.z, trap.clue.position);
            yield return null;
            Player.interaction.SetInput(false);
            Assert.IsNull(Player.interaction.Thing);
            float full = Health.Value;
            trap.Door.Use(Vector3.forward, true);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(full, Health.Value);
            Assert.IsTrue(trap.Slack, "ausgehängt");
            Assert.IsFalse(trap.Disarmed, "zählt nicht als entschärft");
        }

        [UnityTest]
        public IEnumerator Hinter_einem_Gegner_geht_die_Tuer_zu_und_ist_wieder_scharf()
        {
            var trap = Rig(out var before);
            var frame = trap.Door.transform.parent.position;
            Stand(Mission.Exit.x, Mission.Exit.z, frame);
            var enemy = Mission.enemies[0];
            enemy.gameObject.SetActive(true);
            yield return null;
            enemy.agent.enabled = false;
            enemy.transform.position = frame;
            trap.Door.Use(Vector3.forward, true);
            yield return new WaitForSeconds(1.6f);
            Assert.IsTrue(trap.Slack && trap.Door.Open, "er steht noch in der Tür");
            enemy.transform.position = frame + trap.transform.forward * 2.4f;
            yield return new WaitForSeconds(2f);
            Assert.IsFalse(trap.Door.Open, "zugezogen");
            Assert.IsTrue(trap.Armed && !trap.Slack && trap.wire.gameObject.activeSelf && trap.clue.gameObject.activeSelf, "wieder gespannt");
            Stand(before.x, before.z, trap.Door.leaf.transform.position);
            trap.Door.Use(Flat(trap.Door.leaf.transform.position - before));
            Assert.IsTrue(trap.Triggered, "und wieder gefährlich");
        }

        [UnityTest]
        public IEnumerator Ein_Schuss_zuendet_sie_sofort()
        {
            var trap = Rig(out _);
            Player.transform.position += Vector3.up * 30f;
            trap.TakeHit(new HitInfo { Point = trap.device.position, Direction = Vector3.forward, Damage = 20f });
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(trap.gameObject.activeSelf);
        }
    }

    /// <summary>In jedem Einsatz ein paar Türen, immer mit einem anderen Weg oder Zeit zum Entschärfen.</summary>
    [Category("Fallen")]
    public sealed class TrapPlacementTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        protected override bool Reinforced => true;
        protected override bool Wired => true;

        [UnityTest, Timeout(300000)]
        public IEnumerator Jeder_Einsatz_verdrahtet_ein_paar_Tueren()
        {
            LoadoutStore.Save(new Loadout { difficulty = Difficulty.Meisterlich });
            foreach (string scene in new[] { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.5f);
                Debug.Log($"Fallen {scene}: {Mission.Traps.Count} von {Mission.Doorways.Length} Türen");
                Assert.GreaterOrEqual(Mission.Traps.Count, 1, scene);
                Assert.LessOrEqual(Mission.Traps.Count, 6, scene);
                if (scene != Game.HouseScene) Assert.GreaterOrEqual(Mission.Traps.Count, 3, scene + ": auf Meisterlich eine echte Gefahr");
                foreach (var trap in Mission.Traps)
                {
                    Assert.IsTrue(trap.Armed);
                    Assert.IsFalse(trap.Door.Open);
                    var frame = trap.Door.transform.parent;
                    // Vom Eingang aus erreicht man die Klinke, ohne durch diese Tür zu gehen.
                    var front = frame.position - trap.transform.forward * 0.95f;
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(front, out var goal, 0.4f, NavMesh.AllAreas), scene);
                    Assert.IsTrue(NavMesh.SamplePosition(Mission.Exit, out var exit, 1.5f, NavMesh.AllAreas));
                    Assert.IsTrue(NavMesh.CalculatePath(exit.position, goal.position, NavMesh.AllAreas, path));
                    Assert.Less(Vector3.Distance(trap.device.position, DoorTrap.Spot(trap.Door, 1)) * Vector3.Distance(trap.device.position, DoorTrap.Spot(trap.Door, -1)), 0.01f);
                    foreach (var hostage in Mission.hostages) Assert.Greater(Vector3.Distance(hostage.transform.position, trap.transform.position), 4f, "keine Geisel daneben");
                }
            }
        }
    }

    [Category("Rollenbilder")]
    public sealed class RolePictures : RoleFixture
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Schild()
        {
            Feel.enemyDamage = 0f;
            Arsenal.Current.gameObject.SetActive(false);
            var enemy = Only("Esszimmer", -5.6f, 2.2f, 0f);
            enemy.enabled = false;
            var body = enemy.body;
            IEnumerator Views()
            {
                foreach (var (x, z) in new[] { (-5.3f, 4.6f), (-3.7f, 3.4f) })
                {
                    Stand(x, z, new Vector3(-5.6f, 1f, 2.2f));
                    yield return null;
                    yield return Tile();
                }
            }
            yield return new WaitForSeconds(0.6f);
            yield return Views();
            body.Aiming = 1f;
            body.AimPoint = new Vector3(-5.6f, 1.5f, 8f);
            body.ShieldUp = 1f;
            yield return new WaitForSeconds(1f);
            yield return Views();
            body.ShieldAside = 0.35f;
            yield return new WaitForSeconds(0.6f);
            yield return Views();
            body.ShieldAside = 1f;
            yield return new WaitForSeconds(0.6f);
            yield return Views();
            body.ShieldAside = 0f;
            body.Kneeling = true;
            yield return new WaitForSeconds(1f);
            yield return Views();
            SaveSheet("t1_schild");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Scharfschuetze()
        {
            yield return SceneManager.LoadSceneAsync(Game.WarehouseScene);
            yield return null;
            Find();
            Feel.enemyDamage = 0f;
            Arsenal.Current.gameObject.SetActive(false);
            var enemy = Mission.enemies.First(e => e.name == "Gegner Steg Ost");
            foreach (var other in Mission.enemies) other.gameObject.SetActive(other == enemy);
            enemy.enabled = false;
            float floor = enemy.transform.position.y;
            var at = enemy.transform.position;
            var body = enemy.body;
            yield return new WaitForSeconds(0.6f);
            Stand(at.x - 2.6f, at.z - 0.4f, at + Vector3.up, floor);
            yield return Tile();
            body.Aiming = 1f;
            body.AimPoint = at + Vector3.left * 20f + Vector3.up * 1.4f;
            enemy.scope.Target = body.AimPoint;
            yield return new WaitForSeconds(1f);
            Stand(at.x - 2.6f, at.z - 0.4f, at + Vector3.up, floor);
            yield return Tile();
            body.Kneeling = true;
            enemy.scope.Steady = 0.5f;
            yield return new WaitForSeconds(1f);
            Stand(at.x - 2.6f, at.z - 0.5f, at + Vector3.up, floor);
            yield return Tile();
            enemy.scope.Steady = 1f;
            yield return new WaitForSeconds(0.6f);
            foreach (float far in new[] { 7f, 14f, 22f })
            {
                Stand(at.x - far, at.z, at + Vector3.up * 1.2f, floor);
                enemy.scope.Target = Look.cam.transform.position + Vector3.down * 0.2f;
                yield return new WaitForSeconds(0.1f);
                yield return Tile();
            }
            SaveSheet("t2_scharfschuetze");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Tuer()
        {
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            Arsenal.Current.gameObject.SetActive(false);
            var door = DoorNear(-4f, 9f);
            var trap = Mission.SetTrap(door, 1);
            var frame = door.transform.parent;
            Vector3 front = frame.position - frame.forward * 1f, back = frame.position + frame.forward * 2.2f + frame.right * 0.5f;
            Stand(front.x, front.z, trap.clue.position);
            yield return new WaitForSeconds(0.3f);
            Player.interaction.SetInput(false);
            yield return null;
            yield return Tile();
            Look.cam.fieldOfView = 24f;
            yield return Tile();
            Stand(back.x, back.z, frame.position + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Player.transform.position += Vector3.down * 0.9f;
            Look.LookAt(trap.device.position + Vector3.up * 0.2f);
            yield return null;
            yield return Tile();
            SaveSheet("t3_tuer");
        }
    }
}
