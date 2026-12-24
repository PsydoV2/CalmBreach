using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Handgriffe für Aufgeben, Geiselnahme und Geleit.</summary>
    public abstract class PeopleFixture : PictureFixture
    {
        protected override string Scene => Game.HouseScene;
        protected override bool StrongNerves => false;

        /// <summary>Hält die Waffe ruhig auf jemanden.</summary>
        protected IEnumerator KeepAiming(TargetDummy dummy, System.Func<bool> done, float seconds, string what)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end)
            {
                Weapon.SetAim(true);
                Look.LookAt(dummy.head.position + Vector3.up * 0.1f);
                yield return null;
            }
            Assert.IsTrue(done(), what);
        }

        protected static TargetDummy[] Others(Enemy but) => Mission.enemies.Where(e => e != but).Select(e => e.dummy).ToArray();

        protected static void Hurt(TargetDummy dummy, float damage) =>
            Bone(dummy, "Brust").TakeHit(new HitInfo { Point = dummy.chest.position, Normal = Vector3.back, Direction = Vector3.forward, Damage = damage, ImpactFactor = 1f });

        /// <summary>Stellt eine Geiselnahme im Schlafzimmer her.</summary>
        protected IEnumerator Standoff(System.Action<Enemy, Hostage> ready)
        {
            var enemy = Only("Schlafzimmer 1", -3.2f, 11.2f, 270f);
            enemy.Nerve = 5f;
            Mission.ThreatDice = 0f;
            Stand(-5.2f, 9.75f, new Vector3(-4.7f, 1f, 13f));
            yield return Until(() => enemy.Gripping, 8f, "hält die Geisel fest");
            Assert.AreSame(Mission.hostages[0], enemy.Captive);
            ready(enemy, enemy.Captive);
        }

        /// <summary>Führt den Spieler ohne Körper den Weg entlang, Türen bleiben zu.</summary>
        protected IEnumerator Glide(Vector3 goal, float speed)
        {
            Player.motor.enabled = false;
            var path = new NavMeshPath();
            NavMesh.SamplePosition(Player.transform.position, out var a, 1f, NavMesh.AllAreas);
            NavMesh.SamplePosition(goal, out var b, 1f, NavMesh.AllAreas);
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "Weg nach " + goal);
            foreach (var corner in path.corners)
                while (Vector3.Distance(Player.transform.position, corner) > 0.05f)
                {
                    Player.transform.position = Vector3.MoveTowards(Player.transform.position, corner, speed * Time.deltaTime);
                    yield return null;
                }
        }

        protected static float HandHeight(TargetDummy dummy, int side) => dummy.arms[side + 2].TransformPoint(0f, -0.3f, 0f).y - dummy.head.position.y;
    }

    /// <summary>Liest am Ende des Bildes ab. Vorher stehen die Glieder in der Grundhaltung.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class AfterPose : MonoBehaviour
    {
        public System.Action read;

        void LateUpdate() => read();

        public static IEnumerator Read(System.Action read)
        {
            var reader = new GameObject("Ablesen").AddComponent<AfterPose>();
            reader.read = read;
            yield return null;
            yield return null;
            Destroy(reader.gameObject);
        }
    }

    [Category("Leute"), Category("Aufgeben")]
    public sealed class SurrenderTests : PeopleFixture
    {
        [UnityTest]
        public IEnumerator Im_Visier_gibt_er_auf_kniet_und_laesst_sich_festnehmen()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            enemy.Nerve = 0.3f;
            int all = Mission.EnemiesLeft;
            Stand(-5.8f, 1.4f, enemy.Head);
            float at = Time.time;
            yield return KeepAiming(enemy.dummy, () => enemy.Surrendered, 4f, "gibt auf");
            Debug.Log($"Leute: aufgegeben nach {Time.time - at:0.0} s");
            Assert.AreEqual(0, enemy.ShotsFired);
            Assert.IsNull(enemy.gun.transform.parent, "Waffe losgelassen");
            Weapon.SetAim(false);
            yield return new WaitForSeconds(1.1f);
            // Neben ihm stehen Sessel und Couchtisch: Sie darf auch dort liegen, aber nicht an ihm lehnen oder schweben.
            yield return Until(() => enemy.gun.body.linearVelocity.magnitude < 0.05f, 2f, "Waffe kommt zur Ruhe");
            var lies = enemy.gun.shape.bounds;
            var under = Physics.OverlapBox(lies.center + Vector3.down * 0.03f, lies.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => c != enemy.gun.shape).ToArray();
            Debug.Log($"Leute: Waffe liegt auf {lies.min.y:0.00} m bei {string.Join(", ", under.Select(c => c.name))}");
            Assert.Less(lies.max.y, 0.95f, "liegt, statt aufrecht zu lehnen");
            Assert.IsTrue(under.Any(c => c.GetComponentInParent<TargetDummy>() == null), "liegt auf Boden oder Möbel");
            float right = -1f, left = -1f;
            yield return AfterPose.Read(() => (right, left) = (HandHeight(enemy.dummy, 0), HandHeight(enemy.dummy, 1)));
            Assert.Greater(right, 0f, "rechte Hand oben");
            Assert.Greater(left, 0f, "linke Hand oben");
            yield return Until(() => enemy.body.KneesBlend > 0.95f, 4f, "kniet");
            Assert.AreEqual(all, Mission.EnemiesLeft, "zählt erst nach der Festnahme");

            // Lärm und Schüsse bringen ihn nicht wieder auf
            for (int i = 0; i < 3; i++)
            {
                Look.LookAt(new Vector3(-7.5f, 1.4f, 7f));
                Weapon.SetTrigger(false, true);
                yield return new WaitForSeconds(0.8f);
            }
            Assert.IsTrue(enemy.Surrendered && !enemy.Attacking && !enemy.Sees);
            Assert.AreEqual(0, enemy.ShotsFired, "schießt nie wieder");

            Stand(-5.8f, 3.9f, enemy.dummy.head.position);
            yield return new WaitForSeconds(0.8f);
            float off = 180f;
            yield return AfterPose.Read(() => off = Vector3.Angle(-Flat(enemy.dummy.head.forward), Flat(Look.cam.transform.position - enemy.dummy.head.position)));
            Assert.Less(off, 25f, "der Kopf folgt dem Spieler");
            Player.interaction.SetInput(false);
            Assert.AreEqual("Halten: Festnehmen", Player.interaction.Hint);
            yield return HoldF(0.4f);
            Assert.IsFalse(enemy.Arrested, "erst nach dem Halten");
            yield return new WaitForSeconds(1f);
            yield return HoldF(Arrest.TieTime + 0.2f);
            Assert.IsTrue(enemy.Arrested);
            Assert.AreEqual(all - 1, Mission.EnemiesLeft);
            Assert.AreEqual(1, Mission.Arrests);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(enemy.body.ties.All(t => t.activeInHierarchy), "Kabelbinder zu sehen");
            float back = -1f;
            yield return AfterPose.Read(() => back = Enumerable.Range(2, 2).Min(i => enemy.dummy.chest.InverseTransformPoint(enemy.dummy.arms[i].TransformPoint(0f, -0.3f, 0f)).z));
            Assert.Greater(back, 0.1f, "Hände auf dem Rücken");
            Assert.IsNull(Player.interaction.Thing);
        }

        [UnityTest]
        public IEnumerator Wer_gute_Nerven_hat_kaempft_und_die_Lage_entscheidet()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            enemy.Nerve = 5f;
            Stand(-5.8f, 1.4f, enemy.Head);
            float surprised = 0f;
            yield return KeepAiming(enemy.dummy, () => { surprised = Mathf.Max(surprised, enemy.Fear); return enemy.ShotsFired > 0; }, 6f, "schießt");
            yield return KeepAiming(enemy.dummy, () => !enemy.Attacking && Time.time > 0f, 3f, "Pause");
            enemy.dummy.Stun(2f);
            float dazed = 0f, hurt = 0f, alone = 0f;
            float until = Time.time + 1f;
            yield return KeepAiming(enemy.dummy, () => { dazed = Mathf.Max(dazed, enemy.Fear); return Time.time > until; }, 2f, "geblendet");
            Hurt(enemy.dummy, 40f);
            until = Time.time + 0.8f;
            yield return KeepAiming(enemy.dummy, () => { hurt = Mathf.Max(hurt, enemy.Fear); return Time.time > until; }, 2f, "angeschossen");
            foreach (var other in Others(enemy)) Fell(other);
            until = Time.time + 0.8f;
            yield return KeepAiming(enemy.dummy, () => { alone = Mathf.Max(alone, enemy.Fear); return Time.time > until; }, 2f, "allein");
            Debug.Log($"Leute: Angst überrascht {surprised:0.00}, geblendet {dazed:0.00}, dazu verletzt {hurt:0.00}, dazu allein {alone:0.00}");
            Assert.That(surprised, Is.InRange(0.6f, 0.95f), "eine faire Chance, keine Sicherheit");
            Assert.Greater(dazed, 0.65f);
            Assert.Greater(hurt, dazed + 0.15f);
            Assert.Greater(alone, hurt + 0.3f);
            Assert.IsFalse(enemy.Surrendered);
        }

        [UnityTest]
        public IEnumerator Ohne_Druck_gibt_niemand_auf_und_Stufe_und_Panzer_machen_es_seltener()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            enemy.Nerve = 0.35f;
            Stand(-5.8f, 1.4f, new Vector3(-7.8f, 1.4f, 4f));
            yield return Until(() => enemy.ShotsFired > 0, 8f, "schießt, wenn niemand auf ihn zielt");
            Assert.IsFalse(enemy.Surrendered);
            Assert.Greater(Challenge.Of(Difficulty.Fordernd).Grit, Challenge.Of(Difficulty.Gelassen).Grit);
            Assert.Greater(Challenge.Of(Difficulty.Meisterlich).Grit, Challenge.Of(Difficulty.Fordernd).Grit);
            Assert.Less(Challenge.Of(Difficulty.Gelassen).Threat, Challenge.Of(Difficulty.Fordernd).Threat);
        }

        [UnityTest]
        public IEnumerator Aufgegebene_zu_erschiessen_bringt_nichts_und_kostet_den_besten_Rang()
        {
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            Stand(-5.8f, 1.4f, enemy.Head);
            enemy.Surrender();
            yield return new WaitForSeconds(2.6f);
            Game.I.clock.AddCharge(-0.5f);
            float charge = Game.I.clock.Charge;
            int streak = Game.I.Streak, hits = Mission.Hits;
            for (int i = 0; i < 12 && enemy.Alive; i++)
            {
                if (Weapon.Ammo == 0) Weapon.Refill();
                yield return Shoot(enemy.dummy, "Brust");
            }
            Assert.IsFalse(enemy.Alive);
            Assert.AreEqual(1, Mission.ShotYielded);
            Assert.AreEqual(streak, Game.I.Streak, "kein Kill");
            Assert.AreEqual(hits, Mission.Hits);
            Assert.Less(Game.I.clock.Charge, charge + 0.115f, "kein Vorrat dafür");

            foreach (var other in Others(enemy)) Fell(other);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSecondsRealtime(2.4f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
            Assert.AreNotEqual("Meisterhaft", Game.I.hud.Rank);
        }

        [UnityTest]
        public IEnumerator Wer_kniet_wird_nach_einer_ruhigen_Weile_von_allein_uebernommen()
        {
            var enemy = Mission.enemies[0];
            enemy.Surrender();
            foreach (var other in Others(enemy)) Fell(other);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "Zeit für die Festnahme");
            yield return Until(() => Mission.Outcome == Outcome.Geschafft, 9f, "endet von allein");
            Assert.AreEqual(1, Mission.Arrests);
            Assert.AreEqual(0, Mission.EnemiesLeft);
        }

        [UnityTest]
        public IEnumerator Zielperson_flieht_oder_gibt_auf_statt_zu_kaempfen()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Gegner Zielperson.prefab");
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            var place = new GameObject("Platz").transform;
            place.SetPositionAndRotation(new Vector3(-5.8f, 0f, 5.2f), Quaternion.Euler(0f, 180f, 0f));
            var person = Object.Instantiate(prefab).GetComponent<Enemy>();
            person.places = new[] { place };
            Mission.enemies = Mission.enemies.Append(person).ToArray();
            var goal = new GameObject("Ziel").AddComponent<ArrestTarget>();
            goal.person = person;
            Stand(0f, -7f, Vector3.zero);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(person.evasive);
            Assert.AreEqual("0/1", goal.Status);

            // Sieht den Spieler, der die Waffe unten hält: läuft weg, schießt nie
            Stand(-3f, 1.2f, person.Head);
            var from = person.transform.position;
            yield return Until(() => Flat(person.transform.position - from).magnitude > 1.2f, 6f, "weicht aus");
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0, person.ShotsFired);

            person.Post(new Vector3(-5.8f, 0f, 5.2f), 180f);
            Stand(-5.8f, 1.8f, person.Head);
            yield return KeepAiming(person.dummy, () => person.Surrendered, 4f, "gibt auf");
            Assert.IsFalse(goal.Done, "erst festnehmen");
            Assert.IsFalse(goal.Done || goal.Failed);
            person.Arrest();
            Assert.IsTrue(goal.Done);
            Assert.IsFalse(goal.Critical);
            Fell(person.dummy);
            Assert.IsTrue(goal.Failed && !goal.Done && !goal.Critical);
