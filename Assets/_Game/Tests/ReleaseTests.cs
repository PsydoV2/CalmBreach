using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Was ein Spiel zum Verkaufen braucht: Schrift, Mitwirkende, Fehlerbericht, Erfolge, Steam.</summary>
    [Category("Bereit")]
    public sealed class ReleaseTests : MenuFixture
    {
        [UnityTest]
        public IEnumerator Schrift_liegt_bei_und_kennt_jedes_Zeichen()
        {
            var words = (System.Collections.Generic.Dictionary<string, string>)typeof(Language).Assembly.GetType("CalmBreach.English").GetField("Words").GetValue(null);
            var used = string.Concat(words.Keys.Concat(words.Values)).Concat("‹›×°").Where(c => !char.IsControl(c)).Distinct().ToArray();
            foreach (string cut in new[] { "Regular", "SemiBold" })
            {
                var font = Resources.Load<Font>("Schrift/Barlow-" + cut);
                Assert.IsNotNull(font, cut);
                Assert.AreEqual("Barlow", font.fontNames[0].Replace(" SemiBold", ""));
                Assert.AreEqual("", new string(used.Where(c => !font.HasCharacter(c)).ToArray()), cut + " fehlen Zeichen");
            }
            foreach (var text in Root.Query<TextElement>().ToList()) StringAssert.StartsWith("Barlow", text.resolvedStyle.unityFontDefinition.fontAsset.faceInfo.familyName);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ueber_das_Spiel_oeffnet_aus_der_Pause_und_speichert_einen_Bericht_ohne_Namen()
        {
            Player.enabled = true;
            yield return Frames(2);
            Hud.PauseOpen = true;
            Press("ueber");
            yield return Frames(2);
            Assert.IsTrue(Hud.AboutOpen && Hud.MenuOpen && !Hud.PauseOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(DisplayStyle.None, Root.Q(className: "about__crash").resolvedStyle.display);
            string shown = null;
            var reveal = AboutScreen.Reveal;
            AboutScreen.Reveal = path => shown = path;
            try
            {
                Press("bericht-speichern");
                Assert.IsTrue(File.Exists(shown), "Bericht liegt da");
                using var zip = ZipFile.OpenRead(shown);
                string all = "";
                foreach (var entry in zip.Entries)
                {
                    using var reader = new StreamReader(entry.Open());
                    all += reader.ReadToEnd();
                }
                StringAssert.Contains(SystemInfo.graphicsDeviceName, all);
                StringAssert.Contains(Application.version, all);
                StringAssert.DoesNotContain(System.Environment.UserName, all);
                StringAssert.DoesNotContain(System.Environment.MachineName, all);
            }
            finally
            {
                AboutScreen.Reveal = reveal;
                if (shown != null) File.Delete(shown);
            }
            string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            foreach (string way in new[] { home + "\\x", home.Replace('\\', '/') + "/x", home.ToUpper() + "\\x" }) StringAssert.DoesNotContain(System.Environment.UserName.ToLower(), Reports.Clean("Pfad " + way).ToLower());
            yield return Type(Key.Escape);
            Assert.IsTrue(!Hud.AboutOpen && Hud.PauseOpen, "zurück in die Pause");
            Hud.PauseOpen = false;
        }

        [UnityTest]
        public IEnumerator Nach_einem_Absturz_kommt_einmal_ein_Hinweis()
        {
            Reports.Pending = true;
            Hud.enabled = false;
            Hud.enabled = true;
            yield return Frames(3);
            Assert.IsTrue(Hud.AboutOpen);
            Assert.AreEqual(DisplayStyle.Flex, Root.Q(className: "about__crash").resolvedStyle.display);
            Press("ueber-zurueck");
            yield return Frames(2);
            Assert.IsFalse(Hud.MenuOpen, "gleich ins Spiel");
            Assert.IsFalse(Reports.Pending);
        }

        [UnityTest]
        public IEnumerator Erfolge_haben_feste_Namen_und_gelten_ohne_Steam()
        {
            Assert.AreEqual(Feats.All.Length, Feats.All.Select(f => f.Id).Distinct().Count());
            foreach (var feat in Feats.All) StringAssert.IsMatch("^[A-Z0-9_]+$", feat.Id);
            Assert.IsFalse(SteamLink.Ready);
            Assert.IsTrue(Feats.Grant("TUTORIAL"));
            Assert.IsFalse(Feats.Grant("TUTORIAL"), "nur einmal");
            Feats.Forget();
            Assert.IsTrue(Feats.Now.earned.Contains("TUTORIAL"), "gespeichert");
            // Die Bibliothek von Valve lässt sich laden und passt zu Steamworks.NET. Ein Spiel wird dabei nicht gemeldet.
            Assert.IsTrue(Steamworks.Packsize.Test(), "Aufbau der Daten");
            Assert.IsTrue(Steamworks.DllCheck.Test(), "Version der DLL");
            Assert.DoesNotThrow(() => Steamworks.SteamAPI.IsSteamRunning());
            yield return null;
        }

        [UnityTest]
        public IEnumerator Erfolge_und_Mitwirkende_sind_uebersetzt()
        {
            Settings.Speak(Tongue.English);
            foreach (var feat in Feats.All)
            {
                Language.Of(feat.Name);
                Language.Of(feat.What);
            }
            Hud.AboutOpen = true;
            yield return Frames(2);
            Press("ueber-zurueck");
            Hud.SettingsOpen = true;
            Press("einstellung-ton");
            yield return Frames(2);
            LanguageTests.AssertEnglish();
            Hud.SettingsOpen = false;
        }
    }

    [Category("Bereit")]
    public sealed class CaptionTests : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        static Captions Captions => Hud.Captions;
        static AudioClip[] Voices => typeof(SoundBank).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.Name.StartsWith("voice")).SelectMany(f => (AudioClip[])f.GetValue(Game.I.sounds)).Distinct().ToArray();

        Vector3 Beside => Look.cam.transform.position + Look.cam.transform.forward * 1.2f;

        [UnityTest]
        public IEnumerator Jeder_Ruf_hat_Untertitel_in_beiden_Sprachen()
        {
            Calm();
            foreach (var tongue in new[] { Tongue.Deutsch, Tongue.English })
            {
                Settings.Speak(tongue);
                foreach (var clip in Voices)
                {
                    string text = Captions.Of(clip);
                    if (clip.name.Contains("hurt") || clip.name.Contains("death")) Assert.IsNull(text, clip.name);
                    else StringAssert.IsMatch(tongue == Tongue.Deutsch ? "^(Gegner|Geisel|Du): ." : "^(Enemy|Hostage|You): .", Language.Of(text ?? clip.name));
                }
            }
            Assert.IsEmpty(Language.Missing);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Nur_was_man_hoert_steht_da_und_verschwindet_wieder()
        {
            Calm();
            var reload = Voices.First(c => c.name == "voice_nachladen_0");
            Game.I.sound.Say(reload, 0.5f, 1f, Look.cam.transform.position + new Vector3(0f, 0f, 200f));
            yield return Frames(2);
            Assert.IsEmpty(Captions.Shown, "zu weit weg");
            Game.I.sound.Say(reload, 0.5f, 1f, Beside);
            yield return Frames(2);
            CollectionAssert.AreEqual(new[] { "Gegner: Ich lade nach!" }, Captions.Shown);
            Game.I.sound.Say(reload, 0.5f, 1f, Beside);
            yield return Frames(2);
            Assert.AreEqual(1, Captions.Shown.Count(), "nicht doppelt");
            foreach (string name in new[] { "voice_runter_0", "voice_los_1", "voice_danke_2" }) Game.I.sound.Say(Voices.First(c => c.name == name), 0.5f, 1f, Beside);
            yield return Frames(2);
            CollectionAssert.AreEqual(new[] { "Gegner: Runter!", "Gegner: Los, los, los!", "Geisel: Endlich. Danke." }, Captions.Shown, "höchstens drei, das Älteste weicht");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("n1_untertitel");
            Settings.Now.captions = 2;
            yield return Capture("n2_untertitel_gross");
            yield return new WaitForSecondsRealtime(5f);
            Assert.AreEqual(0, Captions.childCount, "alles wieder weg");
            Settings.Now.captions = 0;
            Game.I.sound.Say(reload, 0.5f, 1f, Beside);
            yield return Frames(2);
            Assert.IsEmpty(Captions.Shown, "ausgeschaltet");
        }

        [UnityTest]
        public IEnumerator Geschaffter_Einsatz_bringt_Erfolge_in_die_Auswertung()
        {
            Calm();
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return Until(() => Hud.ResultOpen, 60f, "Auswertung");
            yield return Frames(3);
            CollectionAssert.IsSubsetOf(new[] { "FIRST_MISSION", "UNTOUCHED" }, Feats.Now.earned);
            CollectionAssert.DoesNotContain(Feats.Now.earned, "TOP_LEVEL");
            var texts = Root.Q("auswertung").Query<Label>().ToList().Select(l => l.text).ToList();
            CollectionAssert.Contains(texts, "Neue Erfolge");
            Assert.IsTrue(texts.Any(t => t.StartsWith("Erster Einsatz, ")));
            yield return Capture("n3_auswertung");
        }
    }

    [Category("Bereitbilder")]
    public sealed class ReleasePictures : MenuFixture
    {
        [UnityTest]
        public IEnumerator Ueber_das_Spiel()
        {
            Hud.PauseOpen = true;
            yield return Capture("n4_pause", 1920, 1080);
            Press("ueber");
            yield return Capture("n5_ueber", 1920, 1080);
            Hud.AboutOpen = Hud.PauseOpen = false;
            Reports.Pending = true;
            Hud.AboutOpen = true;
            Settings.Speak(Tongue.English);
            yield return Capture("n6_absturz", 1920, 1080);
            Reports.Pending = false;
            Settings.Speak(Tongue.Deutsch);
            Hud.AboutOpen = Hud.PauseOpen = false;
            Hud.SettingsOpen = true;
            yield return Capture("n7_ton", 1920, 1080);
        }
    }
}
