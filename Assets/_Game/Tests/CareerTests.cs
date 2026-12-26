using System;
using Object = UnityEngine.Object;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Punkte, Freischalten und Tarnfarben.</summary>
    [Category("Laufbahn")]
    public sealed class CareerTests : MenuFixture
    {
        protected override bool Locked => true;

        [Test]
        public void Jeder_Preis_gehoert_zu_etwas_das_es_gibt()
        {
            var guns = Arsenal.primaries.Concat(Arsenal.secondaries).Select(g => g.data).ToArray();
            var names = guns.Select(g => g.name).Concat(guns.SelectMany(g => g.attachments).Select(a => a.name)).ToHashSet();
            foreach (string item in Career.Priced) CollectionAssert.Contains(names, item);
            Assert.AreEqual(0, Career.PriceOf("Sturmgewehr"));
            Assert.AreEqual(0, Career.PriceOf("Pistole"));
        }

        [UnityTest]
        public IEnumerator Gesperrtes_fragt_nach_und_kostet_Punkte()
        {
            Career.Now.points = 700;
            Hud.LoadoutOpen = true;
            yield return Frames(2);
            Press("waffe-Schrotflinte");
            yield return Frames(2);
            Assert.AreEqual("Sturmgewehr", Arsenal.Loadout.primary, "erst fragen");
            Assert.AreEqual(700, Career.Now.points);
            Assert.IsTrue(Root.Q("waffe-Schrotflinte").ClassListContains("option--offered"));
            Press("waffe-Schrotflinte");
            yield return Frames(2);
            Assert.AreEqual("Schrotflinte", Arsenal.Loadout.primary);
            Assert.AreEqual(300, Career.Now.points);
            Assert.AreEqual("300", Root.Q<Label>(className: "points__count").text);

            // Zu teuer: auch ein zweiter Klick ändert nichts.
            Press("waffe-Leichtes MG");
            yield return Frames(2);
            Press("waffe-Leichtes MG");
            yield return Frames(2);
            Assert.AreEqual("Schrotflinte", Arsenal.Loadout.primary);
            Assert.AreEqual(300, Career.Now.points);
            StringAssert.Contains("fehlen noch 700", Root.Q<Label>(className: "options__info").text);

            // Freies und Gekauftes geht ohne Nachfrage, auch nach einem Neustart.
            Press("waffe-Sturmgewehr");
            yield return Frames(2);
            Career.Forget();
            Press("waffe-Schrotflinte");
            yield return Frames(2);
            Assert.AreEqual("Schrotflinte", Arsenal.Loadout.primary);
        }

        [UnityTest]
        public IEnumerator Serienteile_gehoeren_zur_Waffe()
        {
            Career.Now.points = 900;
            Assert.IsTrue(Career.Buy("Scharfschützengewehr"));
            Assert.IsFalse(Career.Owns("Großes Zielfernrohr"));
            Hud.LoadoutOpen = true;
            Press("waffe-Scharfschützengewehr");
            yield return Frames(2);
            Press("platz-Visier");
            yield return Frames(2);
            Assert.IsFalse(Root.Q("teil-Großes Zielfernrohr").ClassListContains("option--locked"));
            Press("teil-Zielfernrohr");
            yield return Frames(2);
            Press("teil-Großes Zielfernrohr");
            yield return Frames(2);
            Assert.AreEqual(0.36f, Arsenal.primary.Stats.zoom, 0.001f);
        }

        [Test]
        public void Wer_schon_gespielt_hat_behaelt_alles_und_bekommt_Punkte()
        {
            Assert.IsFalse(Career.Owns("Maschinenpistole"), "neu dabei");
            Career.File.Delete();
            Career.Forget();
            for (int i = 0; i < 3; i++) Records.Note(Game.HouseScene, Difficulty.Fordernd, Rank.Solide, 300f, 0.5f);
            Assert.IsTrue(Career.Owns("Maschinenpistole"));
            Assert.IsTrue(Career.Owns("Laser"));
            Assert.IsFalse(Career.Owns("Revolver"), "Neues schaltet jeder selbst frei");
            Assert.AreEqual(Mathf.RoundToInt(3 * 120 * 1.4f), Career.Now.points);
        }

        [UnityTest]
        public IEnumerator Tarnung_faerbt_die_Waffe_und_wird_gespeichert()
        {
            Career.Everything = true;
            foreach (var gun in Arsenal.primaries.Concat(Arsenal.secondaries))
            {
                var names = Arsenal.Loadout.PartsOf(gun.data);
                var wood = gun.data.attachments.First(a => a.name == "Tarnung Wald");
                Loadout.Choose(gun.data, names, wood);
                gun.Configure(Loadout.Resolve(gun.data, names));
                var painted = gun.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterial == wood.camo).ToArray();
                Assert.Greater(painted.Length, 0, gun.label);
                foreach (var part in painted)
                {
                    var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(mesh.vertexCount, mesh.uv.Length, $"{gun.label}: {part.name} hat Musterkoordinaten");
                }
                Loadout.Choose(gun.data, names, gun.data.attachments.First(a => a.name == "Werkslack"));
                gun.Configure(Loadout.Resolve(gun.data, names));
                Assert.IsFalse(gun.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.sharedMaterial == wood.camo), "wieder ab");
            }
            yield return null;
        }
    }

    /// <summary>Punkte nach dem Einsatz.</summary>
    [Category("Laufbahn")]
    public sealed class PayTests : MenuFixture
    {
        protected override bool Locked => true;
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Einsatz_bringt_Punkte_und_mehr_auf_hoher_Stufe()
        {
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(0, Career.Now.points);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return Until(() => Hud.ResultOpen, 5f, "Auswertung");
            int earned = Career.Now.points;
            Debug.Log($"Laufbahn: Stadthaus auf Gelassen bringt {earned} Punkte");
            Assert.That(earned, Is.InRange(200, 500));
            var labels = Root.Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(labels, "+" + earned);
            CollectionAssert.Contains(labels, "Punkte");
            int calm = Career.Worth(Mission, Rank.Solide, false);
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            Assert.Greater(Career.Worth(Mission, Rank.Solide, false), calm * 1.7f);
            Assert.AreEqual(earned, Career.File.Load().points, "steht in der Datei");
        }

        [UnityTest]
        public IEnumerator Abgebrochen_bringt_wenigstens_etwas()
        {
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < 5; i++) Fell(Mission.enemies[i].dummy);
            yield return null;
            Health.Hit(Vector3.zero, 1000f);
            yield return Until(() => Hud.ResultOpen, 4f, "Auswertung");
            Assert.AreEqual(30, Career.Now.points);
        }
    }

    /// <summary>Täglicher Einsatz und seine Regeln.</summary>
    [Category("Laufbahn")]
    public sealed class DailyTests : MenuFixture
    {
        Daily With(Rule rule) => new Daily("2026-01-01", Game.I.missions[0], Daytime.Abend, Weather.Klar, rule);

        IEnumerator Go(Rule rule)
        {
            Daily.Active = With(rule);
            yield return SceneManager.LoadSceneAsync(Game.HouseScene);
            yield return null;
            Find();
            Mission.Backup = false;
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Win()
        {
            foreach (var enemy in Mission.enemies) if (enemy.Alive) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return Until(() => Hud.ResultOpen, 5f, "Auswertung");
        }

        DailyRule Kept => Object.FindFirstObjectByType<DailyRule>();

        [Test]
        public void Jeder_Tag_ist_anders_und_fuer_alle_gleich()
        {
            var missions = Game.I.missions;
            var begin = new DateTime(2026, 12, 1);
            var days = Enumerable.Range(0, 60).Select(i => Daily.Of(begin.AddDays(i), missions)).ToArray();
            for (int i = 0; i < days.Length; i++)
            {
                var again = Daily.Of(begin.AddDays(i), missions);
                Assert.AreEqual((again.Mission, again.Rule, again.Time, again.Weather), (days[i].Mission, days[i].Rule, days[i].Time, days[i].Weather));
                if (i > 0) Assert.IsTrue(days[i].Rule != days[i - 1].Rule && days[i].Mission != days[i - 1].Mission, days[i].Day);
                if (days[i].Rule == Rule.Stromausfall) Assert.AreEqual(Daytime.Mitternacht, days[i].Time);
            }
            Assert.AreEqual(Enum.GetValues(typeof(Rule)).Length, days.Select(d => d.Rule).Distinct().Count(), "jede Regel kommt vor");
            Assert.AreEqual(missions.Length, days.Select(d => d.Mission).Distinct().Count(), "jede Karte kommt vor");
            Assert.AreEqual(4, days.Select(d => d.Time).Distinct().Count());
        }

        [UnityTest]
        public IEnumerator Auswahl_zeigt_den_Tag_und_laesst_die_eigene_Wahl_stehen()
        {
            var before = (Arsenal.Loadout.time, Arsenal.Loadout.weather, Arsenal.Loadout.mission);
            Hud.MissionsOpen = true;
            yield return Frames(2);
            Press("einsatz-taeglich");
            yield return Frames(2);
            var today = Daily.Of(DateTime.Now, Game.I.missions);
            Assert.IsTrue(Root.Q("einsatz-taeglich").ClassListContains("pick--on"));
            Assert.IsFalse(Root.Q("einsatz-0").ClassListContains("pick--on"));
            var labels = Root.Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.IsTrue(labels.Any(l => l.StartsWith(Daily.NameOf(today.Rule) + ":")), "Regel wird erklärt");
            Assert.AreEqual(before, (Arsenal.Loadout.time, Arsenal.Loadout.weather, Arsenal.Loadout.mission));
            Press("einsatz-1");
            yield return Frames(2);
            Assert.IsFalse(Root.Q("einsatz-taeglich").ClassListContains("pick--on"));
        }

        [UnityTest]
        public IEnumerator Zweitwaffe_ohne_Granaten_ohne_Fokus()
        {
            yield return Go(Rule.NurZweitwaffe);
            Assert.AreEqual(1, Arsenal.Slot);
            Arsenal.Select(0);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(1, Arsenal.Slot, "bleibt am Heli");
            Arsenal.Cycle(-1);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(2, Arsenal.Slot);
            Arsenal.Cycle(1);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(1, Arsenal.Slot);

            yield return Go(Rule.OhneGranaten);
            Assert.AreEqual(0, Arsenal.grenades.Frags + Arsenal.grenades.Flashes + Arsenal.grenades.Smokes);
            foreach (var kind in new[] { GrenadeKind.Splitter, GrenadeKind.Blend, GrenadeKind.Gas }) Assert.AreEqual(0, Arsenal.launcher.Loaded(kind) + Arsenal.launcher.Reserve(kind), "auch der Werfer ist leer");

            yield return Go(Rule.OhneFokus);
            Game.I.clock.ToggleFocus();
            Assert.IsFalse(Game.I.clock.FocusOn);
        }

        [UnityTest]
        public IEnumerator Stromausfall_haelt_die_ganze_Mission()
        {
            yield return Go(Rule.Stromausfall);
            Assert.AreEqual(Daytime.Mitternacht, Mission.sky.Time);
            Assert.IsFalse(Mission.sky.Power);
            Assert.IsFalse(Object.FindFirstObjectByType<FuseBox>().Ready);
        }

        [UnityTest]
        public IEnumerator Alarm_bricht_die_Regel_erst_nach_ein_paar_Sekunden()
        {
            yield return Go(Rule.OhneAlarm);
            Kept.Called(Mission.enemies[0]);
            yield return new WaitForSeconds(DailyRule.AlarmTime * 0.5f);
            Fell(Mission.enemies[0].dummy);
            yield return new WaitForSeconds(DailyRule.AlarmTime * 0.7f);
            Assert.IsFalse(Kept.Failed, "rechtzeitig zum Schweigen gebracht");
            Kept.Called(Mission.enemies[1]);
            yield return new WaitForSeconds(DailyRule.AlarmTime + 0.3f);
            Assert.IsTrue(Kept.Failed);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "der Einsatz geht weiter");
        }

        [UnityTest]
        public IEnumerator Zuschlag_gibt_es_einmal_am_Tag_und_nur_mit_Regel()
        {
            yield return Go(Rule.Unversehrt);
            yield return Win();
            Assert.AreEqual("2026-01-01", Career.Now.lastDaily);
            int first = Career.Now.points;
            CollectionAssert.Contains(Root.Query<Label>().ToList().Select(l => l.text).ToList(), "+" + Career.BonusOf(Mission.Level));
            yield return Go(Rule.Unversehrt);
            yield return Win();
            Assert.Less(Career.Now.points - first, first - Career.BonusOf(Difficulty.Gelassen) + 1, "kein zweiter Zuschlag");

            Career.Now.lastDaily = "";
            yield return Go(Rule.RuhigeHand);
            for (int i = 0; i < 5; i++) Mission.CountShot(HitResult.None);
            yield return Win();
            Assert.IsTrue(Kept.Failed);
            Assert.AreEqual("", Career.Now.lastDaily, "Regel gebrochen, morgen wieder");
        }

        [UnityTest]
        public IEnumerator Zurueck_im_Schiessstand_ist_der_Tag_vorbei()
        {
            yield return Go(Rule.NurZweitwaffe);
            yield return SceneManager.LoadSceneAsync(Game.RangeScene);
            yield return null;
            Find();
            Assert.IsNull(Daily.Active);
            Arsenal.Select(0);
            Assert.IsFalse(Arsenal.Barred(0));
        }
    }

    /// <summary>Die Namen der Tarnungen passen auf ihre Kacheln, ohne mitten im Wort umzubrechen.</summary>
    [Category("Laufbahn")]
    public sealed class CamoNames : MenuFixture
    {
        [UnityTest]
        public IEnumerator Kein_Name_bricht_mitten_im_Wort([Values(Tongue.Deutsch, Tongue.English)] Tongue tongue)
        {
            Settings.Speak(tongue);
            Career.Everything = true;
            // Das Testfenster ist 4:3, gemessen wird im üblichen Breitbild.
            var screen = new RenderTexture(Width, Height, 24);
            var panel = Hud.GetComponent<UIDocument>().panelSettings;
            panel.targetTexture = screen;
            Hud.LoadoutOpen = true;
            yield return Frames(3);
            Press("platz-Tarnung");
            yield return Frames(3);
            var broken = new System.Collections.Generic.List<string>();
            var tiles = Root.Query(className: "option--small").ToList().Select(t => t.name).ToList();
            Assert.Greater(tiles.Count, 8);
            foreach (string tile in tiles)
            {
                Press(tile);
                yield return Frames(3);
                var label = Root.Q(tile).Q<Label>(className: "option__name");
                foreach (string word in label.text.Split(' '))
                {
                    float width = label.MeasureTextSize(word, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
                    if (width > label.contentRect.width + 0.5f) broken.Add($"{word}: {width:0} auf {label.contentRect.width:0}");
                }
            }
            panel.targetTexture = null;
            Object.Destroy(screen);
            Assert.IsEmpty(broken, string.Join(", ", broken));
        }
    }

    [Category("Laufbahnbilder")]
    public sealed class CareerPictures : MenuFixture
    {
        protected override bool Locked => true;

        [UnityTest]
        public IEnumerator Menues()
        {
            Career.Now.points = 640;
            Hud.LoadoutOpen = true;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("l1_ausruestung_gesperrt");
            Press("waffe-Schrotflinte");
            yield return Capture("l2_nachfrage");
            Press("platz-Tarnung");
            yield return Capture("l3_tarnung");
            Career.Everything = true;
            int number = 4;
            foreach (var (gun, camo) in new[] { ("Sturmgewehr", "Tarnung Wald"), ("Maschinenpistole", "Tarnung Nachtblau"), ("Präzisionsgewehr", "Tarnung Winter"), ("Schrotflinte", "Tarnung Abendrot"), ("Scharfschützengewehr", "Tarnung Wüste"), ("Leichtes MG", "Tarnung Stadt") })
            {
                Press("waffe-" + gun);
                yield return Frames(2);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture($"l{number}_{gun}");
                Press("teil-" + camo);
                yield return Frames(2);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture($"l{number++}_{gun}_tarnung");
            }
            Press("reiter-1");
            yield return Frames(2);
            Press("waffe-Revolver");
            yield return Frames(2);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("l10_revolver");
            Press("teil-Tarnung Abendrot");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("l11_revolver_tarnung");
            Hud.LoadoutOpen = false;
            Hud.MissionsOpen = true;
            Press("einsatz-taeglich");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("l12_taeglich");
            Assert.Pass();
        }
    }
}
