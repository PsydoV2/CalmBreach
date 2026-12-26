using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>Sucht Schrift und Knöpfe, die übereinanderliegen, aus ihrem Kasten laufen oder aus dem Bild ragen.</summary>
    public abstract class OverlapFixture : MenuFixture
    {
        const float Slack = 3f;

        /// <summary>Ultrabreit, üblich, 16:10 und 4:3.</summary>
        protected static readonly (int width, int height)[] Screens = { (2150, 900), (1600, 900), (1440, 900), (1200, 900) };

        protected readonly SortedSet<string> found = new SortedSet<string>();

        /// <summary>Misst, was gerade zu sehen ist, auf allen Bildschirmen.</summary>
        protected IEnumerator Audit(string where)
        {
            var panel = Hud.GetComponent<UIDocument>().panelSettings;
            foreach (var (width, height) in Screens)
            {
                var screen = new RenderTexture(width, height, 24);
                panel.targetTexture = screen;
                yield return new WaitForSecondsRealtime(0.12f);
                foreach (string clash in Clashes()) found.Add($"{where} {width}x{height}: {clash}");
                panel.targetTexture = null;
                Object.Destroy(screen);
            }
        }

        protected void Report() => Assert.IsEmpty(found, "\n" + string.Join("\n", found));

        static IEnumerable<string> Clashes()
        {
            var shown = new List<(VisualElement element, Rect rect, string what, bool text)>();
            Collect(Root, 1f, Root.worldBound, shown);
            var all = Root.worldBound;
            for (int i = 0; i < shown.Count; i++)
            {
                var (a, rect, what, text) = shown[i];
                if (rect.xMin < all.xMin - Slack || rect.yMin < all.yMin - Slack || rect.xMax > all.xMax + Slack || rect.yMax > all.yMax + Slack) yield return what + " ragt aus dem Bild";
                if (text && Frame(a) is VisualElement frame && !Inside(rect, frame.worldBound)) yield return $"{what} ragt aus seinem Kasten";
                for (int j = i + 1; j < shown.Count; j++)
                {
                    var b = shown[j];
                    if (a.Contains(b.element) || b.element.Contains(a)) continue;
                    float across = Mathf.Min(rect.xMax, b.rect.xMax) - Mathf.Max(rect.xMin, b.rect.xMin), down = Mathf.Min(rect.yMax, b.rect.yMax) - Mathf.Max(rect.yMin, b.rect.yMin);
                    // Was früher gezeichnet wird und alles umschließt, ist ein Hintergrund.
                    if (!text && !(a is Button) && Inside(b.rect, rect)) continue;
                    if (across > Slack && down > Slack) yield return $"{what} und {b.what} überlagern sich um {across:0}x{down:0}";
                }
            }
        }

        static bool Inside(Rect a, Rect b) => a.xMin > b.xMin - Slack && a.xMax < b.xMax + Slack && a.yMin > b.yMin - Slack && a.yMax < b.yMax + Slack;

        static bool Solid(VisualElement element) => element.resolvedStyle.backgroundColor.a > 0.5f && !element.ClassListContains("screen");

        static VisualElement Frame(VisualElement element)
        {
            for (var at = element.hierarchy.parent; at != null; at = at.hierarchy.parent) if (at is Button || Solid(at)) return at;
            return null;
        }

        static void Collect(VisualElement at, float opacity, Rect clip, List<(VisualElement, Rect, string, bool)> shown)
        {
            var style = at.resolvedStyle;
            opacity *= style.opacity;
            if (style.display == DisplayStyle.None || opacity < 0.05f) return;
            if (at.ClassListContains("unity-scroll-view__content-viewport")) clip = Cut(clip, at.worldBound);
            if (style.visibility == Visibility.Visible)
            {
                if (at is TextElement label && !string.IsNullOrEmpty(label.text))
                {
                    var rect = Cut(at is Button ? at.worldBound : Written(label), clip);
                    if (rect.width > Slack && rect.height > Slack) shown.Add((at, rect, $"\"{label.text}\"", !(at is Button)));
                }
                else if (at is Button || at.ClassListContains("option__icon") || at.ClassListContains("gun__icon") || at.ClassListContains("mission__thumb") || Solid(at) && at.worldBound.width > 20f && at.worldBound.height > 20f)
                {
                    var rect = Cut(at.worldBound, clip);
                    if (rect.width > Slack && rect.height > Slack) shown.Add((at, rect, "[" + (string.IsNullOrEmpty(at.name) ? string.Join(".", at.GetClasses()) : at.name) + "]", false));
                }
            }
            for (int i = 0; i < at.hierarchy.childCount; i++) Collect(at.hierarchy[i], opacity, clip, shown);
        }

        static Rect Cut(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin), Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));

        /// <summary>Wo die Buchstaben wirklich stehen, nicht das ganze Feld.</summary>
        static Rect Written(TextElement label)
        {
            var box = label.contentRect;
            bool wraps = label.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            var size = label.MeasureTextSize(label.text, wraps ? box.width + 0.5f : 0f, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            string align = label.resolvedStyle.unityTextAlign.ToString();
            float x = align.EndsWith("Left") ? box.xMin : align.EndsWith("Right") ? box.xMax - size.x : box.center.x - size.x * 0.5f;
            float y = align.StartsWith("Upper") ? box.yMin : align.StartsWith("Lower") ? box.yMax - size.y : box.center.y - size.y * 0.5f;
            return label.LocalToWorld(new Rect(x, y + size.y * 0.12f, size.x, size.y * 0.76f));
        }
    }

    [Category("Ueberlagerung")]
    public sealed class RangeOverlapTests : OverlapFixture
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Menues_im_Schiessstand([Values(Tongue.Deutsch, Tongue.English)] Tongue tongue)
        {
            Settings.Speak(tongue);
            Career.Now.points = 640;
            foreach (var mission in Game.I.missions) Records.Note(mission.scene, Difficulty.Meisterlich, Rank.Meisterhaft, 763f, 0.71f);
            Arsenal.Loadout.difficulty = Difficulty.Meisterlich;
            Hud.PauseOpen = true;
            yield return Audit("Pause");
            Hud.SettingsOpen = true;
            foreach (string tab in new[] { "ton", "bild", "steuerung", "gamepad", "tasten" })
            {
                Press("einstellung-" + tab);
                yield return Audit("Einstellungen " + tab);
            }
            Hud.SettingsOpen = false;
            Hud.CareerOpen = true;
            foreach (string page in new[] { "statistik", "erfolge", "einrichtung" })
            {
                Press("laufbahn-" + page);
                yield return Audit("Laufbahn " + page);
            }
            Hud.CareerOpen = false;
            Hud.PauseOpen = false;
            Hud.AboutOpen = true;
            yield return Audit("Über das Spiel");
            Hud.AboutOpen = false;
            Hud.PauseOpen = false;
            Hud.MissionsOpen = true;
            foreach (Order order in System.Enum.GetValues(typeof(Order)))
            {
                Arsenal.Loadout.order = order;
                Arsenal.Loadout.time = Daytime.Mitternacht;
                for (int i = 0; i < Game.I.missions.Length; i++)
                {
                    Press("einsatz-" + i);
                    yield return Audit($"Einsatz {i} {order}");
                }
            }
            Press("grundriss");
            for (int i = 0; i < Game.I.missions.Length; i++)
            {
                Press("einsatz-" + i);
                yield return Audit("Grundriss " + i);
            }
            Press("einsatz-taeglich");
            yield return Audit("Täglicher Einsatz");
            Hud.MissionsOpen = false;
            Report();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Anzeigen_im_Schiessstand([Values(1f, 1.5f)] float size)
        {
            Settings.Now.hudSize = size;
            Player.enabled = true;
            yield return Frames(3);
            Hud.Tell("Parcours geschafft in 0:13,77. Neue Bestzeit, bisher 0:15,02.", 100f);
            for (int i = 0; i < 3; i++)
            {
                Hud.ShowClock("0:13,77");
                Hud.Gear.Show(3f);
                yield return Audit("Anzeigen");
            }
            Report();
        }
    }

    [Category("Ueberlagerung4")]
    public sealed class LoadoutOverlapTests : OverlapFixture
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Ausruestung([Values(Tongue.Deutsch, Tongue.English)] Tongue tongue)
        {
            Settings.Speak(tongue);
            Career.Now.points = 640;
            Hud.LoadoutOpen = true;
            foreach (bool everything in new[] { false, true })
            {
                Career.Everything = everything;
                for (int tab = 0; tab < 6; tab++)
                {
                    Press("reiter-" + tab);
                    yield return Audit($"Ausrüstung {tab} {everything}");
                }
            }
            foreach (var (tab, guns) in new[] { (0, Arsenal.primaries), (1, Arsenal.secondaries) })
            {
                Press("reiter-" + tab);
                foreach (var gun in guns)
                {
                    Press("waffe-" + gun.data.name);
                    yield return Frames(2);
                    foreach (string slot in Root.Query<Button>(className: "place").ToList().Select(b => b.name).ToList())
                    {
                        Press(slot);
                        yield return Audit($"{gun.data.name} {slot}");
                    }
                }
            }
            Hud.LoadoutOpen = false;
            Report();
        }
    }

    [Category("Ueberlagerung2")]
    public sealed class MissionOverlapTests : OverlapFixture
    {
        protected override string Scene => Game.InstituteScene;

        [UnityTest, Timeout(900000)]
        public IEnumerator Anzeigen_und_Auswertung_im_Institut([Values(Tongue.Deutsch, Tongue.English)] Tongue tongue, [Values(1f, 1.5f)] float size)
        {
            Settings.Speak(tongue);
            Settings.Now.hudSize = size;
            Settings.Now.captions = 2;
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            yield return Frames(3);
            Hud.Tell("Alles erledigt. Zurück zum Fahrzeug.", 100f);
            foreach (string word in new[] { "voice_ruecken_0", "voice_danke_3", "voice_ruf_0" }) Hud.Captions.Say(AudioClip.Create(word, 44100 * 60, 1, 44100, false));
            Hud.Gear.Show(100f);
            yield return Audit("Anzeigen");
            Mission.hostages[0].Untie(5f);
            Hud.ShowOverview(true);
            yield return Audit("Übersicht");
            Hud.PauseOpen = true;
            yield return Audit("Pause");
            Hud.PauseOpen = false;
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            // So lang wie möglich: alles geschafft, zweimal zurück, befördert und mit neuen Erfolgen.
            Records.Note(Mission.RecordKey, Mission.Level, Rank.Solide, 5000f, 0f);
            Career.Now.earned = Career.Grades[1].from - 1;
            typeof(Mission).GetProperty("Outcome").SetValue(Mission, Outcome.Geschafft);
            typeof(Mission).GetProperty("Returns").SetValue(Mission, 2);
            Hud.ShowResult(Mission);
            Assert.Greater(Root.Q(className: "result__lines").childCount, 17);
            yield return Audit("Auswertung");
            if (size == 1f && tongue == Tongue.Deutsch) yield return Capture("breit_auswertung", 2150, Height);
            Report();
        }
    }

    [Category("Ueberlagerung3")]
    public sealed class TutorialOverlapTests : OverlapFixture
    {
        protected override string Scene => Game.TutorialScene;

        [UnityTest, Timeout(900000)]
        public IEnumerator Jeder_Schritt_ist_lesbar([Values(Tongue.Deutsch, Tongue.English)] Tongue tongue, [Values(1f, 1.5f)] float size)
        {
            Settings.Now.hudSize = size;
            Settings.Speak(tongue);
            Settings.Now.captions = 2;
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Player.enabled = false;
            var tutorial = Mission.tutorial;
            for (int i = 0; i < tutorial.Count; i++)
            {
                foreach (string word in new[] { "voice_ruecken_0", "voice_danke_3" }) Hud.Captions.Say(AudioClip.Create(word, 44100 * 60, 1, 44100, false));
                Hud.Gear.Show(100f);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Audit("Schritt " + tutorial.Number);
                if (!tutorial.Over) tutorial.Skip();
            }
            Report();
        }
    }

    /// <summary>Alle Menüs im Ultrabreitbild, zum Ansehen.</summary>
    [Category("Breitbilder")]
    public sealed class WidePictures : MenuFixture
    {
        const int Wide = 2150;

        [UnityTest, Timeout(900000)]
        public IEnumerator Schiessstand()
        {
            Player.motor.enabled = false;
            Career.Everything = false;
            Career.Now.points = 640;
            Game.I.feel.fovHip = 90f;
            foreach (var mission in Game.I.missions) Records.Note(mission.scene, Difficulty.Meisterlich, Rank.Meisterhaft, 763f, 0.71f);
            Hud.LoadoutOpen = true;
            for (int tab = 0; tab < 6; tab++)
            {
                Press("reiter-" + tab);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("breit_ausruestung_" + tab, Wide, Height);
            }
            Press("reiter-0");
            Career.Everything = true;
            foreach (var gun in Arsenal.primaries)
            {
                Press("waffe-" + gun.data.name);
                yield return new WaitForSecondsRealtime(0.5f);
                Press("platz-Tarnung");
                yield return Capture("breit_" + gun.data.name, Wide, Height);
            }
            Hud.LoadoutOpen = false;
            Hud.PauseOpen = true;
            yield return Capture("breit_pause", Wide, Height);
            Hud.SettingsOpen = true;
            Press("einstellung-bild");
            yield return Capture("breit_einstellungen", Wide, Height);
            Hud.SettingsOpen = false;
            Hud.CareerOpen = true;
            yield return Capture("breit_laufbahn", Wide, Height);
            Hud.CareerOpen = false;
            Hud.PauseOpen = false;
            Hud.MissionsOpen = true;
            Press("einsatz-4");
            yield return Capture("breit_einsatz", Wide, Height);
            Press("grundriss");
            yield return Capture("breit_grundriss", Wide, Height);
        }

        [UnityTest]
        public IEnumerator Ladebild()
        {
            var settings = Hud.GetComponent<UIDocument>().panelSettings;
            foreach (int width in new[] { Wide, Width })
            {
                var picture = new RenderTexture(width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                settings.targetTexture = picture;
                Passage.Swift = false;
                SceneManager.LoadScene(0);
                yield return null;
                yield return null;
                var boot = Object.FindAnyObjectByType<Boot>();
                for (float end = Time.realtimeSinceStartup + 20f; boot != null && boot.Shown < 0.7f && Time.realtimeSinceStartup < end;) yield return null;
                Assert.IsTrue(boot != null, "Ladebild steht noch");
                RenderTexture.active = picture;
                var image = new Texture2D(width, Height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, Height), 0, 0);
                RenderTexture.active = null;
                System.IO.Directory.CreateDirectory("TestResults");
                System.IO.File.WriteAllBytes($"TestResults/ladebild_{width}.png", image.EncodeToPNG());
                settings.targetTexture = null;
                picture.Release();
                for (float end = Time.realtimeSinceStartup + 20f; (Game.I == null || Passage.Covered > 0f) && Time.realtimeSinceStartup < end;) yield return null;
                yield return null;
                Passage.Swift = true;
            }
        }
    }
}
