using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Blut")]
    public sealed class BloodTests : MissionFixture
    {
        static FxDirector Fx => Game.I.fx;

        static void Hit(TargetDummy dummy, string bone, Vector3 way, float damage) =>
            Bone(dummy, bone).TakeHit(new HitInfo { Point = Center(Bone(dummy, bone)) - way * 0.12f, Normal = -way, Direction = way, Damage = damage, ImpactFactor = 1f });

        TargetDummy Ready()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            Fx.ClearDecals();
            return Groups[0].members[0];
        }

        [UnityTest]
        public IEnumerator Tropfen_landen_nach_und_nach_und_ziehen_sich_in_die_Laenge()
        {
            var dummy = Ready();
            Hit(dummy, "Brust", Vector3.forward, 45f);
            Assert.IsTrue(dummy.Alive);
            Assert.AreEqual(2, Fx.ActiveWounds, "Einschuss und Austritt");
            yield return null;
            int early = Fx.ActiveSplats;
            yield return new WaitForSeconds(1.2f);
            int late = Fx.ActiveSplats;
            Debug.Log($"Flecken sofort {early}, nach 1,2 s {late}");
            Assert.Greater(late, early + 4, "Tropfen brauchen ihre Zeit");
            dummy.StandUp();
            Assert.AreEqual(0, Fx.ActiveWounds);

            // Flach über den Boden gesprüht
            Fx.ClearDecals();
            Fx.Blood(new Vector3(0f, 0.5f, 5f), new Vector3(0f, -0.35f, 1f).normalized, 1f);
            yield return new WaitForSeconds(1f);
            Debug.Log($"Schräg gesprüht: {Fx.LongestStretch:0.0}-mal so lang wie breit");
            Assert.Greater(Fx.LongestStretch, 2f, "schräger Einschlag");
        }

        [UnityTest]
        public IEnumerator An_der_Wand_laeuft_es_herunter_und_verschwindet_mit_ihr()
        {
            Ready();
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
            var shape = wall.GetComponent<Collider>().bounds;
            var at = new Vector3(shape.center.x + 0.4f, 1.6f, shape.min.z - 0.7f);
            for (int i = 0; i < 4; i++) Fx.Blood(at, Vector3.forward, 1.3f);
            yield return new WaitForSeconds(2f);
            Debug.Log($"Rinnsale {Fx.ActiveRuns}, Flecken {Fx.ActiveSplats}");
            Assert.Greater(Fx.ActiveRuns, 2);
            Fx.ClearOn(wall);
            Assert.AreEqual(0, Fx.ActiveRuns);
        }

        [UnityTest]
        public IEnumerator Verwundete_hinterlassen_eine_Spur()
        {
            var dummy = Ready();
            Hit(dummy, "Oberschenkel links", Vector3.forward, 10f);
            Assert.IsTrue(dummy.Alive);
            yield return new WaitForSeconds(1.3f);
            int before = Fx.ActiveSplats;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                dummy.transform.position += Vector3.back * (1.4f * Time.deltaTime);
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"Spur: {Fx.ActiveSplats - before} Tropfen auf 2,8 m");
            Assert.That(Fx.ActiveSplats - before, Is.InRange(3, 14));
        }

        [UnityTest]
        public IEnumerator Unter_Toten_waechst_eine_Lache()
        {
            var dummy = Ready();
            Hit(dummy, "Brust", Vector3.forward, 1000f);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0, Fx.ActivePools);
            yield return new WaitForSeconds(4f);
            Debug.Log($"Lachen {Fx.ActivePools}");
            Assert.That(Fx.ActivePools, Is.InRange(1, 3));
            Fx.ClearDecals();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Fx.ActivePools + Fx.ActiveSplats + Fx.ActiveRuns + Fx.ActiveWounds);
        }

        [UnityTest]
        public IEnumerator Blutmenge_null_schaltet_alles_ab()
        {
            var dummy = Ready();
            Game.I.feel.bloodAmount = 0f;
            Hit(dummy, "Brust", Vector3.forward, 10f);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                dummy.transform.position += Vector3.back * Time.deltaTime;
                yield return null;
            }
            Hit(dummy, "Brust", Vector3.forward, 1000f);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0, Fx.ActivePools + Fx.ActiveSplats + Fx.ActiveRuns + Fx.ActiveWounds);
        }
    }

    [Category("Blutbilder")]
    public sealed class BloodPictures : MotionPictures
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Bilder()
        {
            Player.enabled = false;
            Game.I.hud.enabled = false;
            var dummy = Groups[0].members[0];
            var home = dummy.transform.position;
            void Shot(string bone, Vector3 way, float damage) => Bone(dummy, bone).TakeHit(new HitInfo { Point = Center(Bone(dummy, bone)) - way * 0.12f, Normal = -way, Direction = way, Damage = damage, ImpactFactor = 1f });

            // Treffer vor der Wand
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten").GetComponent<Collider>().bounds;
            dummy.transform.position = new Vector3(wall.center.x + 0.3f, home.y, wall.min.z - 0.9f);
            var at = dummy.transform.position;
            foreach (var other in Groups[0].members) if (other != dummy) other.gameObject.SetActive(false);
            Stand(at.x - 1.6f, at.z - 1.5f, at + new Vector3(0.25f, 1.05f, 0.3f));
            Arsenal.Stowed = true;
            yield return new WaitForSeconds(0.7f);
            Shot("Brust", Vector3.forward, 45f);
            yield return Film(0.03f, 0.08f, 0.16f, 0.4f);
            Shot("Kopf", (Vector3.forward + Vector3.right * 0.3f).normalized, 1000f);
            yield return Film(0.05f, 0.5f, 3f, 9f);

            // Spur eines Verwundeten
            dummy.StandUp();
            Game.I.fx.ClearDecals();
            dummy.transform.position = home + Vector3.back * 0.2f;
            Stand(home.x + 1.7f, home.z - 3.4f, home + new Vector3(0f, 0.3f, -0.6f));
            yield return new WaitForSeconds(0.6f);
            Shot("Oberschenkel links", Vector3.right, 10f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                dummy.transform.position += Vector3.back * (0.9f * Time.deltaTime);
                yield return null;
            }
            yield return Film(0.2f);
            Shot("Brust", (Vector3.forward + Vector3.down * 0.2f).normalized, 1000f);
            yield return Film(1f, 5f, 11f);
            SaveSheet("91_blut");
        }
    }
}
