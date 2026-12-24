using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aller neuen Menüs, auch auf einem breiten Monitor.</summary>
    [Category("Menuebilder")]
    public sealed class MenuPictures : MenuFixture
    {
        const int Wide = 2100;

        [UnityTest]
        public IEnumerator Einstellungen()
        {
            Player.enabled = true;
            yield return Frames(2);
            yield return Type(UnityEngine.InputSystem.Key.LeftShift);
            Hud.PauseOpen = true;
            yield return Capture("m1_pause");
            yield return Capture("m2_pause_breit", Wide, Height);
            Hud.SettingsOpen = true;
            int number = 3;
            foreach (string tab in new[] { "ton", "bild", "steuerung", "gamepad", "tasten" })
            {
                Press("einstellung-" + tab);
                yield return Capture($"m{number++}_{tab}");
            }
            yield return Capture("m8_tasten_breit", Wide, Height);
            Press("taste-Nachladen-0");
            yield return Type(UnityEngine.InputSystem.Key.E);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("m9_konflikt");
            Press("antwort-Lassen");
            Press("einstellung-bild");
            Keys.PadUsed = true;
            yield return Frames(3);
            yield return Capture("m10_gamepad_fokus");
            Hud.SettingsOpen = false;
            yield return Capture("m11_pause_gamepad");
        }

        [UnityTest]
        public IEnumerator Auswahl()
        {
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Meisterhaft, 251f, 0.71f);
            Records.Note(Game.HotelScene, Difficulty.Fordernd, Rank.Solide, 712f, 0.48f);
            Extend(4);
            Hud.MissionsOpen = true;
            yield return Capture("m12_auswahl");
            yield return Capture("m13_auswahl_breit", Wide, Height);
            Press("einsatz-2");
            yield return Capture("m14_ziele");
            Hud.MissionsOpen = false;
            Extend(6);
            Hud.MissionsOpen = true;
            yield return Capture("m15_sechs");
        }

        /// <summary>Mittlere Helligkeit steigt mit dem Regler.</summary>
        [UnityTest]
        public IEnumerator Helligkeit_wirkt_im_Bild()
        {
            var light = new float[3];
            for (int i = 0; i < 3; i++)
            {
                Settings.Now.brightness = i - 1f;
                Screenwork.Apply(Settings.Now);
                yield return Capture("m16_hell_" + i);
                var picture = new Texture2D(2, 2);
                picture.LoadImage(System.IO.File.ReadAllBytes($"TestResults/m16_hell_{i}.png"));
                foreach (var pixel in picture.GetPixels()) light[i] += pixel.grayscale / (Width * Height);
            }
            Assert.Greater(light[1], light[0] * 1.1f, "dunkler");
            Assert.Greater(light[2], light[1] * 1.1f, "heller");
        }
    }

    [Category("Menuebilder")]
    public sealed class ResultPictures : MenuFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Auswertung_mit_neuer_Bestzeit()
        {
            Records.Note(Game.HouseScene, Difficulty.Gelassen, Rank.Solide, 280f, 0.41f);
            yield return new WaitForSeconds(0.3f);
            Mission.CountShot(HitResult.Body);
            foreach (var enemy in Mission.enemies) Fell(enemy.dummy);
            foreach (var hostage in Mission.hostages) hostage.Untie(5f);
            yield return Until(() => Hud.ResultOpen, 5f, "Auswertung");
            yield return Capture("m17_auswertung");
            yield return Capture("m18_auswertung_breit", 2100, Height);
        }
    }
}
