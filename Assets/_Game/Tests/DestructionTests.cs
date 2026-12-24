using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Handgriffe zum Kaputtmachen.</summary>
    public static class Wreck
    {
        public static Smashable Near(string name, float x, float z) => Smashable.All.Where(s => s.name == name)
            .OrderBy(s => new Vector2(s.transform.position.x - x, s.transform.position.z - z).magnitude).First();

        public static int Broken(this Smashable one) => one.pieces.Length - one.Left;

        /// <summary>Zündet eine Ladung an der Wand, die von from aus in Richtung way liegt.</summary>
        public static PerforatedPanel Charge(Vector3 from, Vector3 way)
        {
            Assert.IsTrue(Physics.Raycast(from, way, out var hit, 3f, Layers.ShotMask & ~(1 << Layers.Target)), "keine Wand");
            var panel = hit.collider.GetComponent<PerforatedPanel>();
            Assert.IsNotNull(panel, "kein Trockenbau: " + hit.collider.name);
            var charge = new GameObject("Ladung").AddComponent<PlacedCharge>();
            charge.transform.position = hit.point;
            charge.Attach(panel, way);
            charge.Ignite(0f);
            return panel;
        }
    }

    /// <summary>Möbel, Bilder und Wände zerbrechen glaubhaft und ohne den Rechner auszubremsen.</summary>
    [Category("Zerstoerung")]
    public sealed class DestructionTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnitySetUp]
        public IEnumerator Alone()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sprengung_zerreisst_das_Regal_hinter_der_Wand()
        {
            var shelf = Wreck.Near("Regal", 1.24f, 12.6f);
            int vases = shelf.GetComponentsInChildren<Breakable>().Length, before = Broken<Breakable>();
            Stand(-0.4f, 12.4f, new Vector3(2f, 1.3f, 12.6f));
            Wreck.Charge(new Vector3(0.2f, 1.6f, 13.3f), Vector3.right);
            float worst = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            Debug.Log($"Sprengung: {shelf.Broken()} von {shelf.pieces.Length} Teilen des Regals weg, {Broken<Breakable>() - before} von {vases} Vasen, {Game.I.fx.Rubble.Count} Trümmer, längstes Bild {worst * 1000f:0} ms");
            Assert.Greater(shelf.Broken(), shelf.pieces.Length * 0.7f, "das Regal bricht zusammen");
            Assert.Greater(Game.I.fx.Rubble.Count, 60, "es bleiben Trümmer");
            Assert.Less(worst, 0.35f, "kein Hänger");
            yield return Until(() => Game.I.fx.Rubble.Flying == 0, 12f, "alles kommt zur Ruhe");
            foreach (Transform bit in Game.I.fx.Rubble.transform)
                if (bit.gameObject.activeSelf) Assert.Greater(bit.position.y, -0.3f, "nichts fällt durch den Boden");
        }

        static int Broken<T>() where T : Component => Object.FindObjectsByType<T>().Count(b => !b.GetComponentInChildren<Renderer>().enabled);

        [UnityTest]
        public IEnumerator Bilder_an_der_Wand_ueberstehen_die_Sprengung_nicht()
        {
            var pictures = Smashable.All.Where(s => s.name == "Bild" && Mathf.Abs(s.transform.position.z - 7.69f) < 0.05f).OrderBy(s => s.transform.position.x).ToArray();
            Assert.AreEqual(4, pictures.Length);
            float x = pictures[0].transform.position.x + 0.7f;
            Wreck.Charge(new Vector3(x, 1.6f, 6.9f), Vector3.forward);
            yield return new WaitForSeconds(0.3f);
            Debug.Log("Bilder: " + string.Join(", ", pictures.Select(p => $"{p.transform.position.x:0.0} m: {p.Broken()}/{p.pieces.Length}")));
            Assert.Greater(pictures[0].Broken(), 0);
            Assert.AreEqual(0, pictures[3].Broken(), "am anderen Ende des Flurs hängt es noch");
        }

        [UnityTest]
        public IEnumerator Eine_Wand_schuetzt_vor_der_Druckwelle()
        {
            // Im Schlafzimmer explodiert es, der Flur dahinter bleibt heil.
            var near = Wreck.Near("Truhe", -4.05f, 11.5f);
            var behind = Smashable.All.Where(s => s.transform.position.z < 9.2f).ToArray();
            Smashable.Blast(new Vector3(-4f, 1f, 10.7f), 5f, 900f);
            yield return null;
            Assert.Greater(near.Broken(), 0);
            Assert.AreEqual(0, behind.Sum(s => s.Broken()), string.Join(", ", behind.Where(s => s.Damaged).Select(s => s.name)));
        }

        [UnityTest]
        public IEnumerator Kugeln_werfen_Buecher_heraus_und_zersplittern_Bretter()
        {
            var shelf = Wreck.Near("Regal", 1.24f, 12.6f);
            int book = System.Array.FindIndex(shelf.pieces, p => p.shape == null && p.stuff == Stuff.Papier);
            var at = shelf.transform.TransformPoint(shelf.pieces[book].position);
            Stand(3.2f, 12.6f, at);
            yield return null;
            Weapon.SetTrigger(false, true);
            yield return new WaitForSeconds(0.2f);
            int first = shelf.Broken();
            Assert.Greater(first, 0, "das getroffene Buch fliegt heraus");
            Assert.Less(first, 12, "der Rest bleibt stehen");

            // Auf ein Brett halten, bis es nachgibt: Dann rutscht herunter, was darauf stand.
            int board = Enumerable.Range(0, shelf.pieces.Length).Where(i => shelf.pieces[i].shape != null && shelf.pieces[i].shape.name == "Brett").OrderBy(i => Mathf.Abs(shelf.transform.TransformPoint(shelf.pieces[i].position).y - 1.05f)).First();
            var shape = shelf.pieces[board].shape;
            var front = shape.bounds.center + Vector3.right * 0.1f;
            int shots = 0;
            while (shape.enabled && shots < 8)
            {
                shots++;
                Smashable.Shoot(front + Vector3.right, front, Vector3.left, 45f, 1f);
                yield return null;
            }
            Debug.Log($"Brett nach {shots} Treffern durch, {shelf.Broken() - first} Teile dabei gefallen");
            Assert.That(shots, Is.InRange(2, 6), "ein Brett hält mehr als eine Kugel aus");
            Assert.Greater(shelf.Broken() - first, 5, "die Bücher fallen mit");
            Assert.Greater(shelf.Left, 20, "die anderen Böden halten");
        }

        [UnityTest]
        public IEnumerator Ohne_Beine_kippt_der_Tisch_mit_allem_darauf()
        {
            var table = Wreck.Near("Esstisch", 5.4f, 5.95f);
            var vases = Object.FindObjectsByType<Breakable>().Where(b => b.transform.IsChildOf(table.transform)).ToArray();
            var legs = table.pieces.Where(p => p.shape != null && p.shape.name == "Bein").Select(p => p.shape).OrderBy(c => c.transform.localPosition.x).ToArray();
            Assert.AreEqual(4, legs.Length);
            void Kick(Collider leg) => Smashable.Shoot(leg.bounds.center + new Vector3(0f, 0f, 0.3f), leg.bounds.center, Vector3.back, 400f, 1f);
            Kick(legs[0]);
            yield return null;
            Assert.IsTrue(table.pieces.First(p => p.shape != null && p.shape.name == "Platte").shape.enabled, "auf drei Beinen steht er noch");
            Kick(legs[1]);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, table.Left, "auf einer Seite ohne Beine kippt er");
            Assert.IsTrue(vases.All(v => !v.GetComponentInChildren<Renderer>().enabled), "und die Gläser zerspringen");
            yield return new WaitForSeconds(9f);
            Assert.IsTrue(vases.All(v => !v.GetComponentInChildren<Renderer>().enabled), "sie tauchen nicht in der Luft wieder auf");
        }

        [UnityTest]
        public IEnumerator Zerschossene_Lampe_geht_aus()
        {
            var lamp = Wreck.Near("Stehlampe", -7.4f, 0.9f);
            var light = Object.FindObjectsByType<Light>().Where(l => l.type == LightType.Point).OrderBy(l => Vector3.Distance(l.transform.position, lamp.transform.position + Vector3.up * 1.5f)).First();
            Assert.IsTrue(light.enabled);
            var shade = lamp.transform.position + Vector3.up * 1.55f;
            Smashable.Shoot(shade + Vector3.back, shade, Vector3.forward, 45f, 1f);
            yield return null;
            Assert.IsFalse(light.enabled);
        }
    }

    /// <summary>In keiner Karte fällt etwas von allein um.</summary>
    [Category("Zerstoerung3")]
    public sealed class DestructionMapTests : MissionFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Alles_steht_von_selbst([Values("Einsatz Wohnhaus", "Hotel", "Büro", "Lager", "Institut")] string map)
        {
            string scene = map == "Hotel" ? Game.HotelScene : map == "Büro" ? Game.OfficeScene : map == "Lager" ? Game.WarehouseScene : map == "Institut" ? Game.InstituteScene : Game.HouseScene;
            if (scene != Game.HouseScene)
            {
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene);
                yield return null;
                Find();
            }
            var odd = new Dictionary<string, int>();
            int pieces = 0;
            foreach (var one in Smashable.All)
            {
                pieces += one.pieces.Length;
                var (_, pinned, lopsided) = one.Inspect();
                if (pinned > 0) odd[one.name + " schwebt"] = odd.TryGetValue(one.name + " schwebt", out int a) ? a + pinned : pinned;
                if (lopsided > 0) odd[one.name + " schief"] = odd.TryGetValue(one.name + " schief", out int b) ? b + lopsided : lopsided;
                Assert.IsTrue(one.whole.All(w => w != null), one.name);
            }
            Debug.Log($"{map}: {Smashable.All.Count} Möbel aus {pieces} Teilen, {Object.FindObjectsByType<MeshRenderer>().Length} Bilder. Auffällig: {string.Join(", ", odd.Select(o => o.Key + " " + o.Value))}");
            Assert.Greater(Smashable.All.Count, 25);

            // Alles einmal kurz anstoßen: Was nicht getroffen wird, darf nicht von allein zusammenfallen.
            foreach (var one in Smashable.All.ToArray())
            {
                if (one.pieces.Length < 6 || one.name == "Pflanze") continue; // ihre kleinsten Teile tragen die Blätter
                int small = Enumerable.Range(0, one.pieces.Length).OrderBy(i => one.pieces[i].mesh.bounds.size.sqrMagnitude).First();
                var at = one.transform.TransformPoint(one.pieces[small].position);
                Smashable.Shoot(at + Vector3.up * 0.01f, at, Vector3.down, 13f, 0.5f);
            }
            yield return null;
            var fallen = Smashable.All.Where(s => s.pieces.Length >= 6 && s.Left < s.pieces.Length * 0.5f).Select(s => $"{s.name} {s.transform.position} {s.Left}/{s.pieces.Length}").ToArray();
            Assert.LessOrEqual(fallen.Length, Smashable.All.Count / 20, string.Join("; ", fallen));
        }
    }

    /// <summary>Auf dem Schießstand wird mit R alles wieder heil.</summary>
    [Category("Zerstoerung2")]
    public sealed class DestructionRangeTests : RangeFixture
    {
        [UnityTest]
        public IEnumerator Aufraeumen_stellt_die_Moebel_wieder_hin()
        {
            var shelf = Wreck.Near("Regal", -2.8f, 10f);
            var vases = shelf.GetComponentsInChildren<Breakable>();
            Smashable.Blast(shelf.transform.position + new Vector3(0f, 1.6f, -0.8f), 4f, 1500f);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0, shelf.Left);
            Assert.IsTrue(vases.All(v => !v.GetComponentInChildren<Renderer>().enabled));
            Player.ResetRange();
            yield return null;
            Assert.AreEqual(shelf.pieces.Length, shelf.Left);
            Assert.IsTrue(shelf.GetComponentsInChildren<Renderer>().All(r => r.enabled));
            Assert.AreEqual(0, Game.I.fx.Rubble.Count);
        }

        [UnityTest]
        public IEnumerator Dichte_Treffer_brechen_ganze_Platten_aus_der_Wand()
        {
            var panel = Object.FindObjectsByType<PerforatedPanel>().First(p => !p.wood && p.size.x > 1.5f && p.size.y > 2f);
            var way = panel.transform.forward;
            for (int i = 0; i < 36; i++)
            {
                float angle = i / 36f * Mathf.PI * 2f;
                var at = panel.transform.position + panel.transform.right * (Mathf.Cos(angle) * 0.3f) + panel.transform.up * (Mathf.Sin(angle) * 0.3f);
                panel.Punch(at - way * panel.size.z * 0.5f, way, 0.045f, out _);
            }
            Assert.IsTrue(panel.IsOpen(panel.transform.position), "die Mitte fällt heraus");
            Assert.That(Game.I.fx.Rubble.Count, Is.InRange(2, 24));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ohne_Truemmer_bleibt_der_Regler_auf_null()
        {
            Feel.debrisAmount = 0f;
            var table = Wreck.Near("Tisch", 3.6f, 7.6f);
            Smashable.Blast(table.transform.position + Vector3.up, 4f, 2000f);
            yield return null;
            Assert.AreEqual(0, table.Left);
            Assert.AreEqual(0, Game.I.fx.Rubble.Count);
        }

        static GameFeelConfig Feel => Game.I.feel;
    }

    /// <summary>Beweise dürfen nicht in der Luft hängen bleiben.</summary>
    [Category("Zerstoerung2")]
    public sealed class DestructionOfficeTests : MissionFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Beweise_fallen_mit_dem_Tisch_und_bleiben_ganz()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var goal = Object.FindAnyObjectByType<EvidenceGoal>();
            int moved = 0;
            foreach (var spot in goal.spots)
            {
                var item = goal.items[0];
                item.transform.position = spot.position;
                float height = spot.position.y;
                Smashable.Blast(spot.position + Vector3.up * 0.4f, 3f, 5000f);
                yield return new WaitForSeconds(0.7f);
                bool fell = item.transform.position.y < height - 0.3f;
                Debug.Log($"{spot.name}: {height:0.00} -> {item.transform.position.y:0.00}");
                if (fell) moved++;
                Assert.IsTrue(item.isActiveAndEnabled && item.Ready);
                Assert.IsTrue(Physics.Raycast(item.transform.position + Vector3.up * 0.05f, Vector3.down, 0.2f, Layers.ShotMask) , spot.name + " liegt auf etwas");
            }
            Assert.Greater(moved, goal.spots.Length / 2);
        }
    }
}
