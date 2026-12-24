using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Körper brechen zusammen, statt wie Bretter wegzufliegen.</summary>
    [Category("Ragdoll")]
    public sealed class RagdollTests : MissionFixture
    {
        static void Hit(TargetDummy dummy, string bone, Vector3 way, float impact = 1f, bool blast = false) =>
            Bone(dummy, bone).TakeHit(new HitInfo { Point = Center(Bone(dummy, bone)) - way * 0.1f, Normal = -way, Direction = way, Damage = 1000f, ImpactFactor = impact, Blast = blast });

        static float Spin(TargetDummy dummy) => dummy.bones.Max(b => b.body.angularVelocity.magnitude);

        [UnityTest]
        public IEnumerator Er_sackt_zusammen_und_bleibt_nah_liegen()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            var wrong = new System.Collections.Generic.List<string>();
            void Check(bool good, string what) { if (!good) wrong.Add(what); }
            foreach (string bone in new[] { "Brust", "Kopf", "Becken", "Oberschenkel links", "Oberarm rechts" })
            {
                var dummy = Groups[0].members[0];
                var before = dummy.MassCenter;
                Hit(dummy, bone, Vector3.forward);
                float top = before.y, down = -1f, kneeBend = 0f;
                for (float t = 0f; t < 2.4f; t += Time.deltaTime)
                {
                    yield return null;
                    top = Mathf.Max(top, dummy.MassCenter.y);
                    if (down < 0f && dummy.MassCenter.y < 0.4f) down = t;
                    if (t < 0.6f) kneeBend = Mathf.Max(kneeBend, -Bend(dummy, "Unterschenkel links"), -Bend(dummy, "Unterschenkel rechts"));
                }
                // Ruhig heißt: eine Drittelsekunde lang dreht sich nichts mehr.
                float calm = 0f, rest = 2.4f;
                for (; calm < 0.3f && rest < 4.5f; rest += Time.deltaTime)
                {
                    calm = Spin(dummy) < 1.5f ? calm + Time.deltaTime : 0f;
                    yield return null;
                }
                var moved = Flat(dummy.MassCenter - before);
                Debug.Log($"{bone}: {moved.z:0.00} m weit, höchstens {top - before.y:0.00} m gehoben, am Boden nach {down:0.00} s, Knie {kneeBend:0} Grad, ruhig nach {rest:0.0} s, Drehung am Ende {Spin(dummy):0.0} ({dummy.bones.OrderByDescending(b => b.body.angularVelocity.magnitude).First().name}), Knie über Becken {Bone(dummy, "Unterschenkel links").transform.position.y - dummy.pelvis.position.y:0.00}/{Bone(dummy, "Unterschenkel rechts").transform.position.y - dummy.pelvis.position.y:0.00}");
                Check(top - before.y < 0.06f, bone + " hebt nicht ab");
                Check(down > 0.35f && down < 1.6f, bone + " fällt in natürlicher Zeit");
                Check(moved.magnitude < 1.5f, bone + " fliegt nicht weg");
                Check(kneeBend > 25f, bone + " Knie geben nach");
                Check(rest < 3.6f, bone + " kommt zur Ruhe");
                foreach (var part in dummy.bones) Assert.Greater(part.transform.position.y, -0.1f, part.name + " fällt nicht durch den Boden");
                dummy.StandUp();
                yield return new WaitForSeconds(0.5f);
                Assert.IsTrue(dummy.bones.All(b => b.body.isKinematic));
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }

        /// <summary>Beugung um die Querachse: vor ist positiv bei Hüfte und Ellbogen, negativ bei Rumpf und Knie.</summary>
        static float Bend(TargetDummy dummy, string bone)
        {
            var part = Bone(dummy, bone).transform;
            float x = (Quaternion.Inverse(part.parent.rotation) * part.rotation * Vector3.up is Vector3 up) ? Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg : 0f;
            return x;
        }

        [UnityTest]
        public IEnumerator Gelenke_bleiben_in_ihren_Grenzen()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            var wrong = new System.Collections.Generic.List<string>();
            foreach (string bone in new[] { "Kopf", "Brust", "Becken" })
            {
                var dummy = Groups[0].members[0];
                Hit(dummy, bone, Vector3.forward);
                float next = 0f;
                for (float t = 0f; t < 1.6f; t += Time.deltaTime)
                {
                    yield return null;
                    float torso = Bend(dummy, "Brust"), hipL = Bend(dummy, "Oberschenkel links"), hipR = Bend(dummy, "Oberschenkel rechts");
                    float kneeL = Bend(dummy, "Unterschenkel links"), kneeR = Bend(dummy, "Unterschenkel rechts");
                    if (t >= next)
                    {
                        next += 0.1f;
                        Debug.Log($"WINKEL {bone} {t:0.00}: Rumpf {torso:0} Hüfte {hipL:0}/{hipR:0} Knie {kneeL:0}/{kneeR:0} Becken {Vector3.Angle(dummy.pelvis.up, Vector3.up):0}, Höhe {dummy.pelvis.position.y:0.00}");
                    }
                    if (torso > 30f || torso < -65f) wrong.Add($"{bone} Rumpf {torso:0}");
                    if (Mathf.Min(hipL, hipR) < -30f) wrong.Add($"{bone} Hüfte {hipL:0}/{hipR:0}");
                    if (Mathf.Max(kneeL, kneeR) > 20f) wrong.Add($"{bone} Knie {kneeL:0}/{kneeR:0}");
                }
                dummy.StandUp();
                yield return new WaitForSeconds(0.5f);
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong.Distinct().Take(12)));
        }

        [UnityTest]
        public IEnumerator Schrot_und_Druckwelle_werfen_weiter_als_eine_Kugel()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            var dummy = Groups[0].members[0];
            var way = new float[3];
            for (int i = 0; i < 3; i++)
            {
                var before = dummy.MassCenter;
                if (i == 2) Hit(dummy, "Brust", (Vector3.forward + Vector3.up * 0.4f).normalized, 1.6f, true);
                else Hit(dummy, "Brust", Vector3.forward, i == 0 ? 0.8f : 1.35f);
                yield return new WaitForSeconds(1.6f);
                way[i] = Flat(dummy.MassCenter - before).magnitude;
                dummy.StandUp();
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log($"Pistole {way[0]:0.00} m, Schrot {way[1]:0.00} m, Granate {way[2]:0.00} m");
            Assert.Greater(way[2], way[0] * 2f);
            Assert.Less(way[2], 7f);
        }

        [UnityTest]
        public IEnumerator Wer_laeuft_faellt_in_Laufrichtung_weiter()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            var dummy = Groups[0].members[0];
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                dummy.transform.position += Vector3.right * (3f * Time.deltaTime);
                yield return null;
            }
            var before = dummy.MassCenter;
            Hit(dummy, "Kopf", Vector3.forward);
            yield return new WaitForSeconds(1.5f);
            float ran = dummy.MassCenter.x - before.x;
            Debug.Log($"Im Lauf getroffen: {ran:0.00} m weiter");
            Assert.Greater(ran, 0.5f);
        }

        [UnityTest]
        public IEnumerator Liegende_ruehren_sich_nur_leicht_bei_weiteren_Treffern()
        {
            Stand(0f, 3f, new Vector3(0f, 1.5f, 10f));
            var dummy = Groups[0].members[0];
            Hit(dummy, "Brust", Vector3.forward);
            yield return new WaitForSeconds(2.5f);
            int stirred = 0;
            foreach (string bone in new[] { "Unterarm links", "Unterarm rechts", "Unterschenkel links", "Unterschenkel rechts", "Kopf" })
            {
                var before = dummy.MassCenter;
                var part = Center(Bone(dummy, bone));
                Hit(dummy, bone, Vector3.right);
                float most = 0f;
                for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                {
                    yield return null;
                    most = Mathf.Max(most, Vector3.Distance(part, Center(Bone(dummy, bone))));
                }
                float shift = Vector3.Distance(before, dummy.MassCenter);
                Debug.Log($"Nachtreffer {bone}: bewegt sich {most:0.000} m, Körper {shift:0.000} m");
                if (most > 0.03f) stirred++;
                Assert.Less(shift, 0.5f, bone);
            }
            // Was unter dem Körper liegt, rührt sich kaum. Der Rest muss zucken.
            Assert.GreaterOrEqual(stirred, 3);
        }
    }

    [Category("Ragdollbilder")]
    public sealed class RagdollPictures : MotionPictures
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Bilder()
        {
            Player.enabled = false;
            Game.I.hud.enabled = false;
            var dummy = Groups[0].members[0];
            var at = dummy.transform.position;
            foreach (string bone in new[] { "Brust", "Kopf", "Oberschenkel links", "Becken" })
            {
                Stand(at.x + 1.7f, at.z - 2.6f, at + new Vector3(-0.1f, 0.65f, 0.4f));
                Arsenal.Stowed = true;
                yield return new WaitForSeconds(0.6f);
                bool side = bone == "Oberschenkel links";
                var way = side ? Vector3.right : Vector3.forward;
                Bone(dummy, bone).TakeHit(new HitInfo { Point = Center(Bone(dummy, bone)) - way * 0.12f, Normal = -way, Direction = way, Damage = 1000f, ImpactFactor = 1f });
                yield return Film(0.05f, 0.25f, 0.5f, 0.8f, 1.2f, 2.5f);
                dummy.StandUp();
                Game.I.fx.ClearDecals();
            }
            SaveSheet("90_ragdoll");
        }
    }
}
