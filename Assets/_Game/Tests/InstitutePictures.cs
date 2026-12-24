using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    /// <summary>Bilder aus dem Institut zum Ansehen.</summary>
    public abstract class InstituteViews : PictureFixture
    {
        protected const float Up = 3f, Top = 6f;
        protected override string Scene => Game.InstituteScene;

        protected IEnumerator Sheet(string name, float floor, params (float x, float z, float toX, float y, float toZ)[] views)
        {
            foreach (var v in views) yield return Shot(null, v.x, v.z, v.toX, v.y, v.toZ, floor);
            SaveSheet(name);
        }
    }

    [Category("Institutbilder")]
    public sealed class InstituteOutside : InstituteViews
    {
        [UnityTest]
        public IEnumerator Aussen_und_Hof()
        {
            Calm();
            yield return Shot("i1_aussen", 1.5f, -16f, -0.5f, 3f, 0f);
            yield return Sheet("i2_aussen", 0f, (24f, -14f, -2f, 3f, 2f), (-25f, -14f, 0f, 3f, 4f), (-26f, 33f, -4f, 3f, 20f), (26f, 33f, 6f, 3f, 20f), (23.6f, 4f, 21f, 1.6f, 13f), (-23.6f, 5f, -21f, 1.4f, 8f));
            yield return Sheet("i3_hof", 0f, (0.8f, 9f, 0f, 1.6f, 18f), (-5.4f, 17.4f, 4f, 1f, 11f), (7f, 11f, -4f, 1.4f, 16f), (0f, 19f, 0f, 2.6f, 10f));
            yield return Plan("i4_plan_unten", 14f, 14.6f, 0f);
        }

        [UnityTest]
        public IEnumerator Plan_erster_Stock() { Calm(); yield return Plan("i5_plan_mitte", 14f, 14.6f, Up); }

        [UnityTest]
        public IEnumerator Plan_zweiter_Stock() { Calm(); yield return Plan("i6_plan_oben", 14f, 14.6f, Top); }

        [UnityTest]
        public IEnumerator Mitternacht()
        {
            Calm();
            var sky = Object.FindAnyObjectByType<Sky>();
            sky.Apply(Daytime.Mitternacht, Weather.Klar);
            yield return new WaitForSeconds(0.4f);
            yield return Sheet("i7_mitternacht", 0f, (1.5f, -16f, -0.5f, 3f, 0f), (0.8f, 9f, 0f, 1.6f, 18f), (-19.8f, 9f, 0f, 1.4f, 9f), (0f, 0.8f, 0f, 1.3f, 8f));
        }
    }

    [Category("Institutbilder2")]
    public sealed class InstituteInside : InstituteViews
    {
        [UnityTest]
        public IEnumerator Unten()
        {
            Calm();
            yield return Sheet("i8_unten", 0f, (0f, 0.7f, 0f, 1.3f, 8f), (-11.6f, 6.8f, -20f, 0.9f, 1f), (-7.2f, 7.4f, -9f, 0.8f, 0.5f), (6.6f, 6.6f, 10.6f, 1.1f, 1.6f), (11.6f, 7.4f, 20f, 0.9f, 2f), (-19.8f, 9f, 0f, 1.4f, 9f), (-14.2f, 17.4f, -20f, 0.9f, 12f), (-8.4f, 10.5f, -12.6f, 1f, 17f));
            yield return Sheet("i9_unten", 0f, (8.5f, 17.4f, 12f, 1.1f, 11f), (20.4f, 11f, 15f, 0.8f, 17f), (-11.5f, 20.6f, -15.6f, 0.8f, 27f), (-10.4f, 27.4f, -7f, 0.8f, 21f), (-1.6f, 20.6f, -4.6f, 0.8f, 27f), (4.6f, 20.6f, 9f, 1f, 27.6f), (10.5f, 27.4f, 15f, 0.9f, 21f), (-16.6f, 27.4f, -20f, 1.6f, 21f), (1.5f, 20.4f, 1.5f, 1.6f, 26f));
        }

        [UnityTest]
        public IEnumerator Mitte()
        {
            Calm();
            yield return Sheet("i10_mitte", Up, (-15.6f, 7.4f, -20f, 0.8f, 1f), (-10.6f, 7.4f, -14f, 0.8f, 1f), (-4.4f, 7.4f, -9f, 0.8f, 1f), (3.4f, 3.6f, -3.6f, 0.8f, 3f), (9.4f, 4f, 4.6f, 0.8f, 3f), (10.6f, 7.4f, 19f, 0.8f, 2f), (0f, 9f, 0f, 1.2f, 18f), (-14.4f, 17.4f, -20f, 0.9f, 11.4f));
            yield return Sheet("i11_mitte", Up, (-8.5f, 10.6f, -13f, 1f, 17.4f), (13.4f, 16.6f, 9f, 0.9f, 11f), (20.4f, 10.6f, 15f, 0.9f, 17f), (-11.6f, 20.6f, -15.4f, 0.8f, 26f), (-1.6f, 20.8f, -5f, 0.8f, 27f), (4.6f, 20.6f, 7.4f, 0.8f, 24f), (15.4f, 26.8f, 12.6f, 0.8f, 21f), (-20f, 27.4f, -17f, 1.6f, 21f), (3.4f, 20.6f, 0f, 0f, 26f));
        }

        [UnityTest]
        public IEnumerator Oben()
        {
            Calm();
            yield return Sheet("i12_oben", Top, (-20f, 19f, 0f, 1.3f, 19f), (-6.6f, 20.7f, -14f, 0.9f, 27f), (-15.4f, 20.6f, -8f, 0.9f, 26f), (-5.4f, 20.7f, 2f, 0.9f, 26f), (3.4f, 26.6f, -4f, 0.9f, 21f), (4.6f, 27.4f, 13f, 1f, 21f), (12.6f, 21f, 13f, 1f, 27f), (-20.4f, 20.8f, -17f, 0.4f, 25f), (0f, 18.6f, 0f, -1f, 10f));
        }
    }
}
