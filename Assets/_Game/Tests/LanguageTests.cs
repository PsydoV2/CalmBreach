using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Alles, was zu lesen ist, gibt es auch auf Englisch.</summary>
    [Category("Sprache")]
    public sealed class LanguageTests : MenuFixture
    {
        static readonly string[] Same = { "Deutsch", "Language / Sprache" };

        static readonly Dictionary<string, string> words = (Dictionary<string, string>)typeof(Language).Assembly.GetType("CalmBreach.English").GetField("Words").GetValue(null);

        public static void AssertEnglish()
        {
            string missing = string.Join(" | ", Language.Missing);
            Language.Missing.Clear();
            Assert.AreEqual("", missing, "ohne Übersetzung");
            foreach (var text in Root.Query<TextElement>().ToList())
                Assert.IsFalse(text.text != null && !Same.Contains(text.text) && (text.text.IndexOfAny("äöüÄÖÜß„".ToCharArray()) >= 0 || words.TryGetValue(text.text, out string english) && english != text.text && !words.ContainsValue(text.text)), text.text);
        }

        static IEnumerable<string> Assets()
        {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets/_Game/Data" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset is not (WeaponData or AttachmentData or MissionInfo)) continue;
                if (Career.PriceOf(asset.name) > 0) yield return asset.name;
                foreach (string field in new[] { "displayName", "description", "briefing" })
                    if (asset.GetType().GetField(field)?.GetValue(asset) is string text) yield return text;
                if (asset is MissionInfo { goals: not null } mission) foreach (string goal in mission.goals) yield return goal;
            }
        }

        [UnityTest]
        public IEnumerator Namen_Regeln_und_Tasten_sind_uebersetzt()
        {
            Settings.Speak(Tongue.English);
            foreach (string text in Assets()) Language.Of(text);
            foreach (var kind in new[] { typeof(Quality), typeof(AttachmentSlot), typeof(SpecialKind), typeof(Vest), typeof(Helmet), typeof(Difficulty), typeof(Rank), typeof(Daytime), typeof(Weather) })
                foreach (string name in Enum.GetNames(kind))
                    if (name != "Standard") Assert.AreNotEqual("", Language.Of(name));
            foreach (Quality quality in Enum.GetValues(typeof(Quality))) Language.Of(Screenwork.Describe(quality));
            foreach (Difficulty level in Enum.GetValues(typeof(Difficulty))) Language.Of(Challenge.Describe(level));
            foreach (Rule rule in Enum.GetValues(typeof(Rule)))
            {
                Language.Of(Daily.NameOf(rule));
                Language.Of($"{Daily.NameOf(rule)}: {Daily.Describe(rule)}");
            }
            foreach (Daytime time in Enum.GetValues(typeof(Daytime)))
                foreach (Weather weather in Enum.GetValues(typeof(Weather)))
                {
                    Language.Of(Sky.Describe(time, weather) + " Dein Helm hat keine Nachtsicht.");
                    Language.Of($"{time}, {weather}");
                }
            foreach (var entry in Keys.All)
            {
                Language.Of(entry.Name);
                Language.Of(entry.Group);
                foreach (string path in entry.Now) Keys.NameOf(path);
            }
            foreach (string table in new[] { "German", "Pads" })
                foreach (DictionaryEntry pair in (IDictionary)typeof(Keys).GetField(table, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))
                {
                    if (pair.Value is string name) Language.Of(name);
                    else if (pair.Value is ValueTuple<string, string> names)
                    {
                        Language.Of(names.Item1);
                        Language.Of(names.Item2);
                    }
                }
            foreach (string sentence in new[]
            {
                "Halten: Laptop sichern", "Halten: Akten sichern", "Halten: Festplatte sichern", "Halten: Draht 2 von 3", "Halten: Bombe entschärfen", "Halten: Strom abschalten", "Halten: Strom einschalten",
                "Halten: Festnehmen", "Halten: Geisel befreien", "Komm mit", "Warte hier", "Halten: Draht durchtrennen", "Tür schließen", "Tür öffnen, halten: eintreten", "Einsatz wählen", "Ausrüstung anpassen", "Nachladen", "Andere Munition",
                "Erst zurücktreten", "Zünden", "Halten: Ladung anbringen", "Splitter", "Blend", "Tränengas", "2 auf dem Weg nach draußen, 1 verloren", "von 30, 2 festzunehmen", "noch 4:12", "gibt auf", "verfehlt", "nicht mehr zu schaffen",
                "„Ducken“ liegt jetzt auf Leertaste.", "Getauscht: „Hinlegen“ liegt jetzt auf Strg.", "Reicht für: Großes Zielfernrohr", "Neue Bestzeit, bisher 4:12"
            }) Language.Of(sentence);
            Assert.AreEqual("Hold: secure hard drive", Language.Of("Halten: Festplatte sichern"));
            Assert.AreEqual("“Crouch” is now on Space.", Language.Of("„Ducken“ liegt jetzt auf Leertaste."));
            Assert.AreEqual("30 rooms, 24 enemies, 3 hostages", Language.Of("30 Räume, 24 Gegner, 3 Geiseln"));
            Assert.AreEqual("F bashes.", Keys.Fill("Links der Schild, rechts die Pistole. {Benutzen} stößt zu.").Split(". ")[1]);
            AssertEnglish();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Alle_Menues_auf_dem_Schiessstand_sind_englisch()
        {
            Settings.Speak(Tongue.English);
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Meisterhaft, 251f, 0.71f);
            yield return Frames(2);
            AssertEnglish();
            Hud.PauseOpen = true;
            yield return Frames(2);
            AssertEnglish();
            foreach (bool pad in new[] { false, true })
            {
                Keys.PadUsed = pad;
                Hud.SettingsOpen = true;
                foreach (string tab in new[] { "ton", "bild", "steuerung", "gamepad", "tasten" })
                {
                    Press("einstellung-" + tab);
                    yield return null;
                    AssertEnglish();
                }
                Hud.SettingsOpen = false;
                Hud.MissionsOpen = true;
                foreach (var card in Root.Query<Button>().Where(b => b.name.StartsWith("einsatz-")).ToList())
                {
                    Press(card.name);
                    foreach (int level in Enum.GetValues(typeof(Difficulty))) Press("stufe-" + level);
                    yield return null;
                    AssertEnglish();
                }
                Hud.MissionsOpen = false;
                Hud.LoadoutOpen = true;
                for (int i = 0; i < 6; i++)
                {
                    Press("reiter-" + i);
                    yield return null;
                    AssertEnglish();
                    foreach (string place in Root.Query<Button>().ToList().Where(b => b.name != null && b.name.StartsWith("platz-")).Select(b => b.name).ToArray())
                    {
                        Press(place);
                        yield return null;
                        AssertEnglish();
                    }
                }
                Hud.LoadoutOpen = false;
            }
        }

        [UnityTest]
        public IEnumerator Umschalten_wirkt_sofort_ueberall_und_bleibt()
        {
            Hud.PauseOpen = true;
            yield return Frames(2);
            string[] German() => Root.Query<TextElement>().ToList().Select(t => t.text).ToArray();
            Press("einstellungen");
            Press("einstellung-bild");
            yield return Frames(2);
            var before = German();
            Press("wahl-sprache-1");
            yield return Frames(2);
            Assert.AreEqual(Tongue.English, Language.Now);
            Assert.AreEqual("Picture", Root.Q("einstellungen-menue").Q<Label>(className: "heading").text);
            Assert.AreEqual("Settings", Root.Q<Button>("einstellungen").text);
            Assert.AreEqual("Space", Keys.Name(Act.Springen));
            AssertEnglish();
            Press("standard");
            Assert.AreEqual(Tongue.English, Language.Now, "gehört nicht zum Bild");
            Press("wahl-sprache-0");
            yield return Frames(2);
            var after = German().Where(t => t != "Standard gilt wieder").ToArray();
            CollectionAssert.AreEqual(before.Where(t => t != "").ToArray(), after.Where(t => t != "").ToArray(), "wieder wie vorher");

            Press("wahl-sprache-1");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            Find();
            Assert.AreEqual(Tongue.English, Language.Now, "gespeichert");
            AssertEnglish();
        }

        [UnityTest]
        public IEnumerator Wer_kein_deutsches_Windows_hat_beginnt_auf_Englisch()
        {
            Language.Standard = Tongue.English;
            Language.Use("");
            Assert.AreEqual(Tongue.English, Language.Now);
            Language.Use("Deutsch");
            Assert.AreEqual(Tongue.Deutsch, Language.Now, "die eigene Wahl geht vor");
            Language.Standard = Tongue.Deutsch;
            yield return null;
        }
    }

    [Category("Sprache")]
    public sealed class LanguageMissionTests : MenuFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Anzeigen_und_Auswertung_sind_englisch([Values(true, false)] bool done)
        {
            Settings.Speak(Tongue.English);
            Calm();
            yield return new WaitForSeconds(0.3f);
            LanguageTests.AssertEnglish();
            Mission.CountShot(HitResult.Body);
            if (done)
            {
                foreach (var enemy in Mission.enemies.Where(e => !e.evasive)) Fell(enemy.dummy);
                foreach (var enemy in Mission.enemies.Where(e => e.evasive)) { enemy.Surrender(); enemy.Arrest(); }
                foreach (var item in UnityEngine.Object.FindObjectsByType<Evidence>()) while (item.Ready) item.Use(1f);
                foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            }
            else Player.health.Hit(Player.transform.position + Vector3.forward, 1e6f);
            yield return Until(() => Hud.ResultOpen, 12f, "Auswertung");
            yield return Frames(3);
            LanguageTests.AssertEnglish();
        }
    }

    [Category("Sprache")]
    public sealed class LanguageTutorialTests : TutorialFixture
    {
        [UnityTest]
        public IEnumerator Jeder_Schritt_ist_englisch()
        {
            Settings.Speak(Tongue.English);
            var steps = (List<CalmBreach.Tutorial.Step>)typeof(CalmBreach.Tutorial).GetField("steps", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Tutorial);
            foreach (bool pad in new[] { false, true })
            {
                Keys.PadUsed = pad;
                foreach (var step in steps)
                {
                    Language.Of(step.Title);
                    Language.Of(step.Way);
                    Language.Of(Keys.Fill(step.Note()));
                    foreach (var line in step.Lines) Language.Of(line.Text());
                }
            }
            foreach (string warning in CalmBreach.Tutorial.Warnings) Language.Of(warning);
            yield return Frames(3);
            LanguageTests.AssertEnglish();
        }
    }

    [Category("Sprachbilder")]
    public sealed class LanguagePictures : MenuFixture
    {
        [UnityTest]
        public IEnumerator Bilder()
        {
            Settings.Speak(Tongue.English);
            Career.Now.points = 1240;
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Meisterhaft, 251f, 0.71f);
            Hud.PauseOpen = true;
            yield return Capture(null);
            Hud.SettingsOpen = true;
            foreach (string tab in new[] { "bild", "steuerung", "gamepad", "tasten" })
            {
                Press("einstellung-" + tab);
                yield return Capture(null);
            }
            Hud.SettingsOpen = false;
            Hud.PauseOpen = false;
            Hud.MissionsOpen = true;
            yield return Capture(null);
            Press("einsatz-taeglich");
            yield return Capture(null);
            Hud.MissionsOpen = false;
            Hud.LoadoutOpen = true;
            SaveSheet("e1_menues");
            for (int i = 0; i < 6; i++)
            {
                Press("reiter-" + i);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture(null);
            }
            SaveSheet("e2_ausruestung");
        }
    }
}
