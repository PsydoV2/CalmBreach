using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Lädt den Schießstand und steuert Waffe und Blick direkt, ohne Tastatur und Maus.</summary>
    public abstract class RangeFixture
    {
        protected PlayerController Player;
        protected Weapon Weapon;
        protected PlayerLook Look;
        protected TargetGroup[] Groups;
        string savedFeel;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Schiessstand");
            yield return null;
            Player = Object.FindAnyObjectByType<PlayerController>();
            Player.enabled = false;
            Weapon = Player.weapon;
            Look = Player.look;
            Groups = Player.targetGroups;
            savedFeel = JsonUtility.ToJson(Game.I.feel);
            Game.I.feel.ResetToDefaults();
            yield return new WaitForSeconds(0.2f);
        }

        [TearDown]
        public void Restore() => JsonUtility.FromJsonOverwrite(savedFeel, Game.I.feel);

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
