using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Revolver, Scharfschützengewehr und leichtes MG.</summary>
    [Category("Schwer")]
    public sealed class HeavyTests : MotionPictures
    {
        static int Casings => Object.FindObjectsByType<Casing>().Length;

        static IEnumerator Pull(Weapon gun)
        {
            int before = gun.Ammo;
            for (float end = Time.time + 3f; gun.Ammo == before && Time.time < end;)
            {
                gun.SetTrigger(true, true);
                yield return null;
                gun.SetTrigger(false, false);
                yield return null;
            }
            Assert.AreEqual(before - 1, gun.Ammo);
        }

        [UnityTest]
        public IEnumerator Revolver_dreht_die_Trommel_und_wirft_erst_beim_Laden_aus()
        {
            Arsenal.Loadout.secondary = "Revolver";
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(1);
            yield return Ready();
            var gun = Arsenal.secondary;
            Assert.AreEqual("Revolver", gun.data.name);
            Assert.AreEqual(6, gun.Ammo);
            var view = gun.view;
            Assert.IsFalse(view.magazine.gameObject.activeSelf, "der Schnelllader steckt in der Tasche");
            for (int shot = 1; shot <= 6; shot++)
            {
                yield return Pull(gun);
                yield return new WaitForSeconds(0.45f);
                Assert.AreEqual(6 - shot, view.bullets.Count(b => b.activeSelf), "jede Kugel fehlt, die verschossen ist");
                Assert.AreEqual(0f, Mathf.DeltaAngle(shot * 60f, view.drum.localEulerAngles.z), 1f);
                if (shot == 6) break;
                // Oben hinter dem Lauf liegt die nächste volle Kammer.
                var next = gun.transform.InverseTransformPoint(view.bullets[shot].transform.position);
                Assert.Less(Mathf.Abs(next.x), 0.001f);
                Assert.Greater(next.y, 0.038f);
            }
            Assert.AreEqual(0, Casings, "die Hülsen stecken noch in der Trommel");
            gun.Reload();
            float swung = 0f;
            bool lader = false;
            while (gun.Reloading)
            {
                swung = Mathf.Max(swung, view.crane.localEulerAngles.z);
                lader |= view.magazine.gameObject.activeSelf;
                yield return null;
            }
            Assert.Greater(swung, 90f);
            Assert.IsTrue(lader);
            Assert.AreEqual(6, Casings);
            Assert.AreEqual(6, gun.Ammo);
            yield return null;
            Assert.AreEqual(6, view.bullets.Count(b => b.activeSelf));
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, view.crane.localEulerAngles.z), 0.5f);

            // Neben dem Schild bleibt es bei der Pistole.
            Arsenal.Loadout.special = SpecialKind.Schild;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual("Pistole", Arsenal.Current.Gun.data.name);
            Assert.IsFalse(gun.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Scharfschuetzengewehr_repetiert_mit_der_rechten_Hand()
        {
            Equip("Scharfschützengewehr");
            yield return Ready();
            var view = Weapon.view;
            var bolt = view.bolt.localPosition;
            var hand = view.right.transform.localPosition;
            yield return Pull(Weapon);
            float shot = Time.time, back = 0f, nearest = 1f;
            int before = Casings;
            Assert.AreEqual(0, before, "Hülse steckt noch im Lauf");
            while (view.Cycling)
            {
                back = Mathf.Max(back, bolt.z - view.bolt.localPosition.z);
                nearest = Mathf.Min(nearest, Vector3.Distance(view.right.transform.localPosition, view.bolt.localPosition + view.bolt.localRotation * view.boltKnob));
                yield return null;
            }
            float cycle = Time.time - shot;
            yield return null;
            Assert.AreEqual(1, Casings);
            Assert.Greater(back, 0.08f);
            Assert.Less(nearest, 0.06f, "die Hand ist am Kammerstängel");
            Assert.Less(Vector3.Distance(bolt, view.bolt.localPosition), 0.001f);
            Assert.Less(Vector3.Distance(hand, view.right.transform.localPosition), 0.001f);
            Assert.Less(cycle, 60f / Weapon.data.roundsPerMinute, "fertig vor dem nächsten Schuss");
            yield return Pull(Weapon);
            Assert.GreaterOrEqual(Time.time - shot, 60f / Weapon.data.roundsPerMinute - 0.05f);

            // Sofort nachladen: Die Hülse geht nicht verloren.
            Assert.IsTrue(view.Cycling);
            Weapon.Reload();
            Assert.IsTrue(Weapon.Reloading);
            Assert.AreEqual(2, Casings);
            while (Weapon.Reloading) yield return null;
            Assert.AreEqual(5, Weapon.Ammo);
        }

        [UnityTest]
        public IEnumerator Scharfschuetzengewehr_geht_durch_die_ganze_Reihe()
        {
            Assert.GreaterOrEqual(Arsenal.primaries.First(p => p.data.name == "Scharfschützengewehr").data.maxLayers, 8);
            Assert.IsTrue(Arsenal.primaries.All(p => p.data.damage * p.data.pellets <= 180f), "stärker schlägt nichts zu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Gurt_wird_kuerzer_und_der_Wechsel_oeffnet_die_Klappe()
        {
            Equip("Leichtes MG");
            yield return Ready();
            var view = Weapon.view;
            Assert.AreEqual(100, Weapon.Ammo);
            Assert.IsTrue(view.belt.All(b => b.activeSelf));
            Look.LookAt(Look.cam.transform.position + new Vector3(0f, 6f, 10f));
            while (Weapon.Ammo > 4)
            {
                Weapon.SetTrigger(true, false);
                yield return null;
            }
            Weapon.SetTrigger(false, false);
            yield return null;
            yield return null;
            Assert.AreEqual(Mathf.Min(Weapon.Ammo, view.belt.Length), view.belt.Count(b => b.activeSelf), "nur noch der Rest hängt im Gurt");
            Weapon.Reload();
            float open = 0f;
            while (Weapon.Reloading)
            {
                open = Mathf.Max(open, Mathf.Abs(Mathf.DeltaAngle(0f, view.cover.localEulerAngles.z)));
                yield return null;
            }
            Assert.Greater(open, 70f);
            Assert.AreEqual(100, Weapon.Ammo);
            Equip("Leichtes MG", SpecialKind.Türschrotflinte, "Gurtkasten 150");
            Assert.AreEqual(150, Weapon.Ammo);
        }

        /// <summary>Repetieren, Trommel und Gurt bewegen sich ohne Sprünge.</summary>
        [UnityTest]
        public IEnumerator Neue_Bewegungen_haben_keine_Kanten()
        {
            Time.captureFramerate = 165;
            try
            {
                Equip("Scharfschützengewehr");
                yield return Ready();
                yield return Pull(Weapon);
                yield return new WaitForSeconds(0.1f);
                float worst = 0f;
                Vector3 one = Weapon.view.right.transform.localPosition, two = one;
                while (Weapon.view.Cycling)
                {
                    yield return null;
                    var now = Weapon.view.right.transform.localPosition;
                    worst = Mathf.Max(worst, (now - 2f * two + one).magnitude * 165f);
                    one = two;
                    two = now;
                }
                Debug.Log($"Schwer: Hand am Kammerstängel ändert ihr Tempo höchstens um {worst:0.00} m/s je Bild");
                Assert.Less(worst, 0.35f);
            }
            finally { Time.captureFramerate = 0; }
        }
    }

    [Category("Schwerbilder")]
    public sealed class HeavyPictures : MotionPictures
    {
        IEnumerator Reload(string name, Weapon gun, params float[] moments)
        {
            float time = gun.Stats.reloadTime, charge = gun.data.chargeTime;
            yield return Empty(gun);
            yield return new WaitForSeconds(0.4f);
            gun.Reload();
            yield return Film(moments.Select(t => t <= 1f ? t * time : time + (t - 1f) * charge).ToArray());
            SaveSheet(name);
        }

        IEnumerator Views(string name, Weapon gun)
        {
            yield return Tile();
            gun.SetCant(true);
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            gun.SetCant(false);
            gun.SetAim(true);
            yield return new WaitForSeconds(0.7f);
            yield return Tile();
            gun.SetTrigger(true, true);
            yield return null;
            gun.SetTrigger(false, false);
            yield return Film(0.03f, 0.12f);
            gun.SetAim(false);
            yield return new WaitForSeconds(1.2f);
            gun.SetTrigger(true, true);
            yield return null;
            gun.SetTrigger(false, false);
            yield return Film(0.04f, 0.24f, 0.34f, 0.46f, 0.56f, 0.66f, 0.8f);
            SaveSheet(name);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Revolver()
        {
            Arsenal.Loadout.secondary = "Revolver";
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(1);
            yield return Ready();
            yield return Views("s1_revolver", Arsenal.secondary);
            yield return Reload("s2_revolver_laden", Arsenal.secondary, 0.08f, 0.16f, 0.24f, 0.3f, 0.33f, 0.42f, 0.54f, 0.64f, 0.72f, 0.79f, 0.86f, 0.93f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Scharfschuetzengewehr()
        {
            Equip("Scharfschützengewehr");
            yield return Ready();
            yield return Views("s3_scharfschuetze", Weapon);
            yield return Reload("s4_scharfschuetze_laden", Weapon, 0.1f, 0.24f, 0.45f, 0.62f, 0.74f, 0.88f, 1.08f, 1.2f, 1.36f, 1.5f, 1.66f, 1.85f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Maschinengewehr()
        {
            Equip("Leichtes MG");
            yield return Ready();
            yield return Views("s5_mg", Weapon);
            yield return Reload("s6_mg_laden", Weapon, 0.1f, 0.24f, 0.45f, 0.62f, 0.74f, 0.82f, 0.92f, 1.12f, 1.3f, 1.48f, 1.62f, 1.85f);
        }
    }
}
