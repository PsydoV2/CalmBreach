using UnityEngine;

namespace CalmBreach
{
    /// <summary>Wuchtiger Stoß nach vorn für Ramme und Schild.</summary>
    public static class Melee
    {
        /// <summary>Gibt zurück, ob etwas getroffen wurde.</summary>
        public static bool Strike(Transform eye, float range, float damage, float impact, float hole)
        {
            var game = Game.I;
            var direction = eye.forward;
            Physics.SyncTransforms();
            if (!Physics.SphereCast(eye.position, 0.16f, direction, out var hit, range, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return false;

            game.look.Shake(0.45f);
            game.Noise(hit.point, hole > 0f ? 18f : 8f);
            Smashable.Shoot(eye.position, hit.point, direction, hole > 0f ? 260f : 45f, impact);
            var door = hit.collider.GetComponentInParent<Door>();
            var target = hit.collider.GetComponentInParent<IHittable>();
            if (door != null && hole > 0f)
            {
                door.Breach(direction);
            }
            else if (target != null)
            {
                game.ReportHit(target.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = direction, Damage = damage, ImpactFactor = impact, Blunt = true }));
            }
            else if (hole > 0f && hit.collider.TryGetComponent<PerforatedPanel>(out var panel))
            {
                if (panel.Punch(hit.point, direction, hole, out var exit)) game.fx.PanelPunch(panel, hit.point, exit, direction);
                game.fx.Shards(exit, direction, panel.SurfaceColor, 14);
            }
            else game.fx.Dust(hit.point, hit.normal, 8);

            game.sound.Play(hole > 0f ? game.sounds.ram : game.sounds.shieldHit, game.feel.volumeMechanics, 0.05f, hit.point);
            return true;
        }
    }
}
