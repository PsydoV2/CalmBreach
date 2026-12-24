using UnityEngine;

namespace CalmBreach
{
    /// <summary>Blick mit dem rechten Stick: fein in der Mitte, zügig am Rand, und wer den Stick am Anschlag hält, dreht allmählich schneller.</summary>
    public sealed class StickLook
    {
        const float TurnSpeed = 150f, RiseSpeed = 95f; // Grad pro Sekunde
        const float Edge = 0.92f, EdgeDelay = 0.15f, EdgeTime = 0.6f, EdgeBoost = 0.6f;
        const float HelpReach = 45f, HelpWidth = 0.22f, HelpSpeed = 0.55f;

        Vector2 speed, change;
        float atEdge;
        float slow = 1f, slowing;

        /// <summary>Drehung dieses Bildes in Grad. drag bremst, 1 ist frei.</summary>
        public Vector2 Step(Vector2 stick, float drag, float dt)
        {
            float push = Mathf.Min(1f, stick.magnitude);
            atEdge = push > Edge ? atEdge + dt : 0f;
            float curve = push * Mathf.Lerp(0.3f, 1f, push * push);
            float boost = 1f + EdgeBoost * Mathf.SmoothStep(0f, 1f, (atEdge - EdgeDelay) / EdgeTime);
            slow = Mathf.SmoothDamp(slow, drag, ref slowing, 0.06f, Mathf.Infinity, dt + 1e-6f);
            var wanted = stick.normalized * curve;
            wanted = new Vector2(wanted.x * TurnSpeed * boost, wanted.y * RiseSpeed) * (Settings.Now.padSensitivity * slow);
            speed = Vector2.SmoothDamp(speed, wanted, ref change, 0.045f, Mathf.Infinity, dt + 1e-6f);
            if (push == 0f && speed.sqrMagnitude < 0.01f) speed = Vector2.zero;
            return speed * dt;
        }

        public void Stop()
        {
            speed = change = Vector2.zero;
            atEdge = 0f;
        }

        /// <summary>Über einem Gegner in Sicht wird der Blick langsamer. Er wird nie gezogen, und Geiseln oder Aufgegebene zählen nicht.</summary>
        public static float Drag(Transform eye)
        {
            if (!Settings.Now.aimHelp) return 1f;
            if (!Physics.SphereCast(eye.position, HelpWidth, eye.forward, out var hit, HelpReach, 1 << Layers.Target, QueryTriggerInteraction.Ignore)) return 1f;
            if (!hit.collider.TryGetComponent<Hitbox>(out var part) || part.owner.friendly || !part.owner.Alive) return 1f;
            var enemy = part.owner.GetComponentInParent<Enemy>();
            if (enemy != null && enemy.Surrendered) return 1f;
            if (SmokeCloud.Blocks(eye.position, hit.point)) return 1f;
            return Physics.Linecast(eye.position, hit.point, Layers.ShotMask & ~(1 << Layers.Target), QueryTriggerInteraction.Ignore) ? 1f : HelpSpeed;
        }
    }
}
