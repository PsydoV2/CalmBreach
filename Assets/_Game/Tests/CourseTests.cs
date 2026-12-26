using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Alles, was im Schießstand mit der Laufbahn wächst, und der Parcours.</summary>
    [Category("Parcours")]
    public sealed class CourseTests : MenuFixture
    {
        protected override bool Locked => true;

        static void Down(TargetDummy dummy) => Bone(dummy, "Brust").TakeHit(new HitInfo { Point = dummy.chest.position, Normal = Vector3.back, Direction = Vector3.forward, Damage = 1000f, ImpactFactor = 1f });

        [UnityTest]
        public IEnumerator Parcours_misst_die_Zeit_und_merkt_sich_die_beste()
        {
            var course = Object.FindAnyObjectByType<Course>();
            Player.transform.position = course.transform.position + new Vector3(0f, 0.05f, -0.9f);
            Physics.SyncTransforms();
            Look.LookAt(course.UsePoint);
            yield return Frames(3);
            Assert.AreEqual("Halten: Parcours starten", Hud.PromptText);
            for (float end = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < end;) { Player.interaction.SetInput(true); yield return null; }
            Player.interaction.SetInput(false);
            Assert.IsTrue(course.Running, "gestartet und nicht gleich wieder abgebrochen");
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.Greater(course.Seconds, 0f, "die Uhr läuft");
            course.CountShot(HitResult.None);
            Assert.Greater(course.Seconds, 1f, "daneben kostet");
            foreach (var dummy in course.groups.SelectMany(g => g.members)) Down(dummy);
            yield return Frames(3);
            Assert.IsFalse(course.Running);
            float best = Tally.File.Load().course;
            Assert.That(best, Is.InRange(1f, 10f));
            StringAssert.Contains("Neue Bestzeit", Hud.Told);
            Assert.IsTrue(Feats.Now.earned.Contains("COURSE"));
            Assert.IsTrue(course.groups.All(g => g.AliveCount == g.members.Length), "alle stehen wieder");
            Assert.IsFalse(Tally.NoteCourse(best + 5f));
            Assert.AreEqual(best, Tally.File.Load().course, 0.001f);
        }

        [UnityTest]
        public IEnumerator Einrichtung_fragt_nach_kostet_Punkte_und_steht_dann_da()
        {
            Career.Now.points = 700;
            var corner = Object.FindObjectsByType<Comfort>().Single(c => c.item == "Kaffeeecke");
            Assert.IsFalse(corner.content.activeSelf);
            CollectionAssert.AreEquivalent(Career.Comforts.Select(c => c.name), Object.FindObjectsByType<Comfort>().Select(c => c.item));
            Hud.PauseOpen = true;
            Press("laufbahn");
            Assert.IsTrue(Hud.CareerOpen);
            Press("laufbahn-einrichtung");
            Press("einrichtung-Kaffeeecke");
            Assert.AreEqual(700, Career.Now.points, "erst fragen");
            Press("einrichtung-Kaffeeecke");
            Assert.AreEqual(100, Career.Now.points);
            Assert.IsTrue(corner.content.activeSelf);
            Assert.IsFalse(Root.Q<Button>("einrichtung-Aquarium").enabledSelf, "zu teuer");
            Press("laufbahn-erfolge");
            Assert.AreEqual(Feats.All.Length, Root.Query(className: "career__row").ToList().Count);
            Press("laufbahn-zurueck");
            Assert.IsTrue(Hud.PauseOpen);
            yield return null;
        }

        [Test]
        public void Dienstgrade_steigen_mit_den_Punkten()
        {
            Assert.AreEqual(0, Career.GradeAt(0));
            Assert.AreEqual(1, Career.GradeAt(500));
            Assert.AreEqual(Career.Grades.Length - 1, Career.GradeAt(1000000));
            for (int i = 1; i < Career.Grades.Length; i++) Assert.Greater(Career.Grades[i].from, Career.Grades[i - 1].from);
        }

        [UnityTest]
        public IEnumerator Geschaffte_Einsaetze_haengen_an_der_Wand()
        {
            Assert.AreEqual(0, Object.FindAnyObjectByType<MemoryWall>().Hung);
            Records.Note(Game.HotelScene, Difficulty.Fordernd, Rank.Meisterhaft, 300f, 0.7f);
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Game.RangeScene);
            yield return null;
            Find();
            var wall = Object.FindAnyObjectByType<MemoryWall>();
            Assert.AreEqual(1, wall.Hung);
            var place = wall.places.Single(p => p.photo.activeSelf);
            Assert.AreEqual(Game.HotelScene, place.scene);
            Assert.AreSame(wall.ranks[2], place.frame[0].sharedMaterial);
        }
    }
}
