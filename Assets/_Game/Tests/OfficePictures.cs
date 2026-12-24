using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aus dem Büro zum Ansehen.</summary>
    [Category("Buerobilder")]
    public sealed class OfficePictures : PictureFixture
    {
        const float Up = 3f;
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Aussen()
        {
            Calm();
            yield return Shot("b1_aussen", 1.5f, -12.6f, -0.5f, 2.6f, 0f);
            yield return Shot(null, 17.5f, -12.5f, 0f, 2f, 2f);
            yield return Shot(null, -18f, -12f, -2f, 2f, 2f);
            yield return Shot(null, -18.5f, 24.5f, -4f, 2f, 16f);
            yield return Shot(null, 19.6f, 20f, 8f, 2f, 10f);
            yield return Shot(null, 4f, -6f, 0f, 2.9f, -1.7f);
            SaveSheet("b2_aussen");
            yield return Shot("b3_halle", 0f, 0.6f, 0.4f, 2.2f, 8f);
        }

        [UnityTest]
        public IEnumerator Unten()
        {
            Calm();
            yield return Shot(null, 3.4f, 9.8f, -3f, 1f, 1.5f);
            yield return Shot(null, -4.6f, 4.6f, -13f, 0.7f, 4.8f);
            yield return Shot(null, -13.4f, 9.9f, -5f, 0.8f, 1f);
            yield return Shot(null, 4.5f, 6.8f, 8f, 1f, 0.5f);
            yield return Shot(null, 9.6f, 6.7f, 13.4f, 0.8f, 0.8f);
            yield return Shot(null, 13.5f, 8.2f, -4f, 1.3f, 8.2f);
            yield return Shot(null, 4.6f, 9.6f, 6.4f, 0.9f, 13.4f);
            yield return Shot(null, 8f, 9.6f, 10f, 0.9f, 13.4f);
            SaveSheet("b4_unten");
            yield return Shot(null, 10.5f, 15.4f, 4.5f, 1f, 16.2f);
            yield return Shot(null, 3.4f, 11.5f, -1.5f, 1.2f, 15f);
            yield return Shot(null, 3.2f, 14.7f, -4f, 1.1f, 14.9f);
            yield return Shot(null, -8.2f, 11.6f, -12f, 0.9f, 17f);
            yield return Shot(null, -13f, 16.6f, -8f, 0.9f, 14.4f);
            yield return Shot(null, -5.6f, 11.5f, -6f, 0.8f, 17.5f);
            yield return Shot(null, 12.4f, 9.5f, 12.8f, 1.3f, 16f);
            yield return Shot(null, 12f, 17.4f, 12f, 1f, 10f);
            SaveSheet("b5_unten");
            yield return Plan("b6_grundriss_unten", 9f, 9.6f, 0f);
        }

        [UnityTest]
        public IEnumerator Oben()
        {
            Calm();
            yield return Shot(null, -3.4f, 10.4f, 2f, 0.2f, 2f, Up);
            yield return Shot(null, 2.6f, 10.4f, -14f, 1f, 5f, Up);
            yield return Shot(null, -4.6f, 8f, -13f, 0.7f, 1f, Up);
            yield return Shot(null, -13.4f, 4.4f, -4f, 0.9f, 4f, Up);
            yield return Shot(null, -8.6f, 9.6f, -13f, 0.7f, 16f, Up);
            yield return Shot(null, -13f, 14.6f, -8f, 1f, 12f, Up);
            yield return Shot(null, -4.5f, 10f, -7.4f, 0.9f, 11.4f, Up);
            yield return Shot(null, -4.5f, 14.6f, -7.6f, 0.9f, 16.4f, Up);
            SaveSheet("b7_oben");
            yield return Shot(null, 3.3f, 11.5f, -3f, 0.9f, 15.4f, Up);
            yield return Shot(null, -2.9f, 17.2f, 3f, 0.8f, 12f, Up);
            yield return Shot(null, 7.4f, 6.6f, 5f, 0.8f, 1f, Up);
            yield return Shot(null, 8.6f, 5.6f, 13f, 0.7f, 1.2f, Up);
            yield return Shot(null, 13.4f, 1.4f, 8.6f, 0.9f, 6.5f, Up);
            yield return Shot(null, 13.4f, 8.2f, 4f, 1.2f, 8.2f, Up);
            yield return Shot(null, 4.5f, 9.7f, 6.6f, 0.9f, 13.4f, Up);
            yield return Shot(null, 10.5f, 9.7f, 8.4f, 0.9f, 13.4f, Up);
            yield return Shot(null, 10.4f, 17.3f, 5f, 0.8f, 14.5f, Up);
            yield return Shot(null, 11.8f, 10f, 13.4f, 0.2f, 15f, Up);
            SaveSheet("b8_oben");
            yield return Plan("b9_grundriss_oben", 9f, 9.6f, Up);
        }

        [UnityTest]
        public IEnumerator Nacht()
        {
            Calm();
            var sky = Object.FindAnyObjectByType<Sky>();
            sky.Apply(Daytime.Nacht, Weather.Klar);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(null, 1.5f, -12.6f, -0.5f, 2.6f, 0f);
            yield return Shot(null, 0f, 0.6f, 0.4f, 2.2f, 8f);
            yield return Shot(null, 3.2f, 11.5f, -1.5f, 1.2f, 15f);
            yield return Shot(null, 2.6f, 8.2f, 0f, 1.2f, 14f);
            yield return Shot(null, -4.6f, 4.6f, -13f, 0.7f, 4.8f);
            sky.Apply(Daytime.Tag, Weather.Regen);
            yield return new WaitForSeconds(0.4f);
            yield return Shot(null, 17.5f, -12.5f, 0f, 2f, 2f);
            SaveSheet("b10_nacht");
        }

        [UnityTest]
        public IEnumerator Glas_und_Beweise()
        {
            Calm();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var pane = Object.FindObjectsByType<GlassWall>().Where(g => g.barrier != null && g.transform.position.y < 2f && g.transform.position.x < -3.9f && g.transform.position.x > -4.1f).OrderBy(g => Mathf.Abs(g.transform.position.z - 6.3f)).First();
            var at = pane.transform.position;
            Stand(-1.4f, at.z - 0.7f, at);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("b11_glas_heil");
            pane.GetComponent<Breakable>().TakeHit(new HitInfo { Point = at, Normal = Vector3.right, Direction = Vector3.left, Damage = 40f, ImpactFactor = 1f });
            foreach (float wait in new[] { 0.06f, 0.14f, 0.25f, 0.6f })
            {
                yield return new WaitForSeconds(wait);
                yield return Tile();
            }
            yield return new WaitForSeconds(1.6f);
            yield return Tile();
            yield return Shot(null, -2.2f, at.z, -4.4f, 0f, at.z);
            SaveSheet("b12_glas_zerspringt");

            var goal = Object.FindAnyObjectByType<EvidenceGoal>();
            var spot = goal.spots[0];
            for (int i = 0; i < 3; i++) goal.items[i].transform.SetPositionAndRotation(spot.position + new Vector3(0f, 0f, i * 0.42f - 0.5f), Quaternion.Euler(0f, 100f, 0f));
            yield return Shot(null, spot.position.x + 1.5f, spot.position.z, spot.position.x, 0.8f, spot.position.z);
            for (int i = 0; i < 8; i++) { Player.interaction.SetInput(true); yield return null; }
            yield return Tile();
            Player.interaction.SetInput(false);
            foreach (int i in new[] { 1, 2, 4, 5, 6, 7, 3, 8 })
            {
                var place = goal.spots[i];
                goal.items[0].transform.SetPositionAndRotation(place.position, place.rotation);
                bool above = place.position.y > Up;
                var from = NavMeshNear(place.position);
                Stand(from.x, from.z, place.position, above ? Up : 0f);
                yield return null;
                Look.LookAt(goal.items[0].UsePoint);
                Player.interaction.SetInput(false);
                yield return Shot(null, from.x, from.z, place.position.x, place.position.y - (above ? Up : 0f), place.position.z, above ? Up : 0f);
            }
            SaveSheet("b13_beweise");
        }

        static Vector3 NavMeshNear(Vector3 point)
        {
            for (float r = 0.5f; r < 2f; r += 0.1f)
                for (int a = 0; a < 360; a += 20)
                {
                    var at = point + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    at.y = point.y > Up ? Up : 0f;
                    if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 0.15f, UnityEngine.AI.NavMesh.AllAreas) && Sight.Reachable(hit.position + Vector3.up * 1.6f, point + Vector3.up * 0.1f)) return hit.position;
                }
            Assert.Fail("Kein freier Platz bei " + point);
            return point;
        }

        [UnityTest]
        public IEnumerator Gefecht()
        {
            Feel.enemyDamage = 0f;
            var enemy = Only("Großraum 1", -8.6f, 4.7f, 80f);
            Stand(-1.6f, 6.4f, enemy.Head);
            yield return Until(() => enemy.gun.flash.activeSelf, 8f, "schießt durch das Glas");
            yield return Tile();
            for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.25f); yield return Tile(); }
            SaveSheet("b14_gefecht");
        }
    }

    [Category("Buerobilder")]
    public sealed class BoardPictures : PictureFixture
    {
        [UnityTest]
        public IEnumerator Tafel()
        {
            var board = Object.FindAnyObjectByType<MissionBoard>().transform;
            var front = board.position + board.forward * 2.2f;
            yield return Shot("b15_tafel", front.x, front.z, board.position.x, 1.35f, board.position.z);
            Arsenal.Loadout.mission = Game.OfficeScene;
            Game.I.hud.MissionsOpen = true;
            yield return Capture("b16_auswahl");
            Game.I.hud.MissionsOpen = false;
            yield return null;
            Arsenal.Loadout.mission = Game.InstituteScene;
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            Game.I.hud.MissionsOpen = true;
            yield return Capture("b17_auswahl_institut");
        }
    }
}
