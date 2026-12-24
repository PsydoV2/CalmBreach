using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Angebrachte Sprengladung. Reißt die Tür auf oder ein mannshohes Loch in den Trockenbau und wirft um, wer dahinter steht. Sie tötet niemanden.</summary>
    public sealed class PlacedCharge : MonoBehaviour
    {
        const float KnockRadius = 3.2f, StunRadius = 5.5f;
        const float BlastReach = 3.8f, BlastPower = 820f, BackReach = 1.7f, BackPower = 380f;
        const int Splinters = 26;
        const float SplinterReach = 5f;

        PerforatedPanel panel;
        Vector3 into;
        float blastAt = float.PositiveInfinity;

        /// <summary>Gezündet, gleich knallt es.</summary>
        public bool Lit => !float.IsPositiveInfinity(blastAt);

        public void Attach(PerforatedPanel wall, Vector3 direction)
        {
            panel = wall;
            into = wall.transform.InverseTransformDirection(direction);
        }

        public void Ignite(float delay) => blastAt = Time.time + delay;

        void Update()
        {
            if (Time.time < blastAt) return;
            blastAt = float.PositiveInfinity;
            Blast();
            Destroy(gameObject);
        }

        void Blast()
        {
            var game = Game.I;
            var point = transform.position;
            var way = panel.transform.TransformDirection(into);
            var door = panel.GetComponentInParent<Door>();
            Physics.SyncTransforms();

            if (door != null)
            {
                if (panel.Punch(point, way, 0.15f, out var exit)) game.fx.PanelPunch(panel, point, exit, way);
                door.Breach(way);
                var leaf = panel.transform;
                for (int i = 0; i < 9; i++)
                {
                    var at = point + leaf.right * Random.Range(-0.3f, 0.3f) + leaf.up * Random.Range(-0.5f, 0.5f);
                    game.fx.Rubble.Split(at, Quaternion.LookRotation(way, leaf.right), new Vector3(Random.Range(0.14f, 0.3f), Random.Range(0.03f, 0.09f), 0.018f), panel.surface, panel.core, way * Random.Range(1.5f, 5f), 500f, Stuff.Holz, point, 2f);
                }
            }
            else panel.OpenPassage(point, way);

            Push(point, way);
            Wreck(point, way);

            game.fx.Breach(point, way, panel.SurfaceColor, panel.CoreColor);
            var sounds = game.sounds;
            bool own = sounds.chargeBlast != null;
            game.sound.Blast(own ? sounds.chargeBlast : sounds.explosion, sounds.chargeTail != null ? sounds.chargeTail : sounds.explosionTail, game.feel.volumeShot, game.feel.volumeShot * game.feel.volumeTail, point);
            game.Noise(point, 40f);
            float close = 1f - Mathf.Clamp01(Vector3.Distance(point, game.look.cam.transform.position) / 12f);
            game.look.Shake(0.75f * close);
            game.sound.Muffle(0.35f * close);
        }

        /// <summary>Dahinter zerreißt es Regale, Bilder und alles, was offen liegt. Auf der eigenen Seite wirkt es schwächer.</summary>
        static void Wreck(Vector3 point, Vector3 way)
        {
            Physics.SyncTransforms();
            Vector3 behind = point + way * 0.4f, before = point - way * 0.25f;
            foreach (var (origin, reach) in new[] { (behind, BlastReach * 0.85f), (before, BackReach) })
                foreach (var shape in Physics.OverlapSphere(origin, reach, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                {
                    if (!shape.enabled || !(shape.GetComponentInParent<Breakable>() is Breakable deco)) continue;
                    var at = shape.ClosestPoint(origin);
                    if (Smashable.Exposed(origin, shape.bounds.center)) deco.TakeHit(new HitInfo { Point = at, Direction = (at - origin + way * 0.5f).normalized, Damage = 100f });
                }
            Smashable.Blast(behind, BlastReach, BlastPower);
            Smashable.Blast(before, BackReach, BackPower);

            // Splitter der Wand schlagen weiter hinten noch kleine Löcher. Menschen verletzen sie nicht.
            var game = Game.I;
            for (int i = 0; i < Splinters; i++)
            {
                var direction = (way + Random.insideUnitSphere * 0.85f).normalized;
                var from = behind + Random.insideUnitSphere * 0.3f;
                if (!Physics.Raycast(from, direction, out var hit, SplinterReach, Layers.ShotMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider.GetComponentInParent<Breakable>() is Breakable deco) deco.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = direction, Damage = 20f });
                else if (hit.collider.TryGetComponent<PerforatedPanel>(out var wall))
                {
                    if (wall.Punch(hit.point, direction, Random.Range(0.012f, 0.028f), out var exit)) game.fx.PanelPunch(wall, hit.point, exit, direction);
                }
                else if (hit.collider.gameObject.layer != Layers.Target) game.fx.Impact(hit, direction);
                Smashable.Shoot(from, hit.point, direction, 24f, 0.6f);
            }
        }

        /// <summary>Druckwelle: nah dahinter fällt man um, weiter weg taumelt man. Geiseln erschrecken nur.</summary>
        static void Push(Vector3 point, Vector3 way)
        {
            var seen = new HashSet<TargetDummy>();
            foreach (var shape in Physics.OverlapSphere(point, StunRadius, 1 << Layers.Target, QueryTriggerInteraction.Ignore))
            {
                var dummy = shape.GetComponentInParent<TargetDummy>();
                if (dummy == null || !dummy.Alive || !seen.Add(dummy)) continue;
                var chest = dummy.chest.position + Vector3.up * 0.2f;
                bool behind = Vector3.Dot(chest - point, way) > 0f;
                float distance = Vector3.Distance(point, chest);
                // Auf der eigenen Seite wirkt sie nur ganz nah, und eine weitere Wand schützt.
                if (!behind && distance > 1.6f || !Sight.Open(point + way * (behind ? 0.35f : -0.2f), chest)) continue;
                if (dummy.friendly) dummy.Stun(2.2f);
                else if (distance < KnockRadius) dummy.Knock(Vector3.Lerp(way, (chest - point).normalized, 0.6f), Mathf.Lerp(3f, 1.8f, distance / KnockRadius));
                else dummy.Stun(3f);
            }
        }
    }
}
