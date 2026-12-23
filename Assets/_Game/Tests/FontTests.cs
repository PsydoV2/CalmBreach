using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Die Schrift muss nach jedem Szenenwechsel gleich aussehen.</summary>
    [Category("Haus")]
    public sealed class FontTests : PictureFixture
    {
        /// <summary>Der neue Textgenerator verzerrt die Schrift nur in manchen Programmstarts, deshalb wird hier die Einstellung selbst geprüft.</summary>
        [UnityTest]
        public IEnumerator Alle_Texte_nutzen_den_klassischen_Generator()
        {
            foreach (string scene in new[] { Game.HouseScene, Game.RangeScene })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                var root = Game.I.hud.GetComponent<UIDocument>().rootVisualElement;
                Assert.AreEqual(TextGeneratorType.Standard, root.style.unityTextGenerator.value);
                var texts = root.Query<TextElement>().ToList();
                Assert.Greater(texts.Count, 50);
                foreach (var text in texts) Assert.AreEqual(TextGeneratorType.Standard, text.resolvedStyle.unityTextGenerator, text.text);
            }
        }

        [UnityTest]
        public IEnumerator Schrift_uebersteht_Szenenwechsel()
        {
            Color[] first = null, now = null;
            var wrong = new List<string>();
            var scenes = new[] { Game.HouseScene, Game.RangeScene, Game.HotelScene, Game.RangeScene };
            for (int i = 0; i < 12; i++)
            {
                yield return SceneManager.LoadSceneAsync(scenes[i % 4]);
                yield return null;
                yield return null;
                yield return Interface(p => now = p);
                first ??= now;
                // Die Tafel mit der Steuerung steht in jeder Szene an derselben Stelle.
                int count = 0, ink = 0;
                for (int y = 270; y < 838; y++)
                    for (int x = 410; x < 1150; x++)
                    {
                        int at = y * Width + x;
                        if (now[at].r > 0.6f) ink++;
                        if (Mathf.Abs(first[at].r - now[at].r) > 0.35f) count++;
                    }
                if (count > 600 || ink < 5000) wrong.Add($"{i} {scenes[i % 4]}: {count} Punkte anders, {ink} hell");
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }
    }
}
