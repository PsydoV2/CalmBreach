using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bildfolgen zerbrechender Möbel und Wände zum Ansehen.</summary>
    [Category("Zerstoerungsbilder")]
    public sealed class DestructionPictures : PictureFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnitySetUp]
        public IEnumerator Alone()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Arsenal.Current.gameObject.SetActive(false);
            yield return null;
        }

        IEnumerator Sequence(string name, params float[] times)
        {
            float at = 0f;
            foreach (float time in times)
            {
                if (time > at) yield return new WaitForSeconds(time - at);
                at = time;
                yield return Tile();
            }
            SaveSheet(name);
        }

        [UnityTest]
        public IEnumerator Regal_hinter_der_Wand()
        {
            Stand(4.6f, 11.2f, new Vector3(1.1f, 1.1f, 12.7f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Wreck.Charge(new Vector3(0.2f, 1.6f, 13.3f), Vector3.right);
            yield return null;
            yield return Sequence("zerstoerung-regal", 0.05f, 0.15f, 0.35f, 0.8f, 4f);
        }

        [UnityTest]
        public IEnumerator Durch_das_Loch()
        {
            Stand(-1.2f, 12.9f, new Vector3(2f, 1.1f, 13f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Wreck.Charge(new Vector3(0.2f, 1.6f, 13.3f), Vector3.right);
            yield return null;
            yield return Sequence("zerstoerung-loch", 0.08f, 0.6f, 5f);
        }

        [UnityTest]
        public IEnumerator Bilder_im_Flur()
        {
            Stand(-0.2f, 8.9f, new Vector3(-3f, 1.3f, 7.7f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            Wreck.Charge(new Vector3(-2.7f, 1.6f, 6.9f), Vector3.forward);
            yield return null;
            yield return Sequence("zerstoerung-bilder", 0.06f, 0.2f, 0.5f, 1.2f, 4f);
        }

        [UnityTest]
        public IEnumerator Zerschossen()
        {
            Stand(3.6f, 12.3f, new Vector3(1.24f, 1.1f, 12.6f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            for (int i = 0; i < 14; i++)
            {
                var at = new Vector3(1.2f, 0.6f + i * 0.09f, 12.1f + i * 5 % 7 * 0.14f);
                var from = Look.cam.transform.position;
                Smashable.Shoot(from, at, (at - from).normalized, 45f, 1f);
                yield return new WaitForSeconds(0.05f);
                if (i % 5 == 1) yield return Tile();
            }
            yield return new WaitForSeconds(2f);
            yield return Tile();
            Look.LookAt(new Vector3(5.5f, 0.9f, 12.1f));
            yield return Tile();
            for (int i = 0; i < 10; i++)
            {
                var at = new Vector3(4.7f + i * 0.17f, 0.75f + i % 3 * 0.13f, 12.1f);
                var from = Look.cam.transform.position;
                Smashable.Shoot(from, at, (at - from).normalized, 60f, 1f);
            }
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            yield return new WaitForSeconds(1.5f);
            yield return Tile();
            SaveSheet("zerstoerung-schuesse");
        }

        [UnityTest]
        public IEnumerator Granate_im_Wohnzimmer()
        {
            Stand(-1.9f, 6.9f, new Vector3(-5f, 0.7f, 4.2f));
            yield return new WaitForSeconds(0.2f);
            yield return Tile();
            var grenade = Object.Instantiate(Arsenal.grenades.fragPrefab, new Vector3(-4.6f, 0.2f, 5.4f), Quaternion.identity);
            grenade.fuse = 0.05f;
            grenade.Launch(Vector3.zero);
            yield return new WaitForSeconds(0.1f);
            yield return Sequence("zerstoerung-granate", 0.03f, 0.25f, 0.6f, 1.5f, 5f);
        }
    }
}
