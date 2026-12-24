using UnityEngine;

namespace CalmBreach
{
    /// <summary>Flinten: Repetieren und Patrone für Patrone laden, zuerst aus dem Halter am Gehäuse, danach vom Gürtel.</summary>
    public sealed partial class WeaponView
    {
        const float PumpForwardAt = 0.34f, PumpEnd = 0.5f;
        static readonly Quaternion Upright = Quaternion.LookRotation(Vector3.up, Vector3.back);

        [Header("Flinten")]
        [Tooltip("Vorderschaft, der nach jedem Schuss repetiert wird")] public Transform pump;
        [Tooltip("Patronen im Halter außen am Gehäuse, die zuletzt genommene zuerst")] public Transform[] spare = new Transform[0];

        readonly Curve shellWay = new Curve((0f, default), (0.1f, default), (0.2f, default), (0.42f, default), (Weapon.ShellInAt, default));
        readonly Curve handWay = new Curve((0f, default), (0.1f, default), (0.2f, default), (0.42f, default), (Weapon.ShellInAt, default), (Weapon.ShellInAt + 0.07f, default), (1f, default));

        /// <summary>Bewegt Vorderschaft und Hand, 1 = ganz hinten.</summary>
        void Pull(float amount)
        {
            var offset = Vector3.back * (PumpTravel * amount);
            pump.localPosition = pumpRest + offset;
            leftHand.localPosition = handRest + offset;
            bolt.localPosition = boltRest + Vector3.back * (boltTravel * amount);
        }

        /// <summary>Repetieren nach dem Schuss. Die ganze Waffe geht mit: zurück und leicht verkantet, dann satt nach vorn.</summary>
        float AnimatePump(float dt)
        {
            float before = pumpClock;
            pumpClock += dt;
            float frequency = Game.I.feel.gunSpringFrequency;
            if (before < PumpBackAt && pumpClock >= PumpBackAt) Game.I.sound.Play(weapon.data.boltBack, Game.I.feel.volumeMechanics, 0.03f);
            if (before < PumpBackAt + 0.09f && pumpClock >= PumpBackAt + 0.09f)
            {
                Eject();
                kickPosition.Hit(new Vector3(0f, -0.002f, -0.01f), frequency);
            }
            if (before < PumpForwardAt + 0.08f && pumpClock >= PumpForwardAt + 0.08f)
            {
                Game.I.sound.Play(weapon.data.boltForward, Game.I.feel.volumeMechanics, 0.03f);
                kickPosition.Hit(new Vector3(0f, 0.002f, 0.012f), frequency);
                kickRotation.Hit(new Vector3(1.2f, 0f, 0.8f), frequency);
            }
            float pull = Curve.Window(PumpBackAt, PumpBackAt + 0.1f, PumpForwardAt, PumpEnd, pumpClock);
            Pull(pull);
            return pull;
        }

        void ShowSpare()
        {
            for (int i = 0; i < spare.Length; i++) spare[i].gameObject.SetActive(i < weapon.Spare);
        }

        Vector3 LoadShells(float dt, out Vector3 euler)
        {
            bool loading = weapon.Reloading && !weapon.Closing;
            shellPose = Mathf.SmoothDamp(shellPose, loading ? 1f : 0f, ref shellSpeed, loading ? 0.1f : 0.075f, Mathf.Infinity, dt);
            float pull = 0f;
            if (!weapon.Reloading) pull = AnimatePump(dt);
            else
            {
                pull = Curve.Window(0.26f, 0.46f, 0.56f, 0.78f, weapon.PumpProgress);
                Pull(pull);
            }
            ShowSpare();

            var belt = magazineRest + new Vector3(-0.09f, -0.2f, -0.12f);
            var port = magazineRest + new Vector3(0f, 0f, 0.02f);
            var under = magazineRest + new Vector3(-0.004f, -0.034f, -0.052f);
            float t = weapon.ShellPhase; // bleibt nach der letzten Patrone stehen, die Hand kehrt von dort zurück
            bool holder = weapon.FromHolder, stocking = weapon.Stocking;
            var slot = weapon.HolderSlot >= 0 && weapon.HolderSlot < spare.Length ? spare[weapon.HolderSlot].localPosition : belt;
            var from = holder ? slot : belt;
            if (stocking) shellWay.Set(belt, belt, belt + new Vector3(0f, 0.05f, 0.03f), slot + new Vector3(-0.045f, 0.012f, 0f), slot);
            else shellWay.Set(from, from, holder ? from + new Vector3(-0.03f, 0.014f, 0f) : from + new Vector3(0.015f, 0.05f, 0.03f), under, port);

            // Hochkant steckt sie im Halter, waagerecht geht sie ins Rohr. Die Hand dreht sich mit.
            float flat = holder ? Curve.Step(0.16f, 0.4f, t) : stocking ? 1f - Curve.Step(0.12f, 0.38f, t) : 1f;
            float nextUpright = !stocking && weapon.Spare > 0 ? 1f : 0f;
            float handFlat = t < Weapon.ShellInAt ? flat : Mathf.Lerp(stocking ? 0f : 1f, stocking ? 1f : 1f - nextUpright, Curve.Step(Weapon.ShellInAt + 0.08f, 0.95f, t));
            var hold = Quaternion.Slerp(Grab, Quaternion.identity, handFlat);
            Vector3 Offset(float level) => Vector3.Lerp(new Vector3(-0.03f, -0.016f, 0.004f), new Vector3(0.004f, -0.034f, -0.022f), level);

            var next = stocking ? belt + Offset(1f) : weapon.Spare > 0 ? spare[weapon.Spare - 1].localPosition + Offset(0f) : belt + Offset(1f);
            var first = from + Offset(holder ? 0f : 1f);
            var last = stocking ? slot + Offset(0f) : port + Offset(1f);
            handWay.Set(stocking ? next : first, stocking ? next : first, shellWay.At(0.2f) + Offset(stocking ? 1f : holder ? 0.1f : 1f), stocking ? slot + new Vector3(-0.045f, 0.012f, 0f) + Offset(0f) : under + Offset(1f), last,
                last + (stocking ? new Vector3(-0.03f, 0f, 0f) : new Vector3(0f, -0.016f, 0f)), next);

            magazine.SetLocalPositionAndRotation(shellWay.At(t), Quaternion.Slerp(Upright, Quaternion.identity, flat));
            magazine.gameObject.SetActive(loading && t >= Weapon.ShellGrabAt && t < Weapon.ShellInAt);

            float at = Mathf.Clamp01(shellPose);
            if (at > 0.001f)
            {
                leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, handWay.At(t), at);
                leftHand.localRotation = Quaternion.Slerp(Quaternion.identity, hold, at);
            }
            else leftHand.localRotation = Quaternion.identity;
            if (left != null) left.Open = !weapon.Reloading ? 0f : loading ? Mathf.Max(1f - Curve.Step(0.02f, Weapon.ShellGrabAt, t), 0.8f * Curve.Step(Weapon.ShellInAt - 0.02f, Weapon.ShellInAt + 0.08f, t)) : Mathf.Min(1f, shellPose * 1.6f);

            float busy = 1f - 0.55f * weapon.AimBlend;
            euler = new Vector3(-15f, 10f, -48f) * shellPose + new Vector3(2.4f, 0f, -4.5f) * (pull * busy);
            return new Vector3(-0.03f, 0.085f, 0.03f) * shellPose + new Vector3(0.002f, -0.005f, -0.014f) * (pull * busy);
        }
    }
}
