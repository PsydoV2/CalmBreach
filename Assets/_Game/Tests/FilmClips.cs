#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CalmBreach.Tests
{
    [Category("Film1")]
    public sealed class FilmHouse : FilmFixture
    {
        protected override string Scene => Game.HouseScene;

        [UnityTest]
        public IEnumerator Anflug()
        {
            yield return Open(arrive: true);
            foreach (var enemy in Mission.enemies) enemy.enabled = false;
            Roll("anflug");
            yield return TakeUntil(() => !Mission.Arriving, 8f);
            yield return Take(1f);
            yield return Cut();
        }

        [UnityTest]
        public IEnumerator Tuer()
        {
            yield return Open();
            Equip("Sturmgewehr", SpecialKind.Türschrotflinte, "Rotpunkt");
            var cast = Cast((-0.55f, 4.1f, 160f), (0.55f, 5.7f, 190f));
            Feel.enemyDamage = 4f;
            foreach (var enemy in cast) enemy.enabled = false;
            Place(0.05f, -3.4f, At(0f, 1.35f, 0f));
            Go(0f, -1.15f);
            yield return Take(0.5f);
            Roll("tuer");
            yield return TakeUntil(() => Way.Count == 0, 3f);
            Hands = true;
            yield return Take(0.4f);
            Hands = false;
            foreach (var enemy in cast) enemy.enabled = true;
            Watch(cast[0].dummy, 0.08f);
            Go(0f, 0.7f);
            Weapon.SetAim(true);
            yield return Take(0.3f);
            yield return Drop(cast[0].dummy);
            Watch(cast[1].dummy, 0.09f);
            yield return Take(0.26f);
            yield return Drop(cast[1].dummy);
            Weapon.SetAim(false);
            Go(-0.3f, 2.6f);
            Watch(0f, 1.3f, 8f, 0.25f);
            yield return Take(1.3f);
            yield return Cut();
        }
    }

    [Category("Film2")]
    public sealed class FilmHouse2 : FilmFixture
    {
        protected override string Scene => Game.HouseScene;
        protected override bool StrongNerves => false;

        [UnityTest]
        public IEnumerator Geisel()
        {
            yield return Open();
            foreach (var enemy in Mission.enemies) enemy.gameObject.SetActive(false);
            var hostage = Mission.hostages[0];
            var head = hostage.dummy.head;
            Place(-5.2f, 9.9f, head.position);
            Go(-4.95f, 11.8f);
            Watch(() => head.position + Vector3.up * 0.02f, 0.25f);
            yield return Take(0.4f);
            Roll("geisel");
            yield return TakeUntil(() => Way.Count == 0, 2f);
            Hands = true;
            yield return TakeUntil(() => hostage.Free, 2.5f);
            Hands = false;
            yield return Take(0.5f);
            Go(-5f, 11.2f);
            yield return Take(3f);
            yield return Cut();
        }

        [UnityTest]
        public IEnumerator Aufgeben()
        {
            yield return Open();
            var enemy = Only("Wohnzimmer 1", -5.8f, 5.2f, 180f);
            enemy.Hear(new Vector3(-5.8f, 1.5f, 2f), false);
            Place(-5.6f, 1.7f, At(-5.8f, 1.2f, 5.2f));
            Watch(enemy.dummy, 0.15f);
            Weapon.SetAim(true);
            Go(-5.7f, 2.9f);
            yield return Take(0.2f);
            Roll("aufgeben");
            yield return Take(0.5f);
            enemy.Surrender();
            yield return Take(1.4f);
            Weapon.SetAim(false);
            yield return TakeUntil(() => enemy.body.KneesBlend > 0.9f, 4f);
            yield return Take(0.4f);
            Go(-4.9f, 4.3f);
            Watch(() => enemy.dummy.head.position, 0.2f);
            yield return Take(1f);
            Hands = true;
            yield return Take(1.8f);
            Hands = false;
            yield return Take(1f);
            yield return Cut();
        }

        [UnityTest]
        public IEnumerator Sprengung()
        {
            yield return Open();
            Equip("Sturmgewehr", SpecialKind.Sprengladung, "Holovisier");
            var cast = Cast((3.7f, 12f, 260f), (3.4f, 9.9f, 280f));
            Feel.enemyDamage = 3f;
            foreach (var enemy in cast) enemy.enabled = false;
            Arsenal.Select(2);
            Place(-0.4f, 11f, At(1f, 1.35f, 11f));
            yield return Take(0.8f);
            Roll("sprengung");
            Fire = true;
            yield return TakeUntil(() => Arsenal.charge.Placed != null, 2f);
            Fire = false;
            Go(-1.75f, 11f);
            Watch(1f, 1.25f, 11f, 0.2f);
            yield return Take(1.1f);
            Fire = true;
            yield return Take(0.05f);
            Fire = false;
            yield return TakeUntil(() => Object.FindAnyObjectByType<PlacedCharge>() == null, 2f);
            Arsenal.Select(0);
            foreach (var enemy in cast) enemy.enabled = true;
            yield return Take(0.45f);
            Go(0f, 11f);
            Weapon.SetAim(true);
            foreach (var enemy in cast)
            {
                if (!enemy.Alive) continue;
                Watch(enemy.dummy, 0.1f);
                yield return Take(0.35f);
                yield return Drop(enemy.dummy, 3, 0.12f, 8);
            }
            Weapon.SetAim(false);
            Watch(4f, 1.2f, 10f, 0.25f);
            yield return Take(1f);
            yield return Cut();
        }
    }

    [Category("Film3")]
    public sealed class FilmHall : FilmFixture
    {
        protected override string Scene => Game.WarehouseScene;

        [UnityTest]
        public IEnumerator Fokus()
        {
            yield return Open();
            Equip("Sturmgewehr", SpecialKind.Türschrotflinte, "Holovisier");
            var cast = Cast((-0.4f, 11.6f, 190f), (-3f, 10.2f, 160f), (-1.2f, 17f, 180f));
            Feel.enemyDamage = 3f;
            Place(-0.7f, 0.9f, At(-0.8f, 1.6f, 14f));
            Go(-0.75f, 3.6f);
            yield return Take(0.4f);
            Roll("fokus");
            yield return Take(0.9f);
            Game.I.clock.ToggleFocus();
            Weapon.SetAim(true);
            foreach (var enemy in cast)
            {
                Watch(enemy.dummy, 0.12f);
                yield return Take(0.6f);
                yield return Drop(enemy.dummy, 2, 0.2f, 3);
            }
            yield return Take(0.5f);
            Weapon.SetAim(false);
            Game.I.clock.EndFocus();
            Watch(-0.8f, 1.5f, 14f, 0.3f);
            yield return Take(1f);
            yield return Cut();
        }
    }

    [Category("Film4")]
    public sealed class FilmNight : FilmFixture
    {
        protected override string Scene => Game.InstituteScene;

        [UnityTest]
        public IEnumerator Nacht()
        {
            yield return Open(Daytime.Mitternacht);
            Equip("Sturmgewehr", SpecialKind.Türschrotflinte, "Schalldämpfer", "Laser", "Rotpunkt");
            var cast = Cast((-12.6f, 9.2f, 90f), (-9.8f, 8.7f, 100f));
            foreach (var enemy in cast) enemy.enabled = false;
            Place(-19.4f, 9f, At(-9f, 1.35f, 9f));
            Go(-16.6f, 9f);
            Sneak = true;
            yield return Take(0.5f);
            Roll("nacht");
            yield return Take(0.8f);
            Mission.sky.Switch(false);
            yield return Take(0.7f);
            Game.I.nightVision.Toggle();
            yield return Take(1.1f);
            Weapon.SetCant(true);
            Watch(cast[0].dummy, 0.18f);
            yield return Take(0.8f);
            yield return Drop(cast[0].dummy, 1, 0.12f);
            Watch(cast[1].dummy, 0.1f);
            yield return Take(0.35f);
            yield return Drop(cast[1].dummy, 1, 0.12f);
            yield return Take(1.2f);
            yield return Cut();
        }
    }

    [Category("Film5")]
    public sealed class FilmOffice : FilmFixture
    {
        protected override string Scene => Game.OfficeScene;

        [UnityTest]
        public IEnumerator Glas()
        {
            yield return Open();
            Equip("Leichtes MG");
            var cast = Cast((-7.2f, 6.2f, 95f), (-9.6f, 4.9f, 90f), (-11.6f, 7.4f, 100f));
            Feel.enemyDamage = 2f;
            Place(-1f, 4.6f, At(-7f, 1.3f, 5.6f));
            Go(-1.6f, 5.4f);
            yield return Take(0.35f);
            Roll("glas");
            yield return Take(0.5f);
            foreach (var enemy in cast)
            {
                Watch(enemy.dummy, 0.16f);
                yield return Take(0.2f);
                yield return Drop(enemy.dummy, 7, 0.05f, 3);
            }
            Go(-2.6f, 5.8f);
            yield return Take(1.2f);
            yield return Cut();
        }
    }

    [Category("Film6")]
    public sealed class FilmHotel : FilmFixture
    {
        protected override string Scene => Game.HotelScene;

        [UnityTest]
        public IEnumerator Wurf()
        {
            yield return Open(Daytime.Abend, Weather.Regen);
            Equip("Schrotflinte", SpecialKind.Türschrotflinte, "Holovisier");
            var cast = Cast((0.8f, 5.3f, 170f), (-0.7f, 5.6f, 190f), (2.3f, 3.9f, 220f));
            Feel.enemyDamage = 3f;
            foreach (var enemy in cast) enemy.enabled = false;
            Place(-0.4f, 0.8f, At(0.2f, 1.3f, 6f));
            yield return Take(0.6f);
            Roll("wurf");
            Arsenal.grenades.Prepare(GrenadeKind.Splitter);
            Watch(0.1f, 0.1f, 3.9f, 0.2f);
            yield return Take(0.5f);
            Arsenal.grenades.Throw(GrenadeKind.Splitter);
            yield return Take(0.35f);
            foreach (var enemy in cast) enemy.enabled = true;
            Go(-2.6f, 0.9f);
            Watch(0.2f, 1.1f, 5.6f, 0.2f);
            yield return TakeUntil(() => !cast[0].Alive || !cast[1].Alive, 4f);
            yield return Take(0.5f);
            foreach (var enemy in cast)
            {
                if (!enemy.Alive) continue;
                Watch(enemy.dummy, 0.09f);
                yield return Take(0.3f);
                yield return Drop(enemy.dummy, 1, 0.7f, 3);
            }
            yield return Take(1f);
            yield return Cut();
        }
    }

    [Category("Film7")]
    public sealed class FilmRange : FilmFixture
    {
        [UnityTest]
        public IEnumerator Auswahl()
        {
            yield return Open();
            Place(0f, -0.6f, At(-1.2f, 1.4f, 5f));
            yield return Take(0.3f);
            Hud.LoadoutOpen = true;
            yield return Take(0.6f);
            Roll("ausruestung");
            yield return Take(0.6f);
            foreach (string gun in new[] { "Schrotflinte", "Scharfschützengewehr", "Sturmgewehr" })
            {
                Press("waffe-" + gun);
                yield return Take(0.55f);
            }
            foreach (var (place, part) in new[] { ("platz-Visier", "Holovisier"), ("platz-Mündung", "Schalldämpfer"), ("platz-Griff", "Senkrechter Griff") })
            {
                Press(place);
                yield return Take(0.12f);
                Press("teil-" + part);
                yield return Take(0.4f);
            }
            yield return Take(0.6f);
            yield return Cut();
            Hud.LoadoutOpen = false;
        }
    }
}
#endif
