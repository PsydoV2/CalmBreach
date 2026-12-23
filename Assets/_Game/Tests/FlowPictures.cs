using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CalmBreach.Tests
{
    /// <summary>Haltungen der Waffe in Bewegung.</summary>
    [Category("Flussbilder")]
    public sealed class FlowPictures : PictureFixture
    {
        protected override string Scene => Game.HotelScene;

        IEnumerator Go(Vector2 move, bool sprint, float seconds)
        {
            for (float end = Time.time + seconds; Time.time < end;)
            {
                Player.motor.SetInput(move, sprint, false, false);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Waffe_in_Bewegung()
        {
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            Calm();
            Stand(-10f, 8.2f, new Vector3(5f, 1.7f, 8.2f));
            Player.motor.enabled = true;
            yield return new WaitForSeconds(0.5f);
            yield return Tile();                                  // Ruhe
            yield return Go(Vector2.up, false, 0.7f);
            yield return Tile();                                  // Gehen
            yield return Go(Vector2.up, true, 0.8f);
            yield return Tile();                                  // Sprint
            Player.motor.SetInput(Vector2.zero, false, false, false);
            Stand(0f, 3f, new Vector3(0f, 1.7f, 12f));
            Player.motor.enabled = true;
            yield return Go(Vector2.right, false, 0.4f);
            yield return Tile();                                  // nach rechts
            yield return Go(Vector2.left, false, 0.5f);
            yield return Tile();                                  // nach links
            Player.motor.SetInput(Vector2.zero, false, false, true);
            yield return new WaitForSeconds(0.72f);
            yield return Tile();                                  // Landung
            yield return new WaitForSeconds(0.6f);
            Arsenal.Current.SetAim(true);
            yield return new WaitForSeconds(0.05f);
            yield return Tile();                                  // Anlegen
            yield return new WaitForSeconds(0.4f);
            yield return Tile();                                  // im Ziel
            Arsenal.Current.SetAim(false);
            SaveSheet("50_bewegung");
        }
    }
}
