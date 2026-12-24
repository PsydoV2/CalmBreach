using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Pumpflinte, Rauch, Sprengladung und Türkamera am Schießstand.</summary>
    [Category("Geraet2")]
    public sealed class UtilityTests : RangeFixture
    {
        static PerforatedPanel Drywall => Object.FindObjectsByType<PerforatedPanel>().First(p => p.name == "Trockenbau hinten");
        static Door LeftDoor => Object.FindObjectsByType<Door>().OrderBy(d => d.transform.position.x).First();

        void Stand(Vector3 position, Vector3 lookAt)
        {
            Player.motor.enabled = false;
            Player.transform.position = position;
            Physics.SyncTransforms();
            Look.LookAt(lookAt);
        }

        IEnumerator TakeShotgun()
        {
            Arsenal.Loadout.primary = "Schrotflinte";
            Arsenal.Apply(Arsenal.Loadout);
            Weapon = Arsenal.primary;
            Assert.AreEqual("Schrotflinte", Weapon.data.name);
            yield return new WaitForSeconds(0.6f);
        }

        IEnumerator TakeCharge()
        {
            Arsenal.Loadout.special = SpecialKind.Sprengladung;
            Arsenal.Apply(Arsenal.Loadout);
            Arsenal.Select(2);
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(Arsenal.charge, Arsenal.Current);
            Assert.IsTrue(Arsenal.charge.Ready);
        }

        /// <summary>Drückt gegen den Punkt, auf den der Blick zeigt, bis die Ladung klebt.</summary>
        IEnumerator Place()
        {
            var charge = Arsenal.charge;
            float end = Time.time + 2.5f;
            yield return null;
            Assert.AreEqual("Halten: Ladung anbringen", charge.Prompt);
            while (charge.Placed == null && Time.time < end)
            {
                charge.SetTrigger(true, false);
                yield return null;
            }
            charge.SetTrigger(false, false);
            Assert.IsNotNull(charge.Placed, "klebt");
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator Fire(Vector3 from, Vector3 lookAt)
        {
            Stand(from, lookAt);
            yield return null;
            Assert.AreEqual("Zünden", Arsenal.charge.Prompt);
            Arsenal.charge.SetTrigger(true, true);
            yield return new WaitForSeconds(0.5f);
            Arsenal.charge.SetTrigger(false, false);
            Assert.IsNull(Object.FindAnyObjectByType<PlacedCharge>(), "ist hochgegangen");
        }

        [UnityTest]
        public IEnumerator Pumpflinte_laedt_Patrone_fuer_Patrone_und_schiesst_mittendrin()
        {
            yield return TakeShotgun();
            Assert.AreEqual(7, Weapon.Stats.magazineSize);
            Assert.AreEqual(7, Weapon.Ammo);
            Stand(new Vector3(0f, 0.05f, 2f), new Vector3(0f, 3f, 12f));
            for (int i = 0; i < 4; i++)
            {
                Weapon.SetTrigger(true, true);
                yield return null;
                Weapon.SetTrigger(false, false);
                yield return new WaitForSeconds(0.85f);
            }
            Assert.AreEqual(3, Weapon.Ammo, "ein Schuss je Druck");
            Weapon.Reload();
            int before = Weapon.Ammo, steps = 0;
            float end = Time.time + 2f;
            while (Weapon.Ammo < 5 && Time.time < end)
            {
                yield return null;
                if (Weapon.Ammo == before) continue;
                Assert.AreEqual(before + 1, Weapon.Ammo, "immer nur eine");
                before = Weapon.Ammo;
                steps++;
            }
            Assert.AreEqual(2, steps);
            Assert.IsTrue(Weapon.Reloading);
            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(Weapon.Reloading, "Abzug bricht das Laden ab");
            Assert.AreEqual(4, Weapon.Ammo, "und der Schuss geht sofort raus");
            yield return new WaitForSeconds(0.6f);
            Weapon.Reload();
            yield return new WaitForSeconds(3.2f);
            Assert.AreEqual(7, Weapon.Ammo);
            Assert.IsFalse(Weapon.Reloading);
        }

        [UnityTest]
        public IEnumerator Leer_geladen_wird_am_Ende_durchrepetiert()
        {
            yield return TakeShotgun();
            Stand(new Vector3(0f, 0.05f, 2f), new Vector3(0f, 3f, 12f));
            float end = Time.time + 9f;
            while (Weapon.Ammo > 0 && Time.time < end)
            {
                Weapon.SetTrigger(true, true);
                yield return null;
                Weapon.SetTrigger(false, false);
                yield return new WaitForSeconds(0.1f);
            }
            Assert.AreEqual(0, Weapon.Ammo);
            yield return new WaitForSeconds(0.6f);
            Weapon.Reload();
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(Weapon.Ammo, 0);
            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
            int loaded = Weapon.Ammo;
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(loaded - 1, Weapon.Ammo, "repetiert und schießt");
        }

        [UnityTest]
        public IEnumerator Pumpflinte_faellt_auf_kurze_Distanz_mit_einem_Schuss_und_oeffnet_Schloesser()
        {
            yield return TakeShotgun();
            var dummy = Groups[0].members[2];
            int down = 0;
            for (int i = 0; i < 5; i++)
            {
                Groups[0].ResetAll();
                yield return null;
                var chest = Center(Bone(dummy, "Brust"));
                Stand(new Vector3(chest.x, 0.05f, chest.z - 4f), chest);
                Weapon.Refill();
                yield return new WaitForSeconds(0.75f);
                Look.LookAt(chest);
                Weapon.SetTrigger(true, true);
                yield return null;
                Weapon.SetTrigger(false, false);
                yield return new WaitForSeconds(0.1f);
                if (!dummy.Alive) down++;
            }
            Assert.AreEqual(5, down, "aus der Hüfte auf 4 m");

            var door = LeftDoor;
            var front = door.transform.parent.position + Vector3.back * 1.5f;
            Stand(new Vector3(front.x, 0.05f, front.z), door.lockPoint.position);
            yield return new WaitForSeconds(0.75f);
            Look.LookAt(door.lockPoint.position);
            Weapon.SetTrigger(true, true);
            yield return null;
            Weapon.SetTrigger(false, false);
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(door.Breached);
        }

        [UnityTest]
        public IEnumerator Rauch_fuellt_den_Raum_bleibt_hinter_Waenden_und_vergeht()
        {
            Arsenal.Loadout.grenades = GrenadeKit.Rauch;
            Arsenal.Apply(Arsenal.Loadout);
            Assert.AreEqual(4, Arsenal.grenades.Smokes);
            Assert.AreEqual(4, Arsenal.grenades.Flashes);
            Assert.AreEqual(0, Arsenal.grenades.Frags);
            var target = Groups[0].members[1];
            Stand(new Vector3(-2.4f, 0.05f, 4.5f), target.transform.position + Vector3.up * 0.6f);
            yield return new WaitForSeconds(0.4f);
            Arsenal.grenades.Prepare(GrenadeKind.Rauch);
            Arsenal.grenades.Throw(GrenadeKind.Rauch);
            float end = Time.time + 5f;
            while (SmokeCloud.All.Count == 0 && Time.time < end) yield return null;
            Assert.AreEqual(1, SmokeCloud.All.Count, "zündet");
            Assert.AreEqual(3, Arsenal.grenades.Smokes);
            var cloud = SmokeCloud.All[0];
            var can = cloud.transform.position;
            yield return new WaitForSeconds(0.4f);
            int early = cloud.Filled;
            yield return new WaitForSeconds(6f);
            Debug.Log($"Rauch: {early} Zellen nach 0,4 s, {cloud.Filled} nach 6,4 s, {cloud.Puffs} Ballen, Dose bei {can}");
            Assert.Greater(cloud.Filled, early * 2, "zieht langsam auf");
            Assert.IsTrue(target.Alive, "tut niemandem weh");
            Assert.IsTrue(SmokeCloud.Blocks(can + new Vector3(-3f, 1.4f, 0f), can + new Vector3(3f, 1.4f, 0f)));
            Assert.IsFalse(Sight.Clear(can + new Vector3(-1.5f, 1.4f, -0.3f), can + new Vector3(1.5f, 1.4f, -0.3f)));
            yield return new WaitForSeconds(13f);
            Assert.AreEqual(0, SmokeCloud.All.Count, "ist verflogen");
        }

        /// <summary>Zeichnet die Kamera ein zweites Mal, nachdem alle ihren Rauch eingereiht haben, und wartet auf die Grafikkarte.</summary>
        [DefaultExecutionOrder(5000)]
        sealed class FrameTimer : MonoBehaviour
        {
            public Camera cam;
            public RenderTexture target;
            public Color Middle;
            public float Milliseconds;
            Texture2D pixel;

            void LateUpdate()
            {
                if (pixel == null) pixel = new Texture2D(1, 1, TextureFormat.RGBAHalf, false);
                Read(); // Rest des letzten Bildes abwarten
                var watch = System.Diagnostics.Stopwatch.StartNew();
                cam.targetTexture = target;
                cam.Render();
                Read();
                Milliseconds = (float)watch.Elapsed.TotalMilliseconds;
                Middle = pixel.GetPixel(0, 0);
                cam.targetTexture = null;
            }

            void Read()
            {
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(target.width / 2, target.height / 2, 1, 1), 0, 0);
                pixel.Apply();
                RenderTexture.active = null;
            }
        }

        /// <summary>Der Rauch steht direkt vor den Augen und füllt das ganze Bild. Abwechselnd mit und ohne gemessen, damit andere Last beide trifft.</summary>
        [UnityTest]
        public IEnumerator Bildfuellender_Rauch_bleibt_fluessig()
        {
            Stand(new Vector3(-2.4f, 0.05f, 9f), new Vector3(-2.4f, 1.5f, 13f));
            var cloud = Object.Instantiate(Arsenal.grenades.smokePrefab.cloud, new Vector3(-2.4f, 0.1f, 10f), Quaternion.identity);
            cloud.holdTime = 60f;
            cloud.Begin(null);
            yield return new WaitForSeconds(6f);
            Assert.Greater(SmokeCloud.At(Look.cam.transform.position), 0.5f, "Kamera steckt im Rauch");
            var timer = new GameObject("Stoppuhr").AddComponent<FrameTimer>();
            timer.cam = Look.cam;
            timer.target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.DefaultHDR);
            var clear = new System.Collections.Generic.List<float>();
            var smoky = new System.Collections.Generic.List<float>();
            Color plain = default, veiled = default;
            for (int i = 0; i < 160; i++)
            {
                bool with = i % 2 == 0;
                cloud.enabled = with;
                yield return null;
                if (i < 20) continue;
                (with ? smoky : clear).Add(timer.Milliseconds);
                if (with) veiled = timer.Middle; else plain = timer.Middle;
            }
            clear.Sort();
            smoky.Sort();
            float a = clear[clear.Count / 2], b = smoky[smoky.Count / 2];
            Debug.Log($"Rauch: Bild klar {a:0.00} ms, im Rauch {b:0.00} ms, {cloud.Puffs} Ballen, Bildmitte {plain} und {veiled}");
            Assert.Greater(((Vector4)(plain - veiled)).magnitude, 0.03f, "der Rauch wird mitgemessen");
            Assert.Less(b - a, 5f, "Aufpreis je Bild in Full HD");
        }

        [UnityTest]
        public IEnumerator Sprengladung_reisst_begehbares_Loch_und_wirft_um_ohne_zu_toeten()
        {
            yield return TakeCharge();
            var charge = Arsenal.charge;
            Assert.AreEqual(3, charge.Count);
            var wall = Drywall;
            var behind = Groups.SelectMany(g => g.members).First(m => m.transform.position.z > wall.transform.position.z && Mathf.Abs(m.transform.position.x - wall.transform.position.x) < 2.6f);
            float x = Mathf.Clamp(behind.transform.position.x, wall.transform.position.x - 2f, wall.transform.position.x + 2f);
            float face = wall.transform.position.z - wall.size.z * 0.5f;
            Stand(new Vector3(x, 0.05f, face - 1.1f), new Vector3(x, 1.3f, face));
            yield return Place();
            Assert.AreEqual(2, charge.Count);
            Assert.AreEqual("Erst zurücktreten", charge.Prompt);
            charge.SetTrigger(true, true);
            charge.SetTrigger(false, false);
            yield return new WaitForSeconds(0.6f);
            Assert.IsNotNull(charge.Placed, "zu nah zündet sie nicht");
            charge.Reload();
            yield return null;
            Assert.AreEqual(3, charge.Count, "abgenommen");
            yield return Place();

            yield return Fire(new Vector3(x, 0.05f, face - 3.4f), new Vector3(x, 1.2f, face));
            Assert.AreEqual(1, wall.Passages);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(behind.Alive, "niemand stirbt daran");
            Assert.IsTrue(behind.Stunned);
            Assert.IsTrue(behind.Floored, "liegt");
            Assert.Less(behind.head.position.y, 0.75f, "am Boden");

            // Wirklich hindurchgehen
            Player.motor.enabled = true;
            Look.LookAt(new Vector3(x, Look.cam.transform.position.y, face + 5f));
            float end = Time.time + 4f;
            while (Player.transform.position.z < face + 0.75f && Time.time < end)
            {
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Assert.Greater(Player.transform.position.z, face + 0.7f, "durch die Wand gegangen");

            end = Time.time + 6f;
            while (behind.Stunned && Time.time < end) yield return null;
            Assert.IsFalse(behind.Stunned);
            Assert.Greater(behind.head.position.y, 1.3f, "steht wieder");

            Player.ResetRange();
            yield return null;
            Assert.AreEqual(0, wall.Passages);
            Assert.AreEqual(1, wall.GetComponents<BoxCollider>().Length);
            Assert.IsTrue(wall.GetComponent<BoxCollider>().enabled);
            Assert.AreEqual(3, charge.Count);
        }

        [UnityTest]
        public IEnumerator Sprengladung_wirft_die_Tuer_auf_und_Zuruecksetzen_raeumt_alles_weg()
        {
            yield return TakeCharge();
            var door = LeftDoor;
            var at = door.transform.parent.position;
            Stand(new Vector3(at.x, 0.05f, at.z - 1.1f), new Vector3(at.x, 1.3f, at.z));
            yield return Place();
            Player.ResetRange();
            yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<PlacedCharge>(), "angebrachte Ladung ist weg");
            Assert.AreEqual(3, Arsenal.charge.Count);
            yield return new WaitForSeconds(0.4f);
            yield return Place();
            yield return Fire(new Vector3(at.x, 0.05f, at.z - 3f), new Vector3(at.x, 1.3f, at.z));
            Assert.IsTrue(door.Breached);
            Assert.IsTrue(Groups.SelectMany(g => g.members).All(m => m.Alive));

            Object.Instantiate(Arsenal.grenades.smokePrefab.cloud, new Vector3(0f, 0.1f, 5f), Quaternion.identity).Begin(null);
            yield return new WaitForSeconds(0.3f);
            Player.ResetRange();
            yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType<SmokeCloud>().Length);
            Assert.IsFalse(door.Breached);
        }

        [UnityTest]
        public IEnumerator Tuerkamera_schaut_unter_der_Tuer_durch_und_kommt_zurueck()
        {
            var peek = Player.interaction.doorCamera;
            var door = LeftDoor;
            var at = door.transform.parent.position;
            Stand(new Vector3(at.x, 0.05f, at.z - 1.2f), new Vector3(at.x, 1.1f, at.z));
            Player.interaction.SetInput(false);
            yield return null;
            yield return null;
            Assert.IsTrue(DoorCamera.Offers(Player.interaction));
            var head = Look.cam.transform.position;
            float end = Time.time + 1.6f;
            while (Time.time < end) { Assert.IsTrue(peek.Drive(true, Vector2.zero)); yield return null; }
            Assert.IsTrue(DoorCamera.Showing);
            Assert.AreEqual(peek.view, DoorCamera.Eye);
            Assert.IsFalse(Look.cam.enabled);
            Assert.Greater(peek.view.transform.position.z, at.z + 0.1f, "hinter der Tür");
            Assert.Less(peek.view.transform.position.y, at.y + 0.2f, "in Bodennähe");
            Assert.Less(Vector3.Distance(head, Look.cam.transform.position), 0.05f, "der Kopf bleibt davor");
            Assert.IsFalse(door.Open);
            float before = peek.view.transform.eulerAngles.y;
            for (int i = 0; i < 10; i++) { peek.Drive(true, new Vector2(60f, 0f)); yield return null; }
            end = Time.time + 0.5f;
            while (Time.time < end) { peek.Drive(true, Vector2.zero); yield return null; }
            Assert.Greater(Mathf.DeltaAngle(before, peek.view.transform.eulerAngles.y), 5f, "die Maus schwenkt");
            end = Time.time + 2f;
            while (peek.Drive(false, Vector2.zero) && Time.time < end) yield return null;
            yield return null;
            Assert.IsFalse(DoorCamera.Showing);
            Assert.IsTrue(Look.cam.enabled);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Weapon.Ready, "Waffe ist wieder oben");
            Assert.IsTrue(Weapon.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Tasten_H_und_Y_wirken()
        {
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            IEnumerator Hold(float seconds, params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                yield return null;
                yield return new WaitForSeconds(seconds);
            }
            try
            {
                Arsenal.Loadout.grenades = GrenadeKit.Rauch;
                Arsenal.Apply(Arsenal.Loadout);
                Player.enabled = true;
                var at = LeftDoor.transform.parent.position;
                Player.transform.position = new Vector3(at.x, 0.05f, at.z - 1.2f);
                Physics.SyncTransforms();
                Look.LookAt(new Vector3(at.x, 1.1f, at.z));
                yield return Hold(0.3f);
                // Physische Taste: auf deutscher Tastatur steht dort Y.
                yield return Hold(1.6f, Key.Z, Key.S);
                Assert.IsTrue(DoorCamera.Showing);
                Assert.Greater(DoorCamera.Reached, 0.9f);
                Assert.Less(Vector3.Distance(Player.transform.position, new Vector3(at.x, Player.transform.position.y, at.z - 1.2f)), 0.15f, "steht dabei still");
                yield return Hold(1.6f);
                Assert.IsFalse(DoorCamera.Showing);
                Look.LookAt(new Vector3(0f, 1.5f, 2f));
                yield return Hold(0.4f, Key.H);
                Assert.IsTrue(Arsenal.grenades.Busy);
                Assert.AreEqual(4, Arsenal.grenades.Smokes);
                yield return Hold(0.6f);
                Assert.AreEqual(3, Arsenal.grenades.Smokes);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
            }
        }

        [UnityTest]
        public IEnumerator Alte_Auswahl_laedt_weiter()
        {
            string path = Path.Combine(Application.persistentDataPath, LoadoutStore.FileName);
            File.WriteAllText(path, "{\"primary\":\"Sturmgewehr\",\"primaryParts\":[\"Rotpunkt\"],\"secondaryParts\":[\"Schalldämpfer\"],\"special\":2,\"grenades\":1,\"vest\":1,\"helmet\":1}");
            var old = LoadoutStore.Load();
            Assert.AreEqual(SpecialKind.Schild, old.special);
            Assert.AreEqual(GrenadeKit.Blend, old.grenades);
            CollectionAssert.Contains(old.secondaryParts, "Schalldämpfer");
            old.special = SpecialKind.Sprengladung;
            old.grenades = GrenadeKit.Vielseitig;
            old.primary = "Schrotflinte";
            LoadoutStore.Save(old);
            var again = LoadoutStore.Load();
            Assert.AreEqual(SpecialKind.Sprengladung, again.special);
            Assert.AreEqual(GrenadeKit.Vielseitig, again.grenades);
            Assert.AreEqual("Schrotflinte", again.primary);
            yield break;
        }
    }
}
