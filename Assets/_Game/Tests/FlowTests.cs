using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Misst, ob sich Blick und Waffe ohne Kanten bewegen. Gemessen wird der größte Tempowechsel von einem Bild zum nächsten.</summary>
    [Category("Fluss")]
    public sealed class FlowTests : MissionFixture
    {
        const int Rate = 165;
        protected override string Scene => Game.HotelScene;

        [SetUp]
        public void Steady() => Time.captureFramerate = Rate;

        [TearDown]
        public void Free() => Time.captureFramerate = 0;

        Transform Eye => Look.cam.transform;

        IEnumerator Place(float x, float floor, float z, Vector3 direction)
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var hostage in Mission.hostages) hostage.gameObject.SetActive(false);
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            Stand(x, z, new Vector3(x, floor + 1.7f, z) + direction * 5f, floor);
            Player.motor.enabled = true;
            yield return new WaitForSeconds(0.6f);
        }

        /// <summary>Größter Sprung der Geschwindigkeit in m/s je Bild.</summary>
        static float Jolt(IReadOnlyList<Vector3> path)
        {
            float worst = 0f;
            for (int i = 2; i < path.Count; i++) worst = Mathf.Max(worst, (path[i] - 2f * path[i - 1] + path[i - 2]).magnitude * Rate);
            return worst;
        }

        IEnumerator Walk(Vector2 move, float seconds, List<Vector3> eye, List<Vector3> gun, bool sprint = false)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                Player.motor.SetInput(move, sprint, false, false);
                yield return null;
                eye.Add(Eye.position);
                gun.Add(Arsenal.Current.transform.localPosition);
            }
        }

        [UnityTest]
        public IEnumerator Treppen_heben_den_Blick_ohne_Stufen()
        {
            const float up = 3.2f;
            yield return Place(0f, up, 15.4f, Vector3.back);
            var down = new List<Vector3>();
            var ignored = new List<Vector3>();
            yield return Walk(Vector2.up, 1.5f, down, ignored);
            Look.LookAt(Eye.position + Vector3.forward);
            var rise = new List<Vector3>();
            yield return Walk(Vector2.up, 1.2f, rise, ignored);
            Player.motor.SetInput(Vector2.zero, false, false, false);
            static List<Vector3> Height(List<Vector3> path) => path.Select(p => Vector3.up * p.y).ToList();
            float a = Jolt(Height(down)), b = Jolt(Height(rise));
            Debug.Log($"Fluss: Treppe ab {a:0.00}, auf {b:0.00} m/s je Bild, Höhe {down[0].y - down[^1].y:0.0} m");
            Assert.Greater(down[0].y - down[^1].y, 1f, "ist die Treppe gelaufen");
            Assert.Less(Mathf.Max(a, b), 0.5f);
        }

        [UnityTest]
        public IEnumerator Gang_der_Waffe_hat_keine_Kanten()
        {
            yield return Place(-12f, 0f, 8.2f, Vector3.right);
            var eye = new List<Vector3>();
            var gun = new List<Vector3>();
            yield return Walk(Vector2.up, 1f, eye, gun);
            eye.Clear();
            gun.Clear();
            yield return Walk(Vector2.up, 1.8f, eye, gun);
            Player.motor.SetInput(Vector2.zero, false, false, false);
            float hand = Jolt(gun), head = Jolt(eye);
            Debug.Log($"Fluss: Gang Waffe {hand * 100f:0.00}, Blick {head * 100f:0.00} cm/s je Bild");
            Assert.Greater(gun.Max(p => p.y) - gun.Min(p => p.y), 0.004f, "Waffe geht mit");
            Assert.Less(hand, 0.02f);
            Assert.Less(head, 0.1f, "auch in der Tür läuft man glatt durch");
        }

        [UnityTest]
        public IEnumerator Anlaufen_ist_sofort_da_und_Anhalten_rollt_weich_aus()
        {
            yield return Place(-10f, 0f, 8.2f, Vector3.right);
            var eye = new List<Vector3>();
            var gun = new List<Vector3>();
            float from = Player.transform.position.x;
            yield return Walk(Vector2.up, 0.1f, eye, gun);
            float first = Player.transform.position.x - from;
            yield return Walk(Vector2.up, 0.6f, eye, gun);
            from = Player.transform.position.x;
            yield return Walk(Vector2.zero, 0.6f, eye, gun);
            float glide = Player.transform.position.x - from;
            float end = Mathf.Abs(eye[^1].x - eye[^2].x) * Rate;
            Debug.Log($"Fluss: nach 0,1 s {first * 100f:0} cm gelaufen, Auslauf {glide * 100f:0} cm, härtester Wechsel waagerecht {Jolt(eye.Select(p => Vector3.right * p.x).ToList()):0.00}, senkrecht {Jolt(eye.Select(p => Vector3.up * p.y).ToList()):0.00}, quer {Jolt(eye.Select(p => Vector3.forward * p.z).ToList()):0.00} m/s je Bild");
            Assert.Greater(first, Feel.walkSpeed * 0.035f, "reagiert sofort");
            Assert.That(glide, Is.InRange(0.15f, 0.55f), "rollt aus, rutscht aber nicht");
            Assert.Less(end, 0.05f, "steht am Ende");
        }

        [UnityTest]
        public IEnumerator Durch_Tueren_gleitet_man_auch_neben_der_Mitte()
        {
            foreach (float z in new[] { 7.95f, 8.05f, 8.15f, 8.25f, 8.35f, 8.45f })
            {
                yield return Place(-8f, 0f, z, Vector3.right);
                float slowest = 100f, sideways = 0f;
                var last = Player.transform.position;
                for (float begun = Time.time; Time.time < begun + 4.2f / Feel.walkSpeed;)
                {
                    Player.motor.SetInput(Vector2.up, false, false, false);
                    yield return null;
                    var now = Player.transform.position;
                    if (Time.time > begun + 0.35f) slowest = Mathf.Min(slowest, (now.x - last.x) * Rate);
                    sideways = Mathf.Max(sideways, Mathf.Abs(now.z - last.z) * Rate);
                    last = now;
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
                Debug.Log($"Fluss: Tür bei z {z:0.00}, langsamster Moment {slowest:0.0} m/s, seitlich {sideways:0.0} m/s, Ende {last.x:0.0} {last.z:0.00}");
                Assert.Greater(last.x, -4.5f, "ist durch die Tür");
                Assert.Greater(slowest, Feel.walkSpeed * 0.7f);
            }
        }

        [UnityTest]
        public IEnumerator Umsehen_laesst_die_Waffe_weich_nachschwingen()
        {
            yield return Place(-10f, 0f, 8.2f, Vector3.right);
            Feel.lookSmoothing = 0f; // hier zählt nur die Waffe
            var turn = new List<Vector3>();
            float begun = Time.time;
            while (Time.time < begun + 1.4f)
            {
                if (Time.time < begun + 0.4f) Look.AddLook(new Vector2(36f / Feel.mouseSensitivity, 0f));
                yield return null;
                var euler = Arsenal.Current.transform.localEulerAngles;
                turn.Add(new Vector3(0f, Mathf.DeltaAngle(0f, euler.y), 0f));
            }
            // Kurz nach dem Ausschwingen gemessen, später verschiebt der Atem die Ruhelage.
            float rest = turn[turn.Count * 2 / 3].y, lag = turn.Min(t => t.y) - rest, over = turn.Max(t => t.y) - rest;
            Debug.Log($"Fluss: Waffe hinkt {-lag:0.0} Grad nach, schwingt {over:0.0} Grad über, Kante {Jolt(turn):0.0} Grad/s je Bild");
            Assert.That(-lag, Is.InRange(0.8f, 6f));
            Assert.That(over, Is.InRange(0.05f, 1.5f));
            Assert.Less(Jolt(turn), 25f);
        }

        [UnityTest]
        public IEnumerator Zoom_beim_Zielen_beginnt_und_endet_weich()
        {
            yield return Place(-10f, 0f, 8.2f, Vector3.right);
            var fov = new List<Vector3>();
            for (float end = Time.time + 1.2f; Time.time < end;)
            {
                Arsenal.Current.SetAim(end - Time.time > 0.6f);
                yield return null;
                fov.Add(Vector3.right * Look.cam.fieldOfView);
            }
            Debug.Log($"Fluss: Zoom {Jolt(fov):0.0} Grad/s je Bild, Hub {fov.Max(p => p.x) - fov.Min(p => p.x):0.0} Grad");
            Assert.Less(Jolt(fov), 45f);
        }

        [UnityTest]
        public IEnumerator Treffer_halten_die_Welt_kurz_an_aber_nie_den_Spieler()
        {
            Time.captureFramerate = 0;
            yield return Place(-12f, 0f, 8.2f, Vector3.right);
            var ignored = new List<Vector3>();
            yield return Walk(Vector2.up, 0.6f, ignored, ignored);
            float from = Player.transform.position.x, begun = Time.realtimeSinceStartup;
            Game.I.clock.Hitstop(120f);
            float world = Time.time;
            while (Game.I.clock.InHitstop)
            {
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
            }
            float passed = Time.realtimeSinceStartup - begun, speed = (Player.transform.position.x - from) / passed;
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Debug.Log($"Fluss: Tempo während Hitstop {speed:0.0} m/s, Welt lief {(Time.time - world) / passed * 100f:0} %");
            Assert.Greater(speed, Feel.walkSpeed * 0.75f);
            Assert.Less(Time.time - world, passed * 0.4f);
        }
    }
}
