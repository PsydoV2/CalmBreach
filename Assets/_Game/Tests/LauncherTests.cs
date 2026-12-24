using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Granatwerfer am Schießstand: Bogen, Munitionsarten, Trommel, Nachladen.</summary>
    [Category("Werfer")]
    public sealed class LauncherTests : RangeFixture
    {
        Launcher Launcher => Arsenal.launcher;

        IEnumerator Take()
        {
            Arsenal.Loadout.special = SpecialKind.Granatwerfer;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(Launcher, Arsenal.Current);
            Assert.IsTrue(Launcher.Ready);
        }

        IEnumerator Pull()
        {
            Launcher.SetTrigger(true, true);
            yield return null;
            Launcher.SetTrigger(false, false);
        }

        void Stand(Vector3 at, Vector3 lookAt)
        {
            Player.motor.enabled = false;
            Player.transform.position = at;
            Physics.SyncTransforms();
            Look.LookAt(lookAt);
        }

        static Grenade[] Flying => Object.FindObjectsByType<Grenade>();

        [UnityTest]
        public IEnumerator Splitter_schlaegt_dort_ein_wo_man_hinzielt()
        {
            yield return Take();
            var eye = Look.cam.transform;
            Assert.IsTrue(Physics.Raycast(eye.position, eye.forward, out var aim, 60f, Layers.ShotMask, QueryTriggerInteraction.Ignore));
            Assert.Greater(aim.distance, Launcher.rounds[0].armed + 1f, "weit genug zum Scharfwerden");
            yield return Pull();
            var last = Vector3.zero;
            float start = Time.time;
            yield return null;
            Assert.AreEqual(1, Flying.Length);
            while (Flying.Length > 0 && Time.time < start + 3f) { last = Flying[0].transform.position; yield return null; }
            Debug.Log($"Splitter: {Vector3.Distance(last, aim.point):0.00} m neben dem Ziel, {aim.distance:0.0} m weit, {Time.time - start:0.00} s");
            Assert.Less(Time.time - start, 1.5f, "zündet beim Aufschlag");
            Assert.Less(Vector3.Distance(last, aim.point), 1.3f);
            Assert.AreEqual(1, Launcher.Loaded(GrenadeKind.Splitter));
        }

        [UnityTest]
        public IEnumerator Zu_nah_prallt_sie_ab_und_zuendet_erst_spaeter()
        {
            yield return Take();
            var wall = Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
            var way = wall.transform.forward;
            if (Vector3.Dot(way, Vector3.forward) < 0f) way = -way;
            var from = wall.transform.position - way * 2.4f;
            Stand(new Vector3(from.x, 0.05f, from.z), wall.transform.position + Vector3.up * 0.2f);
            yield return null;
            yield return Pull();
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, Flying.Length, "noch nicht scharf");
            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(0, Flying.Length, "zündet dann doch");
        }

        [UnityTest]
        public IEnumerator Dieselbe_Taste_wechselt_die_Sorte_und_die_Trommel_dreht_mit()
        {
            yield return Take();
            Assert.AreEqual(GrenadeKind.Splitter, Launcher.Kind);
            foreach (var kind in new[] { GrenadeKind.Blend, GrenadeKind.Gas, GrenadeKind.Splitter })
            {
                float before = Launcher.Turn;
                Arsenal.Select(2);
                yield return new WaitForSeconds(0.45f);
                Assert.AreEqual(kind, Launcher.Kind);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(before, Launcher.Turn)), 50f);
                int top = Enumerable.Range(0, Launcher.Chambers).OrderByDescending(i => Launcher.transform.InverseTransformPoint(Launcher.shells[i].transform.position).y).First();
                Assert.AreEqual(kind, Launcher.Kinds[top % 3], "die gewählte Sorte liegt vor dem Lauf");
            }
            // Mausrad: erst durch die Sorten, dann weiter zur nächsten Waffe
            Arsenal.Cycle(1);
            Arsenal.Cycle(1);
            Assert.AreEqual(GrenadeKind.Gas, Launcher.Kind);
            Assert.AreEqual(2, Arsenal.Slot);
            Arsenal.Cycle(1);
            Assert.AreEqual(0, Arsenal.Slot);
        }

        [UnityTest]
        public IEnumerator Verschossene_Kammern_werden_einzeln_nachgeladen()
        {
            yield return Take();
            Launcher.Reload();
            Assert.IsFalse(Launcher.Reloading, "voll");
            for (int i = 0; i < 2; i++)
            {
                yield return Pull();
                yield return new WaitForSeconds(0.6f);
            }
            Assert.AreEqual(0, Launcher.Loaded(GrenadeKind.Splitter));
            Assert.AreEqual("Nachladen", Launcher.Prompt);
            Assert.AreEqual(4, Launcher.shells.Count(s => s.activeSelf));
            Assert.AreEqual(2, Launcher.cases.Count(s => s.activeSelf), "leere Hülsen stecken noch");
            Launcher.Reload();
            Assert.IsTrue(Launcher.Reloading);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, Launcher.cases.Count(s => s.activeSelf), "Hülsen sind heraus");
            Assert.IsTrue(Launcher.loose[0].activeSelf, "Patrone in der Hand");
            float end = Time.time + 4f;
            while (Launcher.Reloading && Time.time < end) yield return null;
            Assert.IsFalse(Launcher.Reloading);
            Assert.AreEqual(2, Launcher.Loaded(GrenadeKind.Splitter));
            Assert.AreEqual(0, Launcher.Reserve(GrenadeKind.Splitter));
            Assert.AreEqual(6, Launcher.shells.Count(s => s.activeSelf));
            Assert.IsNull(Launcher.Prompt);
        }

        [UnityTest]
        public IEnumerator Schuss_unterbricht_das_Nachladen()
        {
            yield return Take();
            for (int i = 0; i < 2; i++)
            {
                yield return Pull();
                yield return new WaitForSeconds(0.6f);
            }
            Launcher.Reload();
            float end = Time.time + 2f;
            while (Launcher.Loaded(GrenadeKind.Splitter) == 0 && Time.time < end) yield return null;
            yield return Pull();
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(Launcher.Reloading);
            Assert.AreEqual(1, Launcher.Loaded(GrenadeKind.Splitter));
            Assert.AreEqual(1, Launcher.Reserve(GrenadeKind.Splitter));
        }

        [UnityTest]
        public IEnumerator Abschuss_schiebt_Waffe_und_Blick()
        {
            yield return Take();
            var rest = Launcher.transform.localPosition;
            float pitch = Look.cam.transform.forward.y;
            yield return Pull();
            float back = 0f, up = 0f, end = Time.time + 0.35f;
            while (Time.time < end)
            {
                back = Mathf.Max(back, rest.z - Launcher.transform.localPosition.z);
                up = Mathf.Max(up, Look.cam.transform.forward.y - pitch);
                yield return null;
            }
            Debug.Log($"Werfer: {back * 100f:0.0} cm zurück, Blick {Mathf.Asin(up) * Mathf.Rad2Deg:0.0}° hoch");
            Assert.Greater(back, 0.03f);
            Assert.Greater(up, 0.02f);
        }

        [UnityTest]
        public IEnumerator Zielen_bringt_Korn_und_Ring_auf_die_Blickachse()
        {
            yield return Take();
            Launcher.SetAim(true);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(Launcher.AimBlend, 0.97f);
            var ring = Look.cam.transform.InverseTransformPoint(Launcher.transform.TransformPoint(new Vector3(0f, 0.131f, 0f)));
            var bead = Look.cam.transform.InverseTransformPoint(Launcher.transform.TransformPoint(new Vector3(0f, 0.1265f, 0.369f)));
            Assert.Less(Mathf.Abs(ring.x), 0.004f);
            Assert.Less(Mathf.Abs(ring.y), 0.006f);
            Assert.Less(Vector2.Distance(ring, bead), 0.012f);
        }
    }

    /// <summary>Tränengas und Maske im Haus.</summary>
    [Category("Gas")]
    public sealed class GasTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;
        static GasMask Mask => Game.I.gasMask;

        SmokeCloud Fog(Vector3 at)
        {
            var cloud = Object.Instantiate(Arsenal.grenades.gasPrefab.cloud, at, Quaternion.identity);
            cloud.Begin(null);
            return cloud;
        }

        [UnityTest]
        public IEnumerator Ohne_Maske_brennt_es_mit_Maske_nicht()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(-5.6f, 4.6f, new Vector3(-5.6f, 1.6f, 2f));
            float before = Health.Value, pace = Arsenal.SpeedFactor;
            Fog(new Vector3(-5.6f, 0.1f, 3.6f));
            yield return Until(() => Mask.Sting > 0.9f, 7f, "brennt in den Augen");
            Assert.Greater(Mask.Blur, 0.6f);
            Assert.Less(Arsenal.SpeedFactor, pace * 0.8f);
            Assert.AreEqual(before, Health.Value, "verletzt nicht");
            Assert.AreEqual("Gasmaske aufsetzen", Mask.Prompt);
            Mask.Toggle();
            yield return Until(() => Mask.Worn >= 1f, 2f, "sitzt");
            Assert.IsNull(Mask.Prompt);
            yield return Until(() => Mask.Sting < 0.05f, 7f, "Augen klar");
            Assert.Greater(Mask.Gas, 0.1f, "steht noch im Gas");
            Mask.Toggle();
            yield return Until(() => Mask.Sting > 0.5f, 3f, "abgesetzt brennt es wieder");
        }

        [UnityTest]
        public IEnumerator Wer_keine_Maske_mitnimmt_kann_keine_aufsetzen()
        {
            Arsenal.Loadout.mask = false;
            Arsenal.Apply(Arsenal.Loadout);
            yield return null;
            Mask.Toggle();
            Assert.IsFalse(Mask.On);
            Arsenal.Loadout.mask = true;
            float slow = Arsenal.Loadout.Speed;
            Arsenal.Loadout.mask = false;
            Assert.Greater(Arsenal.Loadout.Speed, slow);
        }

        [UnityTest]
        public IEnumerator Gegner_ohne_Maske_husten_oder_fliehen_mit_Maske_nicht()
        {
            Feel.enemyDamage = 0f;
            Feel.enemyNoticeTime = 1000f;
            var enemy = Only("Wohnzimmer 1", -5.6f, 2.2f, 180f);
            Stand(6.5f, 12f, new Vector3(6.5f, 1.6f, 14f));
            enemy.PutOnMask(true);
            Assert.IsTrue(enemy.mask.activeSelf);
            var cloud = Fog(new Vector3(-5.6f, 0.1f, 2.6f));
            yield return new WaitForSeconds(3f);
            Assert.Greater(SmokeCloud.GasAt(enemy.Head), 0.3f);
            Assert.IsFalse(enemy.Choking);
            Assert.IsFalse(enemy.dummy.Stunned);
            enemy.PutOnMask(false);
            Assert.IsFalse(enemy.mask.activeSelf);
            var from = enemy.transform.position;
            bool stunned = false, choked = false;
            float end = Time.time + 6f;
            while (Time.time < end)
            {
                stunned |= enemy.dummy.Stunned;
                choked |= enemy.Choking;
                yield return null;
            }
            float moved = Vector3.Distance(from, enemy.transform.position);
            Debug.Log($"Gas: gehustet {choked}, benommen {stunned}, {moved:0.0} m weit geflohen");
            Assert.IsTrue(choked);
            Assert.IsTrue(stunned || moved > 1.5f);
            Object.Destroy(cloud.gameObject);
            yield return Until(() => !enemy.Choking, 5f, "an der Luft geht es wieder");
        }

        [UnityTest]
        public IEnumerator Durch_Traenengas_sieht_man_weiter_als_durch_Rauch()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var a = new Vector3(-5.6f, 1.5f, 1.4f);
            var b = new Vector3(-5.6f, 1.5f, 5.6f);
            var gas = Fog(new Vector3(-5.6f, 0.1f, 3.6f));
            yield return new WaitForSeconds(5f);
            bool blind = SmokeCloud.Blocks(a, a + (b - a) * 0.5f);
            Object.Destroy(gas.gameObject);
            yield return null;
            Object.Instantiate(Arsenal.grenades.smokePrefab.cloud, new Vector3(-5.6f, 0.1f, 3.6f), Quaternion.identity).Begin(null);
            yield return new WaitForSeconds(5f);
            Assert.IsTrue(SmokeCloud.Blocks(a, a + (b - a) * 0.5f));
            Assert.IsFalse(blind);
        }
    }
}
