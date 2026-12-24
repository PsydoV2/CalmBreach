using UnityEngine;

namespace CalmBreach
{
    /// <summary>Wer getroffen ist, hinterlässt eine Spur: Tropfen beim Gehen, Schleifspuren beim Rutschen.</summary>
    public sealed partial class TargetDummy
    {
        const float BleedTime = 16f;
        const float DripWay = 0.55f, DripPause = 1.3f;
        const float SmearWay = 0.14f, SmearSpeed = 0.5f, SmearHeight = 0.32f;

        Transform woundBone;
        Vector3 woundAt, lastDrip, lastSmear;
        float bleeding, dripClock;

        /// <summary>Zuletzt getroffenes Körperteil.</summary>
        public Transform WoundBone => woundBone;
        /// <summary>Wo es zuletzt getroffen hat. Dort sammelt sich die Lache.</summary>
        public Vector3 WoundPoint => woundBone != null ? woundBone.TransformPoint(woundAt) : chest.position;

        void Bleed(Vector3 point, Transform bone)
        {
            woundBone = bone;
            woundAt = bone.InverseTransformPoint(point);
            if (Game.I.feel.bloodAmount <= 0f) return;
            bleeding = BleedTime;
            dripClock = 0f;
            lastDrip = point;
            lastSmear = chest.position;
        }

        void UpdateBleeding(float dt)
        {
            if (bleeding <= 0f || dt <= 0f) return;
            bleeding -= dt;
            if (Alive)
            {
                dripClock += dt;
                var at = WoundPoint;
                var way = at - lastDrip;
                // Mit der Zeit wird es weniger.
                float rarer = Mathf.Lerp(2.2f, 1f, bleeding / BleedTime);
                if (way.magnitude < DripWay * rarer && dripClock < DripPause * rarer) return;
                Game.I.fx.Drip(at, Vector3.ClampMagnitude(way / Mathf.Max(0.05f, dripClock), 3f));
                lastDrip = at;
                dripClock = 0f;
                return;
            }

            var chestBody = chestBone.body;
            var flat = Vector3.ProjectOnPlane(chestBody.position - lastSmear, Vector3.up);
            if (flat.magnitude < SmearWay) return;
            if (chestBody.position.y - footing < SmearHeight && chestBody.linearVelocity.magnitude > SmearSpeed) Game.I.fx.Smear(chestBody.worldCenterOfMass, flat, Random.Range(0.08f, 0.16f));
            lastSmear = chestBody.position;
        }
    }
}
