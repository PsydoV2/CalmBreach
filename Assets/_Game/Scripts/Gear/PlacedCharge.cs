using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Angebrachte Sprengladung. Reißt die Tür auf oder ein mannshohes Loch in den Trockenbau und wirft um, wer dahinter steht. Sie tötet niemanden.</summary>
    public sealed class PlacedCharge : MonoBehaviour
    {
        const float KnockRadius = 3.2f, StunRadius = 5.5f;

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
            }
            else panel.OpenPassage(point, way);

            foreach (var shape in Physics.OverlapSphere(point, 1.6f, Layers.ShotMask & ~(1 << Layers.Target), QueryTriggerInteraction.Ignore))
                if (shape.GetComponentInParent<Breakable>() is Breakable deco)
                    deco.TakeHit(new HitInfo { Point = shape.ClosestPoint(point), Direction = way, Damage = 100f });
            Push(point, way);

            game.fx.Breach(point, way, panel.SurfaceColor, panel.CoreColor);
            var sounds = game.sounds;
            bool own = sounds.chargeBlast != null;
            game.sound.Blast(own ? sounds.chargeBlast : sounds.explosion, sounds.chargeTail != null ? sounds.chargeTail : sounds.explosionTail, game.feel.volumeShot, game.feel.volumeShot * game.feel.volumeTail, point);
            game.Noise(point, 40f);
            float close = 1f - Mathf.Clamp01(Vector3.Distance(point, game.look.cam.transform.position) / 12f);
            game.look.Shake(0.75f * close);
            game.sound.Muffle(0.35f * close);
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
