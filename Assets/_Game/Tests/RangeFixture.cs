using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Lädt den Schießstand und steuert Waffe und Blick direkt, ohne Tastatur und Maus.</summary>
    public abstract partial class RangeFixture
    {
        protected PlayerController Player;
        protected Arsenal Arsenal;
        protected Weapon Weapon;
        protected PlayerLook Look;
        protected TargetGroup[] Groups;
        protected virtual string Scene => Game.RangeScene;
        /// <summary>Spielt zum allerersten Mal.</summary>
        protected virtual bool Newcomer => false;
        /// <summary>Mit der Verstärkung höherer Stufen.</summary>
        protected virtual bool Reinforced => false;
        /// <summary>Verdrahtete Türen gibt es nur in Tests, die sie wollen.</summary>
        protected virtual bool Wired => false;
        /// <summary>false: Einsätze enden kurz nach dem letzten Ziel, statt erst am Fahrzeug.</summary>
        protected virtual bool Homecoming => false;
        /// <summary>Mit gesperrten Waffen und Teilen, wie sie jeder am Anfang vorfindet.</summary>
        protected virtual bool Locked => false;
        string savedFeel;

        [UnitySetUp]
        public IEnumerator Load()
        {
            // Eigene Datei je Testlauf, damit die Auswahl des Spielers und parallele Läufe unberührt bleiben
            int run = System.Diagnostics.Process.GetCurrentProcess().Id;
            LoadoutStore.FileName = $"loadout-test-{run}.json";
            Settings.File.Name = $"einstellungen-test-{run}.json";
            Records.File.Name = $"bestwerte-test-{run}.json";
            Career.File.Name = $"laufbahn-test-{run}.json";
            Tutorial.File.Name = $"tutorial-test-{run}.json";
            Feats.File.Name = $"erfolge-test-{run}.json";
            Tally.File.Name = $"statistik-test-{run}.json";
            Feats.File.Delete();
            Feats.Forget();
            LoadoutStore.Delete();
            Settings.File.Delete();
            Records.File.Delete();
            Career.File.Delete();
            Career.Forget();
            Career.Everything = !Locked;
            Daily.Active = null;
            if (Newcomer) Tutorial.File.Delete();
            else Tutorial.Remember();
            Keys.PadUsed = false;
            Mission.Backup = Reinforced;
            Mission.Wired = Wired;
            Mission.Homecoming = Homecoming;
            Language.Standard = Tongue.Deutsch;
            Passage.Swift = true;
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            Find();
            // Die Tests messen an den unveränderten Reglerwerten.
            Arsenal.Loadout.difficulty = Difficulty.Gelassen;
            savedFeel = JsonUtility.ToJson(Game.I.feel);
            Game.I.feel.ResetToDefaults();
            // Ohne Musik, sonst misst jeder Klangtest sie mit. Die Musik hat eigene Tests.
            Game.I.feel.volumeMusic = 0f;
            MusicDirector.I.Cut();
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Nach jedem Szenenwechsel gelten die Verweise auf den Spieler neu.</summary>
        protected void Find()
        {
            Player = Object.FindAnyObjectByType<PlayerController>();
            Player.enabled = false;
            Arsenal = Player.arsenal;
            Game.I.hud.LoadoutOpen = false;
            Game.I.clock.Held = false;
            Weapon = Arsenal.primary;
            Look = Player.look;
            Groups = Player.targetGroups;
        }

        [TearDown]
        public void Restore()
        {
            JsonUtility.FromJsonOverwrite(savedFeel, Game.I.feel);
            LoadoutStore.Delete();
            LoadoutStore.FileName = LoadoutStore.DefaultFile;
            Game.I.hud.SettingsOpen = false; // schreibt Ausstehendes noch in die Testdatei
            Settings.File.Delete();
            Settings.File.Name = Settings.File.Standard;
            Records.File.Delete();
            Records.File.Name = Records.File.Standard;
            Career.File.Delete();
            Career.File.Name = Career.File.Standard;
            Career.Everything = false;
            Career.Forget();
            Feats.File.Delete();
            Feats.File.Name = Feats.File.Standard;
            Feats.Forget();
            Daily.Active = null;
            Language.Standard = null;
            Tutorial.File.Delete();
            Tutorial.File.Name = Tutorial.File.Standard;
            Tally.File.Delete();
            Tally.File.Name = Tally.File.Standard;
        }

        protected static Hitbox Bone(TargetDummy dummy, string name) => dummy.bones.First(b => b.name == name);

        protected static Vector3 Center(Hitbox bone) => bone.GetComponent<Collider>().bounds.center;

        protected IEnumerator Aim()
        {
            Weapon.SetAim(true);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        /// <summary>Ein gezielter Schuss, danach Pause bis zum nächsten möglichen.</summary>
        protected IEnumerator Shoot(TargetDummy dummy, string bone)
        {
            Look.LookAt(Center(Bone(dummy, bone)));
            Weapon.SetTrigger(false, true);
            yield return null;
            yield return new WaitForSeconds(0.2f);
        }
    }
}
