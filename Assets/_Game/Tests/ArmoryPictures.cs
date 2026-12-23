using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Die neuen Waffen in der Hand, beim Zielen und beim Nachladen.</summary>
    [Category("Kammer")]
    public sealed class ArmoryPictures : PictureFixture
    {
        [UnityTest]
        public IEnumerator Neue_Waffen_in_der_Hand()
        {
            var loadout = Arsenal.Loadout;
            foreach (var (gun, sights) in new[] { ("Maschinenpistole", new[] { "Rotpunkt", "Holovisier", "Kimme und Korn" }), ("Präzisionsgewehr", new[] { "Zielfernrohr", "Großes Zielfernrohr", "Kimme und Korn" }) })
            {
                loadout.primary = gun;
                Arsenal.Apply(loadout);
                var weapon = Arsenal.primary;
                Look.LookAt(Center(Bone(Groups[0].members[1], "Brust")));
                yield return new WaitForSeconds(0.6f);
                yield return Tile();
                foreach (var sight in sights)
                {
                    Loadout.Choose(weapon.data, loadout.PartsOf(weapon.data), weapon.data.attachments.First(a => a.name == sight));
                    Arsenal.Apply(loadout);
                    weapon.SetAim(true);
                    yield return new WaitForSeconds(0.5f);
                    yield return Tile();
                    weapon.SetAim(false);
                    yield return new WaitForSeconds(0.3f);
                }
                weapon.SetTrigger(false, true);
                yield return new WaitForSeconds(0.1f);
                weapon.Reload();
                yield return new WaitForSeconds(weapon.Stats.reloadTime * 0.6f);
                yield return Tile();
                yield return new WaitForSeconds(1.2f);
            }
            SaveSheet("32_neue_waffen");
        }
    }
}
