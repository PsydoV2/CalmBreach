using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Aufgeben, Festnehmen, Geiselnahme und Geleit zum Ansehen.</summary>
    [Category("Leutebilder")]
    public sealed class PeoplePictures : PeopleFixture
    {
        [UnityTest]
        public IEnumerator Aufgeben()
        {
            Calm();
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            enemy.Hear(new Vector3(-5.8f, 1.5f, 2f), false);
            yield return new WaitForSeconds(0.6f);
            Stand(-5.8f, 2.9f, new Vector3(-5.8f, 1.1f, 5.2f));
            yield return Tile();
            enemy.Surrender();
            yield return new WaitForSeconds(0.25f);
            yield return Tile();
            yield return new WaitForSeconds(0.9f);
            yield return Tile();
            yield return Until(() => enemy.body.KneesBlend > 0.45f, 4f, "kniet sich hin");
            yield return Tile();
            yield return new WaitForSeconds(1.5f);
            yield return Tile();
            Stand(-4.7f, 4.1f, enemy.dummy.head.position);
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            for (float end = Time.realtimeSinceStartup + 0.5f; Time.realtimeSinceStartup < end;) { Player.interaction.SetInput(true); yield return null; }
            yield return Tile();
            for (float end = Time.realtimeSinceStartup + 1.1f; Time.realtimeSinceStartup < end;) { Player.interaction.SetInput(true); yield return null; }
            Player.interaction.SetInput(false);
            yield return new WaitForSeconds(0.8f);
            yield return Tile();
            Stand(-5.2f, 6.9f, new Vector3(-5.8f, 0.8f, 5.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            Stand(-7.3f, 4.6f, new Vector3(-5.8f, 0.8f, 5.2f));
            yield return new WaitForSeconds(0.6f);
            yield return Tile();
            SaveSheet("l1_aufgeben");
        }

        [UnityTest]
        public IEnumerator Geiselnahme()
        {
            Enemy enemy = null;
            yield return Standoff((e, h) => enemy = e);
            yield return new WaitForSeconds(1.2f);
            Look.LookAt(enemy.dummy.chest.position + Vector3.up * 0.1f);
            yield return null;
            yield return Capture("l2_geiselnahme");
            yield return Tile();
            Weapon.SetAim(true);
            yield return new WaitForSeconds(0.4f);
            Look.LookAt(enemy.dummy.head.position);
            yield return null;
            yield return Tile();
            Weapon.SetAim(false);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(null, -6.4f, 11.4f, -4.7f, 0.8f, 13.3f);
            yield return Shot(null, -3.1f, 11.6f, -4.7f, 0.8f, 13.3f);
            enemy.Startle();
            Look.LookAt(enemy.Head);
            enemy.Startle();
            yield return new WaitForSeconds(0.25f);
            yield return Tile();
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            SaveSheet("l3_geiselnahme");
        }

        [UnityTest]
        public IEnumerator Geleit()
        {
            Calm();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Stand(-5f, 10.6f, new Vector3(-4.7f, 1f, 13f));
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return new WaitForSeconds(1.2f);
            yield return Glide(new Vector3(-6.5f, 0f, 8.5f), 2.4f);
            Stand(-6.5f, 8.5f, new Vector3(-6.5f, 1.2f, 11f));
            yield return Glide(new Vector3(-2f, 0f, 8.5f), 2.4f);
            var first = Mission.hostages[0];
            Look.LookAt(first.dummy.chest.position);
            yield return null;
            yield return Tile();
            yield return new WaitForSeconds(2.5f);
            yield return Glide(new Vector3(4f, 0f, 8.5f), 2.4f);
            Look.LookAt(first.dummy.chest.position);
            yield return null;
            yield return Tile();
            yield return new WaitForSeconds(2f);
            Look.LookAt(first.dummy.chest.position);
            yield return new WaitForSeconds(0.4f);
            yield return Tile();
            foreach (var hostage in Mission.hostages) hostage.escort.Duck();
            yield return new WaitForSeconds(0.8f);
            Look.LookAt(first.dummy.chest.position);
            yield return null;
            yield return Tile();
            yield return new WaitForSeconds(3f);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            Stand(0.8f, -9.4f, new Vector3(0f, 1f, 0f));
            yield return Until(() => Mission.hostages.Any(h => h.transform.position.z < -2f), 25f, "kommen heraus");
            yield return Tile();
            Assert.AreEqual(Outcome.Geschafft, Mission.Outcome);
            SaveSheet("l4_geleit");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("l5_auswertung");
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Zielperson()
        {
            Calm();
            foreach (var other in Mission.enemies) other.gameObject.SetActive(false);
            var place = new GameObject("Platz").transform;
            place.SetPositionAndRotation(new Vector3(-5.8f, 0f, 5.2f), Quaternion.Euler(0f, 180f, 0f));
            var person = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Gegner Zielperson.prefab")).GetComponent<Enemy>();
            person.places = new[] { place };
            Mission.enemies = Mission.enemies.Append(person).ToArray();
            Stand(-5.6f, 3.1f, new Vector3(-5.8f, 1.1f, 5.2f));
            yield return new WaitForSeconds(0.5f);
            yield return Tile();
            person.Surrender();
            yield return new WaitForSeconds(1f);
            yield return Tile();
            SaveSheet("l6_zielperson");
        }
#endif
    }
}
