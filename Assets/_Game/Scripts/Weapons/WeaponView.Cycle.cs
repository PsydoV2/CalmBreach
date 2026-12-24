using UnityEngine;

namespace CalmBreach
{
    /// <summary>Repetiergewehr: Nach jedem Schuss öffnet die rechte Hand den Kammerstängel, zieht ihn zurück und schließt ihn wieder.</summary>
    public sealed partial class WeaponView
    {
        const float CycleAt = 0.13f, CycleTime = 0.86f, EjectAt = 0.4f;

        [Header("Repetiergewehr")]
        [Tooltip("Knauf des Kammerstängels in Koordinaten des Verschlusses. Null: kein Repetiergewehr")] public Vector3 boltKnob;

        Vector3 rightRest;

        bool Cycles => boltKnob != Vector3.zero;

        /// <summary>Repetieren läuft noch.</summary>
        public bool Cycling => Cycles && pumpClock < CycleAt + CycleTime;

        /// <summary>Stellt Verschluss und rechte Hand. p von 0 bis 1 ist ein ganzer Griff. Gibt zurück, wie weit die Hand unterwegs ist.</summary>
        float PoseBolt(float p)
        {
            float lift = Curve.Window(0.14f, 0.25f, 0.68f, 0.79f, p), back = Curve.Window(0.25f, 0.43f, 0.49f, 0.67f, p), away = Curve.Window(0f, 0.15f, 0.79f, 1f, p);
            var turn = Quaternion.Euler(0f, 0f, 62f * lift);
            bolt.SetLocalPositionAndRotation(boltRest + Vector3.back * (boltTravel * back), turn);
            if (right != null)
            {
                var knob = bolt.localPosition + turn * boltKnob;
                right.transform.SetLocalPositionAndRotation(Vector3.Lerp(rightRest, knob + new Vector3(0.012f, -0.03f, -0.03f), away) + new Vector3(0.03f, 0f, 0f) * Mathf.Sin(away * Mathf.PI), Quaternion.Euler(-18f * away, -14f * away, (-24f + 30f * lift) * away));
                right.OnTrigger = away > 0.02f ? 0f : right.OnTrigger;
            }
            return away;
        }

        /// <summary>Nach dem Schuss. Die Hülse fliegt erst, wenn der Verschluss hinten ist.</summary>
        Vector3 AnimateCycle(float dt, out Vector3 euler)
        {
            float before = Mathf.Clamp01((pumpClock - CycleAt) / CycleTime);
            pumpClock += dt;
            float p = Mathf.Clamp01((pumpClock - CycleAt) / CycleTime), volume = Game.I.feel.volumeMechanics;
            if (before < Weapon.BoltBackAt && p >= Weapon.BoltBackAt) Game.I.sound.Play(weapon.data.boltBack, volume, 0.03f);
            if (before < EjectAt && p >= EjectAt)
            {
                Eject();
                kickPosition.Hit(new Vector3(0f, 0f, -0.012f), Bounce);
            }
            if (before < Weapon.BoltForwardAt && p >= Weapon.BoltForwardAt)
            {
                Game.I.sound.Play(weapon.data.boltForward, volume, 0.03f);
                kickPosition.Hit(new Vector3(0f, 0f, 0.012f), Bounce);
                kickRotation.Hit(new Vector3(1f, 0f, -1.2f), Bounce);
            }
            float busy = PoseBolt(p) * (1f - 0.7f * weapon.AimBlend), pull = Curve.Window(0.26f, 0.42f, 0.49f, 0.65f, p) * (1f - 0.7f * weapon.AimBlend);
            euler = new Vector3(-4f, -5f, -13f) * busy + new Vector3(-1.6f, 0f, -2f) * pull;
            return new Vector3(-0.05f, 0.03f, 0.07f) * busy + new Vector3(0f, 0f, -0.012f) * pull;
        }
    }
}