#else
            yield break;
#endif
        }
    }

    [Category("Leute")]
    public sealed class StandoffTests : PeopleFixture
    {
        [UnityTest]
        public IEnumerator Wer_ruhig_zielt_und_wartet_dem_ergibt_er_sich()
        {
            Enemy enemy = null;
            Hostage hostage = null;
            yield return Standoff((e, h) => (enemy, hostage) = (e, h));
            Assert.IsFalse(hostage.Ready, "lässt sich so nicht befreien");
            float health = hostage.dummy.Health, at = Time.time;
            yield return KeepAiming(enemy.dummy, () => enemy.Surrendered, 12f, "gibt auf");
            Debug.Log($"Leute: Geiselnahme aufgegeben nach {Time.time - at:0.0} s");
            Assert.That(Time.time - at, Is.InRange(3f, 9f));
            Assert.AreEqual(0, enemy.ShotsFired);
            Assert.AreEqual(health, hostage.dummy.Health);
            Assert.IsNull(hostage.Captor);
            Assert.IsTrue(hostage.Ready);
            Assert.IsFalse(Mission.MayThreaten, "nur einmal je Einsatz");
        }

        [UnityTest]
        public IEnumerator Ohne_Eingreifen_geschieht_der_Geisel_nichts()
        {
            Enemy enemy = null;
            Hostage hostage = null;
            yield return Standoff((e, h) => (enemy, hostage) = (e, h));
            float health = hostage.dummy.Health;
            Stand(0f, -7f, Vector3.zero);
            yield return new WaitForSeconds(12f);
            Assert.IsTrue(hostage.dummy.Alive);
            Assert.AreEqual(health, hostage.dummy.Health);
            Assert.AreEqual(0, enemy.ShotsFired);
        }

        [UnityTest]
        public IEnumerator Gezielter_Schuss_beendet_es_die_Geisel_deckt_ihn_nur_teilweise()
        {
            Enemy enemy = null;
            Hostage hostage = null;
            yield return Standoff((e, h) => (enemy, hostage) = (e, h));
            yield return new WaitForSeconds(1f);
            var eye = Look.cam.transform.position;
            Physics.SyncTransforms();
            int his = 0, hers = 0;
            foreach (var shape in enemy.dummy.bones.Select(b => b.GetComponent<Collider>()))
                foreach (float up in new[] { -0.7f, 0f, 0.7f })
                {
                    var point = shape.bounds.center + Vector3.up * (shape.bounds.extents.y * up);
                    if (!Physics.Raycast(eye, point - eye, out var hit, 20f, Layers.ShotMask)) continue;
                    var owner = hit.collider.GetComponentInParent<TargetDummy>();
                    if (owner == enemy.dummy) his++;
                    else if (owner == hostage.dummy) hers++;
                }
            Debug.Log($"Leute: von ihm frei {his}, verdeckt {hers}");
            Assert.Greater(his, 3);
            Assert.Greater(hers, 3);
            float health = hostage.dummy.Health;
            yield return Aim();
            yield return Shoot(enemy.dummy, "Kopf");
            Assert.IsFalse(enemy.Alive, "der Kopf ist frei");
            Assert.AreEqual(health, hostage.dummy.Health);
            Assert.IsNull(hostage.Captor);
        }

        [UnityTest]
        public IEnumerator Blendung_und_Fehlschuss_und_Stuermen_loesen_den_Griff([Values("Blendung", "Fehlschuss", "Stürmen")] string how)
        {
            Feel.enemyDamage = 0f;
            Enemy enemy = null;
            Hostage hostage = null;
            yield return Standoff((e, h) => (enemy, hostage) = (e, h));
            yield return new WaitForSeconds(0.8f);
            float health = hostage.dummy.Health, at = Time.time;
            if (how == "Blendung") enemy.dummy.Stun(3f);
            else if (how == "Fehlschuss")
            {
                Look.LookAt(enemy.Head + Vector3.up * 0.7f);
                Weapon.SetTrigger(false, true);
            }
            else
            {
                Player.motor.enabled = true;
                yield return null;
                float end = Time.time + 2f;
                while (enemy.Threatening && Time.time < end)
                {
                    Look.LookAt(hostage.dummy.head.position);
                    Player.motor.SetInput(Vector2.up, false, false, false);
                    yield return null;
                }
                Player.motor.SetInput(Vector2.zero, false, false, false);
            }
            yield return Until(() => !enemy.Threatening, 0.5f, "lässt los");
            Assert.IsNull(hostage.Captor);
            float loose = Time.time;
            if (how != "Blendung")
            {
                yield return Until(() => enemy.ShotsFired > 0, 8f, "kämpft normal weiter");
                Assert.Greater(Time.time - loose, Feel.enemyReactionTime - 0.05f, "mit der vollen Reaktionszeit");
            }
            else
            {
                enemy.Nerve = 0.2f;
                yield return KeepAiming(enemy.dummy, () => enemy.Surrendered, 2f, "geblendet gibt er leicht auf");
            }
            Assert.IsTrue(hostage.dummy.Alive);
            Assert.AreEqual(health, hostage.dummy.Health);
        }
    }

    [Category("Leute")]
    public sealed class EscortTests : PeopleFixture
    {
        [TearDown]
        public void Normal() => Time.timeScale = 1f;

        static void Fast(float scale)
        {
            Game.I.clock.enabled = false;
            Time.timeScale = scale;
        }

        [UnityTest]
        public IEnumerator Befreite_folgen_durch_geschlossene_Tueren_und_sind_draussen_gerettet()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(-5f, 10.6f, new Vector3(-4.7f, 1f, 13f));
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Mission.hostages.All(h => h.Up));
            Assert.AreEqual(2, Mission.HostagesFree);
            Assert.AreEqual(0, Mission.HostagesSafe);
            yield return Glide(new Vector3(0f, 0f, 1f), 2.4f);
            yield return new WaitForSeconds(4f);
            foreach (var hostage in Mission.hostages)
            {
                float distance = Flat(hostage.transform.position - Player.transform.position).magnitude;
                Debug.Log($"Leute: {hostage.name} {distance:0.0} m hinter dem Spieler");
                Assert.That(distance, Is.InRange(0.8f, 4.6f), hostage.name);
            }
            yield return Glide(Mission.Exit, 2.4f);
            yield return Until(() => Mission.HostagesSafe == 2, 12f, "beide draußen: " + string.Join(", ", Mission.hostages.Select(h => h.transform.position)));
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "die Gegner sind noch da");
        }

        [UnityTest]
        public IEnumerator Warte_hier_und_Komm_mit_mit_einem_Druck()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var hostage = Mission.hostages[0];
            Stand(-4.7f, 11.6f, hostage.dummy.head.position);
            yield return null;
            yield return HoldF(Hostage.UntieTime + 1.6f);
            Assert.IsTrue(hostage.Up);
            Assert.IsFalse(hostage.escort.Waiting, "Weiterhalten schaltet nicht um");
            yield return new WaitForSeconds(0.5f);
            Look.LookAt(hostage.dummy.head.position);
            Player.interaction.SetInput(false);
            Assert.AreEqual("Warte hier", Player.interaction.Hint);
            yield return HoldF(0.3f);
            Assert.IsTrue(hostage.escort.Waiting);
            Assert.AreEqual("Komm mit", Player.interaction.Hint);
            var stood = hostage.transform.position;
            yield return Glide(new Vector3(0f, 0f, 8.5f), 3f);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Flat(hostage.transform.position - stood).magnitude, 1.3f, "wartet");
            hostage.escort.Toggle();
            yield return Until(() => Flat(hostage.transform.position - Player.transform.position).magnitude < 3f, 8f, "kommt nach");
        }

        [UnityTest]
        public IEnumerator Macht_Platz_und_duckt_sich_bei_Schuessen()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            foreach (var door in Object.FindObjectsByType<Door>()) door.gameObject.SetActive(false);
            var hostage = Mission.hostages[0];
            hostage.Untie(5f);
            Stand(-4.7f, 11.2f, hostage.dummy.head.position);
            yield return new WaitForSeconds(1.2f);
            Assert.IsFalse(hostage.escort.Ducking);
            float tall = hostage.dummy.head.position.y;
            Weapon.SetTrigger(false, true);
            Look.LookAt(new Vector3(-7.5f, 1.4f, 11f));
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(hostage.escort.Ducking);
            Assert.Less(hostage.dummy.head.position.y, tall - 0.15f, "duckt sich");
            yield return Until(() => !hostage.escort.Ducking, 4f, "richtet sich wieder auf");

            // Durch den Flur auf sie zu: Sie gibt die Bahn frei.
            yield return Glide(new Vector3(0f, 0f, 8.5f), 2.4f);
            yield return Glide(new Vector3(4.5f, 0f, 8.5f), 2.4f);
            yield return new WaitForSeconds(2f);
            Player.motor.enabled = true;
            yield return null;
            var aim = hostage.transform.position;
            float nearest = 100f;
            for (float end = Time.time + 3f; Time.time < end && Player.transform.position.x > aim.x - 1f;)
            {
                Look.LookAt(new Vector3(aim.x - 6f, 1.5f, aim.z));
                Player.motor.SetInput(Vector2.up, false, false, false);
                yield return null;
                nearest = Mathf.Min(nearest, Flat(hostage.transform.position - Player.transform.position).magnitude);
            }
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Debug.Log($"Leute: geringster Abstand beim Entgegenkommen {nearest:0.00} m");
            Assert.Greater(nearest, 0.42f, "weicht aus");
        }

        [UnityTest]
        public IEnumerator Nach_dem_letzten_Gegner_gehen_alle_von_allein_hinaus()
        {
            Mission.hostages[0].Untie(5f);
            yield return new WaitForSeconds(1.2f);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            yield return Until(() => Mission.hostages[0].escort.Safe, 25f, "im Freien");
            Assert.AreEqual(1, Mission.HostagesSafe);
            Assert.AreEqual(Outcome.Offen, Mission.Outcome, "eine ist noch gefesselt");
            Mission.hostages[1].Untie(5f);
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome, "auf dem Weg nach draußen genügt");
            Assert.AreEqual(2, Mission.HostagesSafe);
        }
    }

    /// <summary>Auf jeder Karte mit wechselnden Verstecken: Alle finden allein hinaus.</summary>
    public abstract class HideoutTests : PeopleFixture
    {
        [TearDown]
        public void Normal() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator Aus_jedem_Versteck_findet_jeder_ueber_die_Treppen_hinaus()
        {
            var slow = new List<string>();
            int many = Mission.hostages.Length, spotCount = Mission.hostageSpots.Length;
            for (int round = 0; round * many < spotCount; round++)
            {
                if (round > 0)
                {
                    Time.timeScale = 1f;
                    yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Scene);
                    yield return null;
                    Find();
                    yield return new WaitForSeconds(0.4f);
                }
                Mission.ThreatDice = 1f;
                for (int i = 0; i < many; i++)
                {
                    var spot = Mission.hostageSpots[(round * many + i) % spotCount];
                    Mission.hostages[i].transform.SetPositionAndRotation(spot.position, spot.rotation);
                }
                foreach (var hostage in Mission.hostages.Skip(1)) hostage.Untie(5f);
                // Die erste bleibt gefesselt, bis die anderen fast da sind, sonst wäre der Einsatz vorbei.
                foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
                Game.I.clock.enabled = false;
                Time.timeScale = 3f;
                float at = Time.time;
                var spots = Mission.hostages.ToDictionary(h => h, h => h.transform.position);
                foreach (var group in new[] { Mission.hostages.Skip(1).ToArray(), Mission.hostages.Take(1).ToArray() })
                {
                    foreach (var hostage in group) hostage.Untie(5f);
                    at = Time.time;
                    while (group.Any(h => !h.escort.Safe) && Time.time < at + 60f) yield return null;
                    foreach (var hostage in group)
                    {
                        Debug.Log($"Leute: von {spots[hostage]} {(hostage.escort.Safe ? "draußen" : "hängt bei " + hostage.transform.position)} nach {Time.time - at:0} s");
                        if (!hostage.escort.Safe) slow.Add($"{spots[hostage]} hängt bei {hostage.transform.position}");
                    }
                }
            }
            Assert.IsEmpty(slow, string.Join("; ", slow));
        }
    }

    [Category("Geleit")]
    public sealed class OfficeEscortTests : HideoutTests
    {
        protected override string Scene => Game.OfficeScene;
    }

    [Category("Geleit")]
    public sealed class WarehouseEscortTests : HideoutTests
    {
        protected override string Scene => Game.WarehouseScene;
    }

    [Category("Geleit2")]
    public sealed class InstituteEscortTests : HideoutTests
    {
        protected override string Scene => Game.InstituteScene;
    }

    [Category("Geleit")]
    public sealed class HotelEscortTests : HideoutTests
    {
        protected override string Scene => Game.HotelScene;

        [UnityTest]
        public IEnumerator Vier_folgen_dem_Spieler_durch_Haus_und_Treppe()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(0f, 8.2f, new Vector3(0f, 1.5f, 5f));
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            Game.I.clock.enabled = false;
            Time.timeScale = 2f;
            yield return new WaitForSeconds(1.2f);
            // Der Spieler läuft nacheinander alle ab, dann mit allen über beide Treppen.
            foreach (var hostage in Mission.hostages) yield return Glide(hostage.transform.position, 2.6f);
            foreach (var goal in new[] { new Vector3(-12f, 3f, 8.2f), new Vector3(13f, 3f, 10.2f), new Vector3(13f, 0f, 10.4f), new Vector3(0f, 0f, 4f) })
            {
                yield return Glide(goal, 2.4f);
                yield return new WaitForSeconds(7f);
                foreach (var hostage in Mission.hostages)
                    Assert.Less(Vector3.Distance(hostage.transform.position, Player.transform.position), 7f, $"{hostage.name} bei {hostage.transform.position}, Spieler {Player.transform.position}");
            }
        }
    }
}
