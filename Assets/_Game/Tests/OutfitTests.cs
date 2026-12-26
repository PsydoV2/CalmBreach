using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Jede Karte kleidet ihre Gegner anders ein, erkennbar bleiben sie überall an derselben roten Mütze.</summary>
    [Category("Kleidung")]
    public sealed class OutfitTests : PictureFixture
    {
        [UnityTest]
        public IEnumerator Jede_Karte_hat_eigene_Kleidung()
        {
            var worn = new Dictionary<string, HashSet<string>>();
            foreach (string scene in new[] { Game.HouseScene, Game.HotelScene, Game.OfficeScene, Game.WarehouseScene, Game.InstituteScene })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                Find();
                yield return new WaitForSeconds(0.2f);
                var plain = Mission.enemies.Where(e => !e.evasive).ToArray();
                var set = worn[scene] = new HashSet<string>();
                foreach (var enemy in plain)
                {
                    var names = enemy.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial.name).ToArray();
                    Assert.IsFalse(names.Contains("Jacke"), $"{enemy.name} trägt noch das Muster");
                    string jacket = names.First(n => n.StartsWith("Jacke ") && !n.EndsWith("dunkel"));
                    set.Add(jacket);
                }
                Assert.AreEqual(2, set.Count, scene);

                // Vier nebeneinander vor dem Fahrzeug
                var line = plain.Where(e => e.role == Role.Wache).Take(4).ToArray();
                foreach (var enemy in Mission.enemies) enemy.enabled = false;
                var at = Mission.Exit;
                for (int i = 0; i < line.Length; i++)
                {
                    line[i].agent.enabled = false;
                    line[i].transform.SetPositionAndRotation(at + new Vector3((i - 1.5f) * 1.1f, 0f, 2.6f), Quaternion.Euler(0f, 180f, 0f));
                }
                yield return Shot("kleidung_" + worn.Count, at.x, at.z - 0.6f, at.x, 1.1f, at.z + 2.6f);
            }
            var all = worn.Values.SelectMany(s => s).ToArray();
            Assert.AreEqual(all.Length, all.Distinct().Count(), "keine Jacke auf zwei Karten");
        }
    }
}
