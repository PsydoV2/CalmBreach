using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Revolver: Die Trommel dreht nach jedem Schuss weiter und schwenkt zum Laden nach links aus.
    /// Die linke Hand wirft die Hülsen aus und setzt alle sechs Patronen mit dem Schnelllader auf einmal.
    /// </summary>
    public sealed partial class WeaponView
    {
        const float SwingAt = 0.1f, SwungAt = 0.19f, PushAt = 0.3f, LoaderAt = 0.5f, ShutAt = 0.92f;

        static readonly Curve DrumShift = new Curve((0f, default), (0.12f, new Vector3(-0.03f, 0.03f, -0.02f)), (0.27f, new Vector3(-0.045f, 0.05f, -0.03f)), (0.34f, new Vector3(-0.045f, 0.052f, -0.03f)),
            (0.5f, new Vector3(-0.035f, 0.045f, -0.02f)), (Weapon.MagInAt, new Vector3(-0.04f, 0.04f, -0.02f)), (0.88f, new Vector3(-0.03f, 0.03f, -0.015f)), (1f, default));
        static readonly Curve DrumTurn = new Curve((0f, default), (0.12f, new Vector3(-8f, 8f, -14f)), (0.27f, new Vector3(-46f, 14f, -20f)), (0.34f, new Vector3(-48f, 14f, -20f)),
            (0.5f, new Vector3(16f, 14f, -26f)), (Weapon.MagInAt, new Vector3(20f, 12f, -24f)), (0.88f, new Vector3(6f, 8f, -12f)), (1f, default));

        [Header("Revolver")]
        [Tooltip("Arm, mit dem die Trommel ausschwenkt")] public Transform crane;
        public Transform drum;
        public Transform hammer;
        [Tooltip("Hülsen und Geschosse je Kammer, in der Reihenfolge der Schüsse")] public GameObject[] cases = new GameObject[0], bullets = new GameObject[0];

        readonly Curve drumHand = new Curve((0f, default), (0.13f, default), (0.21f, default), (0.27f, default), (PushAt, default), (0.36f, default), (LoaderAt - 0.03f, default), (LoaderAt + 0.02f, default), (0.7f, default), (Weapon.MagInAt, default), (0.83f, default), (0.87f, default), (ShutAt, default), (1f, default));
        float drumAngle, drumSpeed, drumTarget;

        void SpinDrum() => drumTarget += 360f / Mathf.Max(1, cases.Length);

        Vector3 TurnDrum(float dt, out Vector3 euler)
        {
            bool loading = weapon.Reloading;
            float time = weapon.Stats.reloadTime, t = loading ? weapon.ReloadClock / time : 1f, before = t - (loading ? dt / time : 0f);
            float turned = sinceShot > 0.05f ? drumTarget : drumTarget - 360f / cases.Length;
            if (dt > 0f) drumAngle = Mathf.SmoothDamp(drumAngle, turned, ref drumSpeed, 0.028f, Mathf.Infinity, dt);
            drum.localRotation = Quaternion.Euler(0f, 0f, drumAngle);
            // Der Hahn fällt mit dem Schuss und spannt sich mit der Trommel wieder.
            float cocked = weapon.Ammo > 0 && !loading ? Curve.Step(0.06f, 0.2f, sinceShot) : 0f;
            hammer.localRotation = Quaternion.Euler(-42f * cocked, 0f, 0f);

            float open = loading ? Curve.Window(SwingAt, SwungAt, 0.85f, ShutAt, t) : 0f;
            crane.localRotation = Quaternion.Euler(0f, 0f, 96f * open);

            bool thrown = loading && t >= PushAt && t < Weapon.MagInAt;
            for (int i = 0; i < cases.Length; i++)
            {
                cases[i].SetActive(!thrown);
                bullets[i].SetActive(!thrown && i >= cases.Length - weapon.Ammo);
            }

            if (!loading)
            {
                magazine.gameObject.SetActive(false);
                float late = joinsLate ? Curve.Step(0f, 0.75f, motion.Drop) : 0f;
                leftHand.SetLocalPositionAndRotation(handRest + new Vector3(-0.1f, -0.2f, -0.12f) * late, Quaternion.identity);
                if (left != null) left.Open = late;
                euler = Vector3.zero;
                return Vector3.zero;
            }

            float volume = Game.I.feel.volumeMechanics;
            if (before < PushAt && t >= PushAt)
            {
                Game.I.sound.Play(weapon.data.boltBack, volume, 0.03f);
                kickPosition.Hit(new Vector3(0f, -0.012f, -0.012f), Bounce);
                for (int i = 0; i < cases.Length; i++) Game.I.fx.EjectCasing(cases[i].transform.position, transform.rotation * Quaternion.Euler(Random.Range(-20f, 20f), 180f + Random.Range(-35f, 35f), 0f), motor.Velocity, weapon.data);
            }
            if (before < ShutAt - 0.015f && t >= ShutAt - 0.015f)
            {
                Game.I.sound.Play(weapon.data.boltForward, volume, 0.03f);
                kickRotation.Hit(new Vector3(0f, 0f, 6f), Bounce);
            }

            // Mitte der ausgeschwenkten Trommel in Koordinaten der Waffe
            var middle = transform.InverseTransformPoint(drum.position);
            var side = middle + new Vector3(-0.045f, -0.036f, 0.012f);
            var rod = middle + new Vector3(-0.012f, -0.012f, 0.085f);
            var pouch = handRest + new Vector3(-0.09f, -0.24f, -0.1f);
            var behind = magazineRest + new Vector3(-0.006f, 0f, -0.075f);
            var hold = new Vector3(-0.036f, -0.03f, -0.03f); // Hand am Knauf des Laders
            drumHand.Set(handRest, side, side, rod + Vector3.forward * 0.03f, rod, side, pouch, pouch, behind + hold, magazineRest + hold, magazineRest + hold + new Vector3(-0.03f, -0.02f, -0.02f), side + Vector3.left * 0.02f, handRest + new Vector3(-0.03f, 0f, 0.03f), handRest);
            float hands = Curve.Window(0.02f, 0.13f, 0.88f, 0.99f, t);
            leftHand.SetLocalPositionAndRotation(drumHand.At(t), Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(8f, 24f, -18f), hands));
            if (left != null) left.Open = Mathf.Max(0.75f * Curve.Window(0.02f, 0.08f, LoaderAt - 0.06f, LoaderAt, t), 0.75f * Curve.Window(0.79f, 0.83f, 0.94f, 0.99f, t));

            bool shown = t >= LoaderAt && t < 0.97f;
            magazine.gameObject.SetActive(shown);
            if (shown)
            {
                if (t < 0.82f) magazine.SetLocalPositionAndRotation(drumHand.At(t) - hold, magazineTurn * Quaternion.Euler(18f * (1f - Curve.Step(0.56f, 0.7f, t)), 0f, 0f));
                else
                {
                    float fall = (t - 0.82f) * time;
                    magazine.SetLocalPositionAndRotation(magazineRest + new Vector3(-0.06f * fall, 0f, -0.35f * fall) + transform.InverseTransformDirection(Vector3.down) * (4.9f * fall * fall), Quaternion.Euler(-160f * fall, 40f * fall, 0f) * magazineTurn);
                }
                if (round != null) round.SetActive(t < Weapon.MagInAt);
            }

            euler = DrumTurn.At(t);
            return DrumShift.At(t);
        }
    }
}
