using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Jeder Startplatz: frei, erreichbar, und niemand entdeckt den Spieler dort von selbst.</summary>
    public abstract class StartFixture : MissionFixture
    {
        protected override bool Wired => true;

        [UnityTest]
        public IEnumerator Jeder_Startplatz_ist_frei_erreichbar_und_ruhig()
        {
            var info = Mission.info;
            Assert.AreEqual(3, info.starts.Length);
            Assert.AreEqual(info.floors, info.plans.Length);
            Assert.IsTrue(info.plans.All(p => p != null));
            Assert.Greater(info.entrances.Length, 1, "Eingänge auf dem Grundriss");
            foreach (var start in info.starts) Assert.IsTrue(info.grounds.Contains(new Vector2(start.position.x, start.position.z)), start.name + " liegt auf dem Grundriss");
            var vehicle = info.starts[0].position;
            foreach (var start in info.starts.Skip(1))
            {
                var loadout = LoadoutStore.Load();
                loadout.start = start.name;
                loadout.difficulty = Difficulty.Meisterlich;
                LoadoutStore.Save(loadout);
                Mission.Arrive = true;
                yield return SceneManager.LoadSceneAsync(Scene);
                yield return null;
                Find();
                Time.timeScale = 1f;
                Assert.IsFalse(Mission.Arriving, "kein Anflug auf der anderen Seite");
                Assert.Less(Vector3.Distance(Player.transform.position, start.position), 0.3f, start.name);
                Assert.Less(Vector3.Distance(Mission.Exit, vehicle), 0.3f, "das Fahrzeug bleibt, wo es ist");
                Assert.IsFalse(Physics.CheckCapsule(start.position + Vector3.up * 0.5f, start.position + Vector3.up * 1.6f, 0.4f, Layers.ShotMask, QueryTriggerInteraction.Ignore), start.name + " ist verstellt");
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.SamplePosition(start.position, out var from, 1f, NavMesh.AllAreas) && NavMesh.SamplePosition(vehicle, out var to, 1.5f, NavMesh.AllAreas) && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path), start.name);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, start.name + " bis zum Fahrzeug");
                for (float end = Time.time + 6f; Time.time < end;)
                {
                    var alert = Mission.enemies.FirstOrDefault(e => e.isActiveAndEnabled && (e.Mood == Mood.Kampf || e.Awareness > 0.9f));
                    Assert.IsNull(alert, $"{alert?.name} entdeckt den Spieler am Startplatz {start.name}");
                    yield return null;
                }
                Assert.IsFalse(Mission.Underway, "wer dort steht, ist noch nicht aufgebrochen");
            }
        }
    }

    [Category("Start")] public sealed class HouseStartTests : StartFixture { protected override string Scene => Game.HouseScene; }
    [Category("Start")] public sealed class OfficeStartTests : StartFixture { protected override string Scene => Game.OfficeScene; }
    [Category("Start2")] public sealed class HotelStartTests : StartFixture { protected override string Scene => Game.HotelScene; }
    [Category("Start2")] public sealed class WarehouseStartTests : StartFixture { protected override string Scene => Game.WarehouseScene; }
    [Category("Start3")] public sealed class InstituteStartTests : StartFixture { protected override string Scene => Game.InstituteScene; }

    /// <summary>Grundriss und Wahl des Startplatzes in der Einsatzauswahl.</summary>
    [Category("Start3")]
    public sealed class PlanTests : MenuFixture
    {
        [UnityTest]
        public IEnumerator Grundriss_zeigt_die_Etagen_und_waehlt_den_Startplatz()
        {
            Hud.MissionsOpen = true;
            yield return Frames(3);
            for (int i = 0; i < Game.I.missions.Length; i++)
            {
                Press("einsatz-" + i);
                if (i == 0) Press("grundriss");
                yield return Frames(3);
                Assert.AreEqual(Game.I.missions[i].floors, Root.Query(className: "plan__sheet").ToList().Count, Game.I.missions[i].displayName);
                Press("plan-start-2");
                yield return Frames(3);
                Assert.AreEqual(Game.I.missions[i].starts[2].name, Arsenal.Loadout.start);
                Assert.IsTrue(Root.Q("start-2").ClassListContains("mission__level--on"));
                Assert.IsTrue(Root.Q("plan-start-2").ClassListContains("plan__start--on"));
                yield return Capture("grundriss_" + i);
            }
            Press("einsatz-0");
            Assert.AreEqual("", Arsenal.Loadout.start, "andere Karte, wieder am Fahrzeug");
            Press("grundriss");
            yield return Frames(2);
            Assert.AreEqual(DisplayStyle.None, Root.Q(className: "plan").resolvedStyle.display);
        }
    }
}
