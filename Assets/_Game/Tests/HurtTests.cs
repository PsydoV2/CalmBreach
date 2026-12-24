using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Was ein Treffer mit dem Spieler und mit Gegnern macht.</summary>
    [Category("Trefferwirkung")]
    public sealed class HurtTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        static Hud Hud => Game.I.hud;

        [UnityTest]
        public IEnumerator Ein_Treffer_stoesst_den_Blick_weg_und_er_kehrt_genau_zurueck()
        {
            Feel.enemyDamage = 0f;
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Stand(0f, -9f, new Vector3(0f, 1.6f, 0f));
            yield return new WaitForSeconds(0.6f);
            foreach (var (from, name) in new[] { (Vector3.forward, "vorne"), (Vector3.right, "rechts"), (Vector3.left, "links"), (Vector3.back, "hinten") })
            {
                Game.I.fx.ClearDecals();
                var eye = Look.cam.transform;
                var start = eye.rotation;
                float before = Player.health.Value, most = 0f;
                Vector3 far = Vector3.zero;
                Player.health.Hit(eye.position + from * 6f, 15f);
                Assert.Less(Player.health.Value, before);
                float look = 0f;
                for (float t = 0f; t < 0.5f; t += Time.deltaTime)
                {
                    yield return null;
                    if (Look.Punched.magnitude > far.magnitude) far = Look.Punched;
                    most = Mathf.Max(most, Quaternion.Angle(start, eye.rotation));
                    look = Mathf.Max(look, Hud.HurtLook);
                }
                int drops = Hud.VisorDrops;
                yield return new WaitForSeconds(1.6f);
                float left = Quaternion.Angle(start, eye.rotation);
                Debug.Log($"Von {name}: Blick {most:0.0} Grad (hoch {-far.x:0.0}, rollt {far.z:0.0}), danach {left:0.00}, Bild {look:0.00} -> {Hud.HurtLook:0.00}, Spritzer {drops}, Flecken {Game.I.fx.ActiveSplats}");
                Assert.That(most, Is.InRange(2f, 9f), name);
                Assert.Less(left, 0.4f, name + ": Der Blick steht wieder, wo er war");
                Assert.Greater(look, 0.3f);
                Assert.Less(Hud.HurtLook, 0.15f, "klingt ab");
                Assert.Greater(drops, 8);
                if (from == Vector3.right) Assert.Greater(far.z, 0.5f, "kippt vom Schützen weg");
                if (from == Vector3.left) Assert.Less(far.z, -0.5f, "kippt vom Schützen weg");
                if (from == Vector3.forward) Assert.Less(far.x, -0.5f, "Kopf schlägt nach hinten");
                yield return new WaitForSeconds(4f);
                Assert.AreEqual(0, Hud.VisorDrops, "Spritzer verblassen");
            }
        }

        [UnityTest]
        public IEnumerator Abgeschaltet_bleibt_das_Bild_ruhig()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Feel.hurtPunch = Feel.hurtLook = Feel.hurtSpatter = Feel.bloodAmount = 0f;
            Player.health.Hit(Look.cam.transform.position + Vector3.forward * 5f, 15f);
            yield return new WaitForSeconds(0.1f);
            Assert.Less(Look.Punched.magnitude, 0.01f);
            Assert.AreEqual(0f, Hud.HurtLook);
            Assert.AreEqual(0, Hud.VisorDrops);
            Assert.AreEqual(0, Game.I.fx.ActiveSplats);
        }

        [UnityTest]
        public IEnumerator Gegner_kruemmen_sich_und_humpeln_nach_einem_Beintreffer()
        {
            Feel.enemyDamage = 0f;
            var enemy = Mission.enemies.First(e => e.name == "Gegner Wohnzimmer 1");
            foreach (var other in Mission.enemies) if (other != enemy) other.gameObject.SetActive(false);
            var bodyOf = enemy.body;
            Assert.IsFalse(bodyOf.Limping);
            float upright = enemy.dummy.pelvis.localPosition.y;
            var leg = Bone(enemy.dummy, "Oberschenkel links");
            leg.TakeHit(new HitInfo { Point = Center(leg), Normal = Vector3.back, Direction = Vector3.forward, Damage = 20f, ImpactFactor = 1f });
            Assert.IsTrue(enemy.Alive);
            float pain = 0f, lowest = upright, near = 10f;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                yield return null;
                pain = Mathf.Max(pain, bodyOf.Pain);
                lowest = Mathf.Min(lowest, enemy.dummy.pelvis.localPosition.y);
                near = Mathf.Min(near, Vector3.Distance(bodyOf.FrontHand, leg.transform.TransformPoint(0f, -0.1f, -0.1f)));
            }
            Debug.Log($"Schmerz {pain:0.00}, sackt {upright - lowest:0.000} m ab, Hand bis {near:0.00} m an die Wunde, Tempo {bodyOf.Stride:0.00}");
            Assert.Greater(pain, 0.95f);
            Assert.Greater(upright - lowest, 0.03f);
            Assert.Less(near, 0.12f, "Hand am Bein");
            Assert.IsTrue(bodyOf.Limping);
            Assert.Less(bodyOf.Stride, 0.9f);
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, bodyOf.Pain, 0.01f, "fängt sich wieder");
        }
    }

    [Category("Trefferbilder")]
    public sealed class HurtPictures : MotionPictures
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest, Timeout(300000)]
        public IEnumerator Bilder()
        {
            Calm();
            foreach (var other in Game.I.mission.enemies) other.enabled = false;
            var enemy = Game.I.mission.enemies.First(e => e.name == "Gegner Wohnzimmer 1");
            enemy.Post(new Vector3(-5.6f, 0f, 6.2f), 160f);
            Stand(-4.9f, 4f, new Vector3(-5.6f, 1.2f, 6.2f));
            yield return new WaitForSeconds(1f);
            foreach (var from in new[] { Vector3.forward, Vector3.right })
            {
                Player.health.Hit(Look.cam.transform.position + Look.body.rotation * from * 5f, from == Vector3.right ? 30f : 14f);
                yield return Film(0.04f, 0.15f, 0.5f, 1.6f);
                yield return new WaitForSeconds(4f);
            }

            // Verwundeter Gegner: krümmt sich, dann humpelt er
            Stand(-3.9f, 4.6f, new Vector3(-5.6f, 0.95f, 6.2f));
            enemy.body.Aiming = 1f;
            yield return new WaitForSeconds(0.6f);
            var leg = Bone(enemy.dummy, "Oberschenkel links");
            leg.TakeHit(new HitInfo { Point = Center(leg) + enemy.transform.forward * 0.09f, Normal = enemy.transform.forward, Direction = -enemy.transform.forward, Damage = 20f, ImpactFactor = 1f });
            enemy.body.Suffer(1.2f);
            yield return Film(0.1f, 0.4f, 0.7f, 1.4f);
            float next = 0f;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                enemy.transform.position += enemy.transform.forward * (0.9f * Time.deltaTime);
                if (t >= next)
                {
                    next += 0.3f;
                    yield return Tile();
                }
                yield return null;
            }
            SaveSheet("92_treffer");
        }
    }
}
