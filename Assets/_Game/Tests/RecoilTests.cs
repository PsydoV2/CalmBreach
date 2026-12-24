using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    public abstract class RecoilFixture : MotionPictures
    {
        /// <summary>Blickrichtung gegenüber dem Start in Grad: x = nach rechts, y = nach oben.</summary>
        protected Vector2 Off(Quaternion start)
        {
            var way = Quaternion.Inverse(start) * Look.cam.transform.forward;
            return new Vector2(Mathf.Atan2(way.x, way.z), Mathf.Asin(way.y)) * Mathf.Rad2Deg;
        }

        /// <summary>Feuert so viele Schuss, so schnell es geht. Liefert Höchststand und was nach einer Sekunde übrig ist.</summary>
        protected IEnumerator Burst(Weapon gun, int shots, List<Vector2> into)
        {
            gun.Refill();
            yield return new WaitForSeconds(1.4f);
            Look.LookAt(Look.cam.transform.position + Vector3.forward * 50f);
            var start = Look.cam.transform.rotation;
            var peak = Vector2.zero;
            int before = gun.Ammo;
            for (float end = Time.time + 6f; gun.Ammo > before - shots && Time.time < end;)
            {
                gun.SetTrigger(true, !gun.data.automatic);
                yield return null;
                var now = Off(start);
                if (now.y > peak.y) peak.y = now.y;
                if (Mathf.Abs(now.x) > Mathf.Abs(peak.x)) peak.x = now.x;
            }
            gun.SetTrigger(false, false);
            Assert.AreEqual(before - shots, gun.Ammo);
            for (float end = Time.time + 1f; Time.time < end;)
            {
                yield return null;
                var now = Off(start);
                if (now.y > peak.y) peak.y = now.y;
                if (Mathf.Abs(now.x) > Mathf.Abs(peak.x)) peak.x = now.x;
            }
            into.Add(peak);
            into.Add(Off(start));
        }
    }

    /// <summary>Rückstoß je Waffe und im Feuerstoß.</summary>
    [Category("Rueckstoss")]
    public sealed class RecoilTests : RecoilFixture
    {
        [UnityTest]
        public IEnumerator Einzelne_Schuesse_fangen_sich_und_lange_Stoesse_steigen()
        {
            yield return Ready();
            yield return Aim();
            var single = new List<Vector2>();
            var spray = new List<Vector2>();
            yield return Burst(Weapon, 1, single);
            yield return Burst(Weapon, 12, spray);
            Debug.Log($"Einzelschuss {single[0]} bleibt {single[1]}, zwölf Schuss {spray[0]} bleibt {spray[1]}");
            Assert.Greater(single[0].y, 0.45f, "deutlich zu sehen");
            Assert.Less(single[1].magnitude, 0.08f, "kehrt zurück");
            Assert.Greater(spray[0].y, single[0].y * 2.5f, "baut sich auf");
            Assert.Greater(spray[1].y, 1.2f, "bleibt oben, bis man gegenhält");
            Assert.Less(spray[0].y, 12f, "bleibt beherrschbar");
        }

        [UnityTest]
        public IEnumerator Wer_gegenhaelt_bleibt_im_Ziel()
        {
            yield return Ready();
            yield return Aim();
            yield return new WaitForSeconds(0.5f);
            Look.LookAt(Look.cam.transform.position + Vector3.forward * 50f);
            var start = Look.cam.transform.rotation;
            int before = Weapon.Ammo;
            float sum = 0f;
            int frames = 0;
            while (Weapon.Ammo > before - 15)
            {
                Weapon.SetTrigger(true, false);
                var off = Off(start);
                // So träge wie eine Hand
                Look.Turn(-off.x * 6f * Time.deltaTime, -off.y * 6f * Time.deltaTime);
                sum += off.magnitude;
                frames++;
                yield return null;
            }
            Weapon.SetTrigger(false, false);
            Debug.Log($"Gegengehalten: im Mittel {sum / frames:0.00} Grad daneben");
            Assert.Less(sum / frames, 1.6f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Jede_Waffe_schlaegt_anders()
        {
            var peaks = new Dictionary<string, Vector2>();
            foreach (var name in Arsenal.primaries.Select(p => p.data.name).ToArray())
            {
                Equip(name);
                yield return Ready();
                yield return Aim();
                var one = new List<Vector2>();
                yield return Burst(Weapon, 1, one);
                yield return Burst(Weapon, 5, one);
                peaks[name] = one[0];
                Debug.Log($"{name}: ein Schuss {one[0]}, fünf Schuss {one[2]} bleibt {one[3]}");
                Assert.Less(one[1].magnitude, 0.12f, name + " fängt sich nach einem Schuss");
            }
            Assert.Less(peaks["Maschinenpistole"].y, peaks["Sturmgewehr"].y * 0.8f);
            Assert.Greater(peaks["Präzisionsgewehr"].y, peaks["Sturmgewehr"].y * 1.8f);
            Assert.Greater(peaks["Schrotflinte"].y, peaks["Präzisionsgewehr"].y * 1.05f);

            Arsenal.Select(1);
            yield return Until(() => !Arsenal.Switching && Arsenal.secondary.Ready, 3f, "Pistole");
            Arsenal.secondary.SetAim(true);
            var pistol = new List<Vector2>();
            yield return Burst(Arsenal.secondary, 1, pistol);
            Debug.Log($"Pistole: {pistol[0]}");
            Assert.Greater(pistol[0].y, peaks["Maschinenpistole"].y * 1.5f);
        }

    }

    /// <summary>Rückstoß je Haltung und Anbauten.</summary>
    [Category("Rueckstoss2")]
    public sealed class HoldTests : RecoilFixture
    {
        [UnityTest]
        public IEnumerator Haltung_entscheidet_wie_viel_ankommt()
        {
            yield return Ready();
            var motor = Player.motor;
            motor.enabled = true;
            yield return new WaitForSeconds(0.3f);
            float hip = Weapon.Hold.x, hipBloom = Weapon.Hold.z;
            Weapon.SetAim(true);
            yield return new WaitForSeconds(0.5f);
            float aimed = Weapon.Hold.x;
            Assert.Less(aimed, hip * 0.7f, "an der Schulter");
            Assert.Less(Weapon.Hold.z, hipBloom * 0.5f);

            Look.SetLean(1f);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(Weapon.Hold.x, aimed * 1.1f, "gelehnt");
            Look.SetLean(0f);
            yield return new WaitForSeconds(0.6f);

            for (float end = Time.time + 0.6f; Time.time < end;) { motor.SetInput(Vector2.right, false, false, false); yield return null; }
            Assert.Greater(Weapon.Hold.x, aimed * 1.2f, "im Gehen");
            motor.SetInput(Vector2.zero, false, false, false);

            motor.TrySetStance(Stance.Geduckt);
            yield return new WaitForSeconds(0.9f);
            float crouched = Weapon.Hold.x;
            Assert.Less(crouched, aimed * 0.9f, "geduckt");
            motor.TrySetStance(Stance.Liegend);
            yield return new WaitForSeconds(0.9f);
            float prone = Weapon.Hold.x;
            Assert.Less(prone, crouched * 0.8f, "liegend");
            Debug.Log($"Hüfte {hip:0.00}, Anschlag {aimed:0.00}, geduckt {crouched:0.00}, liegend {prone:0.00}");

            Equip("Präzisionsgewehr", SpecialKind.Türschrotflinte, "Zweibein");
            Weapon.SetAim(true);
            yield return Until(() => Weapon.AimBlend >= 1f, 3f, "im Anschlag");
            Assert.Less(Weapon.Hold.x, prone * 0.5f, "Zweibein liegt auf");
            motor.TrySetStance(Stance.Stehend);
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(aimed, Weapon.Hold.x, 0.02f, "im Stehen hilft es nicht");
        }

        [UnityTest]
        public IEnumerator Gekippt_schlaegt_sie_zur_Seite_und_neben_dem_Schild_haerter()
        {
            Equip("Sturmgewehr", SpecialKind.Schild, "Laser");
            yield return Ready();
            var upright = new List<Vector2>();
            yield return Burst(Weapon, 1, upright);
            Weapon.SetCant(true);
            yield return new WaitForSeconds(0.6f);
            var canted = new List<Vector2>();
            yield return Burst(Weapon, 1, canted);
            Debug.Log($"aufrecht {upright[0]}, gekippt {canted[0]}");
            Assert.Less(canted[0].x, -0.4f, "nach links");
            Assert.Less(canted[0].y, upright[0].y * 0.9f, "weniger nach oben");

            Arsenal.Select(1);
            yield return Until(() => !Arsenal.Switching && Arsenal.secondary.Ready, 3f, "Pistole");
            yield return new WaitForSeconds(0.4f);
            float both = Arsenal.secondary.Hold.x;
            Assert.IsFalse(Arsenal.secondary.OneHanded);
            Arsenal.Select(2);
            yield return Until(() => !Arsenal.Switching && Arsenal.shield.Ready, 3f, "Schild");
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Arsenal.secondary.OneHanded);
            Assert.Greater(Arsenal.secondary.Hold.x, both * 1.4f);
        }

        [UnityTest]
        public IEnumerator Anbauten_wirken_verschieden()
        {
            string gun = "Sturmgewehr";
            WeaponStats With(params string[] parts)
            {
                Equip(gun, SpecialKind.Türschrotflinte, "Mündung frei", "Griff frei");
                Equip(gun, SpecialKind.Türschrotflinte, parts);
                return Weapon.Stats;
            }
            yield return Ready();
            var bare = With();
            Assert.AreEqual(1f, bare.recoil, 0.001f);
            var angled = With("Winkelgriff");
            Assert.Less(angled.recoilSide, bare.recoilSide * 0.7f);
            Assert.Greater(angled.recoil, bare.recoil * 0.9f, "wirkt vor allem zur Seite");
            var brake = With("Mündungsbremse");
            Assert.Less(brake.kick, bare.kick * 0.7f, "nimmt den Stoß");
            gun = "Maschinenpistole";
            bare = With();
            var compensator = With("Kompensator");
            Assert.Less(compensator.recoil, bare.recoil * 0.7f);
            Assert.Greater(compensator.recoilSide, bare.recoilSide * 0.9f, "wirkt nur nach oben");
            Assert.Less(With("Kompensator", "Senkrechter Griff").recoil, compensator.recoil * 0.8f, "beides zusammen");
            yield return Ready();
            yield return Aim();
            var tamed = new List<Vector2>();
            var wild = new List<Vector2>();
            yield return Burst(Weapon, 12, tamed);
            With();
            yield return Aim();
            yield return Burst(Weapon, 12, wild);
            Debug.Log($"nackt {wild[0]} bleibt {wild[1]}, mit Kompensator und Griff {tamed[0]} bleibt {tamed[1]}");
            Assert.Less(tamed[0].y, wild[0].y * 0.65f);
        }

        [UnityTest]
        public IEnumerator Streuung_waechst_im_Feuerstoss_und_beruhigt_sich()
        {
            yield return Ready();
            yield return Aim();
            float calm = Weapon.Spread;
            var fired = new List<Vector2>();
            int before = Weapon.Ammo;
            Weapon.SetTrigger(true, true);
            yield return Until(() => Weapon.Ammo <= before - 10, 3f, "zehn Schuss");
            Assert.AreEqual(1f, Weapon.Heat, 0.01f);
            float hot = Weapon.Spread;
            Weapon.SetTrigger(false, false);
            Assert.Greater(hot, calm + 0.12f);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(0f, Weapon.Heat);
            Assert.AreEqual(calm, Weapon.Spread, 0.001f);
        }
    }

    /// <summary>Ein Feuerstoß je Waffe und Haltung, zum Ansehen.</summary>
    [Category("Rueckstossbilder")]
    public sealed class RecoilPictures : MotionPictures
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Bilder()
        {
            foreach (bool aimed in new[] { false, true })
            {
                foreach (var name in new[] { "Sturmgewehr", "Schrotflinte" })
                {
                    Equip(name);
                    yield return Ready();
                    Weapon.SetAim(aimed);
                    yield return new WaitForSeconds(0.5f);
                    Weapon.SetTrigger(true, true);
                    yield return Film(0.03f, 0.08f, 0.3f, 0.6f);
                    Weapon.SetTrigger(false, false);
                }
            }
            SaveSheet("81_rueckstoss");
        }
    }
}
