using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Gekippte Haltung, Patronenhalter und saubere Bewegungen ohne Sprünge.</summary>
    [Category("Animation")]
    public sealed class AnimationTests : MotionPictures
    {
        static int Visible(Weapon gun) => gun.view.spare.Count(s => s.gameObject.activeInHierarchy);

        static IEnumerator Shot(Weapon gun)
        {
            gun.SetTrigger(true, true);
            yield return null;
            gun.SetTrigger(false, false);
            yield return new WaitForSeconds(0.85f);
        }

        [Test]
        public void Kurven_treffen_ihre_Punkte_und_schiessen_nicht_darueber_hinaus()
        {
            var curve = new Curve((0f, Vector3.zero), (0.2f, Vector3.one), (0.5f, Vector3.one), (1f, Vector3.left));
            Assert.AreEqual(Vector3.one, curve.At(0.2f));
            Assert.AreEqual(Vector3.left, curve.At(3f));
            Assert.AreEqual(Vector3.zero, curve.At(-1f));
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                var at = curve.At(t);
                Assert.LessOrEqual(at.y, 1.0001f);
                Assert.GreaterOrEqual(at.y, -0.0001f);
                Assert.Less((curve.At(t + 0.001f) - at).magnitude, 0.02f, "kein Sprung bei " + t);
            }
        }

        [UnityTest]
        public IEnumerator Gekippt_zielt_man_mit_dem_Laser_ohne_Visier()
        {
            foreach (string name in new[] { "Sturmgewehr", "Maschinenpistole", "Präzisionsgewehr", "Schrotflinte" })
            {
                Equip(name, SpecialKind.Türschrotflinte, "Laser");
                yield return Ready();
                float loose = Weapon.Spread;
                Assert.Less(Weapon.Raised, 0.1f);
                Weapon.SetCant(true);
                yield return new WaitForSeconds(0.7f);
                Assert.AreEqual(1f, Weapon.CantBlend, name);
                Assert.AreEqual(0f, Weapon.AimBlend, name + " nicht im Visier");
                Assert.AreEqual(1f, Weapon.Raised, name + " zählt als Anschlag");
                Assert.AreEqual(45f, Mathf.DeltaAngle(0f, Weapon.transform.localEulerAngles.z), 4f, name);
                Assert.IsTrue(Weapon.LaserShown, name);
                Assert.Less(Weapon.Spread, loose * 0.6f, name + " trifft genauer als aus der Hüfte");
                var line = Look.cam.transform.InverseTransformDirection(Weapon.muzzle.forward);
                Assert.Less(Vector3.Angle(line, Vector3.forward), 3f, name + " Lauf zeigt nach vorn");

                Weapon.SetAim(true);
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(1f, Weapon.AimBlend, 0.01f, name + " Zielen geht vor");
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, Weapon.transform.localEulerAngles.z), 2f, name + " gerade am Visier");
                Weapon.SetAim(false);
                Weapon.SetCant(false);
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(0f, Weapon.CantBlend, name);
            }
        }

        [UnityTest]
        public IEnumerator Patronenhalter_leert_sich_und_wird_wieder_voll()
        {
            Equip("Schrotflinte");
            yield return Ready();
            Assert.AreEqual(5, Weapon.Spare);
            Assert.AreEqual(5, Visible(Weapon));
            for (int i = 0; i < 3; i++) yield return Shot(Weapon);
            Assert.AreEqual(4, Weapon.Ammo);
            Assert.AreEqual(5, Visible(Weapon), "aus dem Rohr geschossen, der Halter ist noch voll");

            Weapon.Reload();
            int seen = 5;
            for (float end = Time.time + 4f; Weapon.Reloading && Time.time < end;)
            {
                int logic = Weapon.Spare; // das Bild folgt der Logik im selben Bildlauf, nach dieser Stelle
                yield return null;
                Assert.AreEqual(logic, Visible(Weapon));
                Assert.LessOrEqual(Visible(Weapon), seen);
                seen = Visible(Weapon);
            }
            Assert.AreEqual(7, Weapon.Ammo);
            Assert.AreEqual(2, Weapon.Spare, "drei Patronen fehlen außen");

            for (int i = 0; i < 4; i++) yield return Shot(Weapon);
            Weapon.Reload();
            for (float end = Time.time + 5f; Weapon.Reloading && Time.time < end;) yield return null;
            Assert.AreEqual(7, Weapon.Ammo, "der Rest kommt vom Gürtel");
            Assert.AreEqual(0, Visible(Weapon));

            Weapon.Reload();
            Assert.IsTrue(Weapon.Stocking);
            for (float end = Time.time + 5f; Weapon.Reloading && Time.time < end;) yield return null;
            Assert.AreEqual(5, Visible(Weapon), "volles Rohr: Nachladen füllt den Halter");
            Assert.AreEqual(7, Weapon.Ammo);
            Weapon.Reload();
            Assert.IsFalse(Weapon.Reloading, "alles voll");
        }

        [UnityTest]
        public IEnumerator Unterbrechen_verliert_keine_Patrone()
        {
            Equip("Schrotflinte");
            yield return Ready();
            for (int i = 0; i < 4; i++) yield return Shot(Weapon);
            Assert.AreEqual(3, Weapon.Ammo);
            int total = Weapon.Ammo + Weapon.Spare;
            foreach (float after in new[] { 0.05f, 0.3f, 0.4f, 0.55f, 0.7f })
            {
                Weapon.Reload();
                yield return new WaitForSeconds(after);
                Weapon.SetTrigger(true, true);
                yield return null;
                Weapon.SetTrigger(false, false);
                yield return new WaitForSeconds(1.2f);
                Assert.IsFalse(Weapon.Reloading);
                Assert.AreEqual(--total, Weapon.Ammo + Weapon.Spare, $"nach {after} s genau ein Schuss weniger");
            }
            // Wegstecken mit der Patrone in der Hand
            Weapon.Reload();
            yield return new WaitForSeconds(Weapon.ShellLift + 0.3f * Weapon.data.shellTime);
            Arsenal.Select(1);
            yield return new WaitForSeconds(0.8f);
            Arsenal.Select(0);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(total, Weapon.Ammo + Weapon.Spare);
        }

        /// <summary>Verfolgt die linke Hand Bild für Bild und merkt sich die schnellste Bewegung.</summary>
        IEnumerator Watch(Weapon gun, float seconds, string what)
        {
            var hand = gun.view.left;
            var eye = Look.cam.transform;
            Vector3 last = eye.InverseTransformPoint(hand.transform.position);
            var turn = hand.transform.localRotation;
            for (float end = Time.time + seconds; Time.time < end;)
            {
                yield return null;
                float dt = Mathf.Max(Time.deltaTime, 1f / 60f);
                var at = eye.InverseTransformPoint(hand.transform.position);
                Assert.Less((at - last).magnitude / dt, 7f, $"{what}: Hand springt");
                Assert.Less(Quaternion.Angle(turn, hand.transform.localRotation) / dt, 2600f, $"{what}: Hand klappt um");
                last = at;
                turn = hand.transform.localRotation;
                Assert.AreEqual(hand.forearm, Vector3.Distance(hand.Wrist, hand.Elbow), 0.002f, $"{what}: Unterarm hängt am Ellbogen");
                var shoulder = Look.cam.WorldToViewportPoint(hand.upper.TransformPoint(0f, Hand.Upper, 0f));
                Assert.IsTrue(shoulder.z < 0.05f || shoulder.y < 0f || shoulder.x < 0f || shoulder.x > 1f, $"{what}: Schulter im Bild {shoulder}");
            }
        }

        [UnityTest, Timeout(170000)]
        public IEnumerator Haende_springen_beim_Schiessen_Laden_und_Kippen_nicht()
        {
            foreach (string name in new[] { "Sturmgewehr", "Maschinenpistole", "Präzisionsgewehr", "Schrotflinte", "Pistole" })
            {
                Equip(name == "Pistole" ? "Sturmgewehr" : name);
                if (name == "Pistole") Arsenal.Select(1);
                yield return Ready();
                var gun = Arsenal.Current.Gun;
                gun.SetTrigger(true, true);
                yield return null;
                gun.SetTrigger(false, false);
                yield return Watch(gun, 0.7f, name + " Schuss");
                gun.Reload();
                yield return Watch(gun, gun.Shells ? 1.6f : gun.Stats.reloadTime + 0.3f, name + " Laden");
                yield return Empty(gun);
                gun.Reload();
                yield return Watch(gun, gun.Shells ? 2.4f : gun.Stats.reloadTime + gun.data.chargeTime + 0.3f, name + " leer");
                while (gun.Reloading) yield return null;
                gun.SetCant(true);
                yield return Watch(gun, 0.5f, name + " Kippen");
                gun.SetCant(false);
                Arsenal.Select(0);
            }
        }

        [UnityTest]
        public IEnumerator Vor_einer_Wand_steckt_die_Muendung_nicht_darin()
        {
            Equip("Präzisionsgewehr");
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten").transform.position;
            foreach (float away in new[] { 0.8f, 0.5f, 0.35f })
            {
                Stand(wall.x, wall.z - away, new Vector3(wall.x, 1.7f, wall.z));
                yield return new WaitForSeconds(0.8f);
                Assert.Less(Weapon.muzzle.position.z, wall.z - 0.02f, $"{away} m vor der Wand");
                Weapon.SetAim(true);
                yield return new WaitForSeconds(0.5f);
                Assert.Less(Weapon.muzzle.position.z, wall.z - 0.02f, $"gezielt, {away} m vor der Wand");
                Weapon.SetAim(false);
            }
        }

        [UnityTest]
        public IEnumerator Granate_verliert_ihren_Ring_vor_dem_Wurf()
        {
            Equip("Sturmgewehr");
            yield return Ready();
            var hand = Arsenal.grenades;
            hand.Refill(1, 1, 1);
            hand.Prepare(GrenadeKind.Splitter);
            yield return null;
            yield return null;
            Assert.IsTrue(hand.pins[0].activeInHierarchy);
            Assert.IsFalse(hand.pulled.activeInHierarchy);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(hand.pins[0].activeInHierarchy, "gezogen");
            Assert.IsTrue(hand.pulled.activeSelf, "in der anderen Hand");
            hand.Throw(GrenadeKind.Splitter);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, hand.Frags);
            Assert.Greater(hand.right.Open, 0.5f, "Hand geht auf");
        }
    }

    /// <summary>Gegner bewegen sich glaubwürdig.</summary>
    [Category("Animation")]
    public sealed class FigureTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Beine_schwingen_in_Laufrichtung_und_Gegner_laden_nach()
        {
            Feel.enemyNoticeTime = 1000f;
            var enemy = Mission.enemies.First(e => e.isActiveAndEnabled);
            enemy.enabled = false;
            enemy.agent.enabled = false;
            var body = enemy.GetComponent<EnemyBody>();
            Assert.IsTrue(body.magazine.activeSelf);
            IEnumerator Swing(Vector3 way, System.Action<Vector2> result)
            {
                Vector2 low = Vector2.one * 9f, high = -low;
                float start = Time.time;
                while (Time.time < start + 1.6f)
                {
                    enemy.transform.position += enemy.transform.rotation * way * (1.4f * Time.deltaTime);
                    yield return null;
                    if (Time.time < start + 0.6f) continue;
                    var foot = enemy.transform.InverseTransformPoint(body.legs[2].position);
                    var at = new Vector2(foot.x, foot.z);
                    low = Vector2.Min(low, at);
                    high = Vector2.Max(high, at);
                }
                result(high - low);
            }
            Vector2 ahead = default, aside = default;
            yield return Swing(Vector3.forward, r => ahead = r);
            yield return Swing(Vector3.right, r => aside = r);
            Assert.Greater(ahead.y, ahead.x * 3f, "vorwärts nach vorn und hinten");
            Assert.Greater(aside.x, ahead.x * 2f, "seitwärts zur Seite");

            body.Reload();
            Assert.IsTrue(body.Reloading);
            yield return new WaitForSeconds(EnemyBody.ReloadTime * 0.5f);
            Assert.IsFalse(body.magazine.activeSelf, "Magazin ist draußen");
            yield return new WaitForSeconds(EnemyBody.ReloadTime * 0.6f);
            Assert.IsTrue(body.magazine.activeSelf);
            Assert.IsFalse(body.Reloading);
        }
    }
}
