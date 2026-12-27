using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Was wie ein Loch aussieht, ist auch für Granaten eins.</summary>
    [Category("Durchwurf")]
    public sealed class HoleThrowTests : MissionFixture
    {
        static PerforatedPanel Wall => Object.FindObjectsByType<PerforatedPanel>(FindObjectsSortMode.None).First(p => p.name == "Trockenbau hinten");
        static readonly Vector3 Middle = new Vector3(-0.35f, 1.45f, 13.4f);

        /// <summary>Wirft genau auf die Mitte und sagt, wie weit die Granate hinter die Wand kam.</summary>
        IEnumerator Throw(float away, System.Action<float> done)
        {
            Stand(Middle.x, Middle.z - away, Middle);
            yield return null;
            Arsenal.grenades.Refill(3, 0);
            Arsenal.grenades.Prepare(GrenadeKind.Splitter);
            Arsenal.grenades.Throw(GrenadeKind.Splitter);
            yield return Until(() => Object.FindObjectsByType<Grenade>(FindObjectsSortMode.None).Any(g => g.isActiveAndEnabled), 3f, "Granate ist unterwegs");
            var grenade = Object.FindObjectsByType<Grenade>(FindObjectsSortMode.None).First(g => g.isActiveAndEnabled);
            float far = float.MinValue, end = Time.time + 1.2f;
            while (grenade != null && Time.time < end) { far = Mathf.Max(far, grenade.transform.position.z - Middle.z); yield return null; }
            if (grenade != null) Object.Destroy(grenade.gameObject);
            yield return new WaitForSeconds(0.6f);
            done(far);
        }

        [UnityTest]
        public IEnumerator Granate_fliegt_durch_das_Loch_und_prallt_sonst_ab()
        {
            float far = 0f;
            yield return Throw(2.4f, f => far = f);
            Assert.Less(far, 0f, "die heile Wand hält sie auf");
            foreach (float hole in new[] { 0.45f, 0.22f })
            {
                Wall.Repair();
                Wall.Punch(Middle, Vector3.forward, hole, out _);
                foreach (float away in new[] { 0.7f, 1.6f, 2.8f })
                {
                    yield return Throw(away, f => far = f);
                    Assert.Greater(far, 0.4f, $"durch ein Loch mit {hole} m Radius aus {away} m");
                }
            }
            Wall.Repair();
            Wall.Punch(Middle, Vector3.forward, 0.02f, out _);
            yield return Throw(2.4f, f => far = f);
            Assert.Less(far, 0f, "durch ein Einschussloch passt sie nicht");
        }
    }

    /// <summary>Offene Türen stehen nie im Weg.</summary>
    [Category("Tuerweg")]
    public sealed class DoorwayTests : MissionFixture
    {
        protected override string Scene => Game.HotelScene;

        IEnumerator Walk(Vector3 from, Vector3 to, float seconds, System.Action<bool, float> done, Door door)
        {
            Player.motor.enabled = false;
            Player.transform.position = from + Vector3.up * 0.05f;
            Physics.SyncTransforms();
            Player.motor.enabled = true;
            var way = Flat(to - from).normalized;
            Look.LookAt(from + way * 5f + Vector3.up * 1.68f);
            yield return null;
            var body = Player.GetComponentInChildren<CharacterController>();
            float end = Time.time + seconds;
            int frames = 0, inside = 0;
            while (Time.time < end && Vector3.Dot(Player.transform.position - to, way) < 0f)
            {
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
                frames++;
                var feet = Player.transform.position;
                if (Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.3f, body.radius * 0.8f, 1 << Layers.Ajar, QueryTriggerInteraction.Ignore)) inside++;
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            done(Vector3.Dot(Player.transform.position - to, way) >= -0.1f, inside / (float)Mathf.Max(1, frames));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Durch_jede_offene_Tuer_kommt_man_auf_Anhieb()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
            var stuck = new List<string>();
            float worst = 0f, sum = 0f;
            int walked = 0;
            foreach (var door in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
            {
                var frame = door.transform.parent;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 from = frame.TransformPoint(0f, 0f, -side * 1.3f), to = frame.TransformPoint(0f, 0f, side * 1.2f);
                    if (!NavMesh.SamplePosition(from, out var a, 0.12f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 0.12f, NavMesh.AllAreas)) continue;
                    foreach (bool towards in new[] { false, true })
                    {
                        door.Close();
                        // towards: Die Tür kommt dem Spieler entgegen, so wie wenn ein Gegner sie von drüben geöffnet hat.
                        door.Use(frame.forward * (towards ? -side : side), true);
                        yield return new WaitForSeconds(0.7f);
                        bool through = false;
                        float share = 0f;
                        yield return Walk(a.position, b.position, 2.6f, (t, s) => { through = t; share = s; }, door);
                        walked++;
                        sum += share;
                        worst = Mathf.Max(worst, share);
                        if (!through) stuck.Add($"{door.transform.position:0.0} {(towards ? "entgegen" : "weg")}, steht bei {Player.transform.position:0.00}");
                    }
                }
                door.Close();
            }
            Debug.Log($"Türen: {walked} Durchgänge, im Mittel {sum / walked * 100f:0.0} % der Zeit im Blatt, höchstens {worst * 100f:0} %");
            Assert.Greater(walked, 20);
            Assert.IsEmpty(stuck, string.Join("\n", stuck));
            Assert.Less(sum / walked, 0.03f, "das Blatt weicht aus, statt durch den Körper zu gehen");
        }

        [UnityTest]
        public IEnumerator Geschlossene_Tuer_haelt_auf_und_schliesst_nicht_durch_den_Spieler()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var door = Object.FindObjectsByType<Door>(FindObjectsSortMode.None).First(d => NavMesh.SamplePosition(d.transform.parent.TransformPoint(0f, 0f, -1.3f), out _, 0.12f, NavMesh.AllAreas) && NavMesh.SamplePosition(d.transform.parent.TransformPoint(0f, 0f, 1.2f), out _, 0.12f, NavMesh.AllAreas));
            var frame = door.transform.parent;
            Vector3 from = frame.TransformPoint(0f, 0f, -1.3f), to = frame.TransformPoint(0f, 0f, 1.2f);
            bool through = true;
            yield return Walk(from, to, 1.5f, (t, _) => through = t, door);
            Assert.IsFalse(through, "zu ist zu");

            door.Use(frame.forward, true);
            yield return new WaitForSeconds(0.8f);
            yield return Walk(from, frame.position + frame.forward * 0.05f, 2f, (_, _) => { }, door);
            door.Use(frame.forward, true);
            yield return new WaitForSeconds(1f);
            Assert.Greater(Mathf.Abs(door.Angle), 15f, "sie lehnt am Spieler");
            yield return Walk(Player.transform.position, to, 2f, (t, _) => through = t, door);
            Assert.IsTrue(through, "er kommt trotzdem heraus");
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(0f, door.Angle, 0.5f, "danach fällt sie zu");
            Assert.AreEqual(0, door.leaf.gameObject.layer, "und hält wieder auf");
        }
    }

    /// <summary>Niemand muss am Ende lange suchen.</summary>
    [Category("Uebersicht")]
    public sealed class LeadTests : OverviewFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Wegweiser_zeigen_im_gesicherten_Haus_alles_Offene()
        {
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Player.enabled = true;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, Hud.Leads.Alpha, "ohne Taste nichts");
            Hud.ShowOverview(true);
            yield return new WaitForSeconds(0.5f);
            int near = Mission.hostages.Count(h => Vector3.Distance(Mission.Eye, h.UsePoint) < Feel.leadReach) + Object.FindObjectsByType<Evidence>(FindObjectsSortMode.None).Count(e => Vector3.Distance(Mission.Eye, e.UsePoint) < Feel.leadReach);
            Assert.AreEqual(near, Hud.Leads.Count, "solange Gegner da sind, nur die Nähe");
            yield return new WaitForSeconds(4f);

            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(Hud.Leads.Alpha, 0.95f, "kommt von selbst");
            Assert.AreEqual(6, Hud.Leads.Count, string.Join("; ", Hud.Leads.Texts));
            StringAssert.Contains("Kein Widerstand mehr", Hud.Told);
            Stand(0f, 3f, new Vector3(0f, 1.7f, 12f));
            yield return new WaitForSeconds(0.4f);
            yield return Capture("t2_wegweiser");
            Debug.Log(string.Join("; ", Hud.Leads.Texts));

            Feel.leadPause = 2f;
            yield return new WaitForSeconds(9f);
            Assert.AreEqual(0f, Hud.Leads.Alpha, 0.02f, "bleibt nicht dauernd stehen");
            yield return Until(() => Hud.Leads.Alpha > 0.5f, 4f, "erinnert wieder");
            Object.FindObjectsByType<Evidence>(FindObjectsSortMode.None)[0].Use(2f);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, Hud.Leads.Count, "Gefundenes verschwindet");
        }
    }
}
