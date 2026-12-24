using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Magazinwechsel. Mit Rest im Magazin nimmt die Hand es heraus und steckt es weg, leer fällt es zu Boden.
    /// Zeiten: 0 bis 1 ist der Wechsel, 1 bis 2 das Durchladen.
    /// </summary>
    public sealed partial class WeaponView
    {
        // Hand seitlich um ein stehendes Magazin: Handfläche nach rechts, Handgelenk nach unten
        static readonly Quaternion Grab = Quaternion.LookRotation(Vector3.up, Vector3.right);

        static readonly Curve SwapShift = new Curve((0f, default), (0.1f, new Vector3(-0.012f, 0.04f, 0.012f)), (0.22f, new Vector3(-0.022f, 0.066f, 0.026f)), (0.45f, new Vector3(-0.02f, 0.072f, 0.032f)),
            (0.72f, new Vector3(-0.018f, 0.078f, 0.03f)), (0.84f, new Vector3(-0.014f, 0.052f, 0.018f)), (1f, default));
        static readonly Curve SwapTurn = new Curve((0f, default), (0.1f, new Vector3(-7f, 5f, -17f)), (0.22f, new Vector3(-15f, 10f, -36f)), (0.45f, new Vector3(-18f, 12f, -41f)),
            (0.72f, new Vector3(-15f, 9f, -36f)), (0.86f, new Vector3(-7f, 4f, -16f)), (1f, default));
        static readonly Curve EmptyShift = new Curve((0f, default), (0.1f, new Vector3(-0.012f, 0.04f, 0.012f)), (0.22f, new Vector3(-0.022f, 0.066f, 0.026f)), (0.45f, new Vector3(-0.02f, 0.072f, 0.032f)),
            (0.72f, new Vector3(-0.018f, 0.078f, 0.03f)), (0.95f, new Vector3(-0.022f, 0.062f, 0.04f)), (1.45f, new Vector3(-0.022f, 0.058f, 0.03f)), (1.62f, new Vector3(-0.016f, 0.04f, 0.03f)), (2f, default));
        static readonly Curve EmptyTurn = new Curve((0f, default), (0.1f, new Vector3(-7f, 5f, -17f)), (0.22f, new Vector3(-14f, 10f, -34f)), (0.45f, new Vector3(-17f, 12f, -39f)),
            (0.72f, new Vector3(-15f, 9f, -36f)), (0.95f, new Vector3(-10f, 8f, -27f)), (1.45f, new Vector3(-9f, 7f, -24f)), (1.62f, new Vector3(-5f, 4f, -14f)), (2f, default));

        const float GrabAt = 0.16f, StowedAt = 0.38f, PouchAt = 0.47f, ChargeAt = 1.2f, PulledAt = 1.46f, LetGoAt = 1.56f;

        [Header("Nachladen")]
        [Tooltip("Handfläche am Magazin. Null: passend zum gewählten Magazin")] public Vector3 magazineGrip;
        [Tooltip("Hand am Magazin steht wie am Griff, bei Pistolen")] public bool magazineUpright;
        [Tooltip("Ladegriff, den die Hand zurückzieht. Leer bei Pistolen, dort fasst sie den Schlitten")] public Transform handle;
        public float handleTravel = 0.05f;
        [Tooltip("Hand am Ladegriff oder Schlitten")] public Vector3 chargePoint, chargeEuler;
        [Tooltip("Oberste Patrone im Magazin")] public GameObject round;
        [Tooltip("Sichtfenster im Magazin, das unterste zuerst")] public GameObject[] gauge = new GameObject[0];
        [Tooltip("Patronen im Gurt, die vorderste zuerst")] public GameObject[] belt = new GameObject[0];
        [Tooltip("Klappe über der Zuführung, schwenkt beim Wechseln auf")] public Transform cover;

        Curve swapHand, emptyHand;
        Vector3 magazineHand, handleRest;
        Quaternion magazineHold, magazineTurn, charging;

        /// <summary>Legt die Wege der linken Hand für das gewählte Magazin fest.</summary>
        void PlanReload()
        {
            if (weapon.data.shellTime > 0f || drum != null) return;
            var bounds = MagazineBounds();
            bool wide = bounds.size.z > 0.1f; // Trommel: von unten tragen
            magazineHold = magazineUpright || wide ? Quaternion.identity : Grab;
            magazineHand = magazineRest + (magazineGrip != Vector3.zero ? magazineGrip : wide ? new Vector3(0f, bounds.min.y - 0.012f, bounds.center.z) : new Vector3(-0.024f, bounds.min.y + 0.042f, bounds.center.z + bounds.size.z * 0.02f));
            charging = Quaternion.Euler(chargeEuler);

            Vector3 at = magazineHand, pouch = at + new Vector3(-0.08f, -0.27f, -0.07f), under = at + new Vector3(-0.004f, -0.075f, 0f), pulled = chargePoint + Vector3.back * (handle != null ? handleTravel : boltTravel * 0.3f);
            swapHand = new Curve((0f, handRest), (GrabAt, at), (Weapon.MagOutAt, at), (0.27f, at + Vector3.down * 0.075f), (StowedAt, pouch), (PouchAt, pouch), (0.64f, under + new Vector3(-0.01f, -0.02f, -0.006f)), (0.7f, under), (Weapon.MagInAt, at), (0.84f, at), (1f, handRest));
            emptyHand = new Curve((0f, handRest), (StowedAt - 0.04f, pouch), (PouchAt, pouch), (0.64f, under + new Vector3(-0.01f, -0.02f, -0.006f)), (0.7f, under), (Weapon.MagInAt, at), (0.86f, at),
                (ChargeAt, chargePoint), (ChargeAt + 0.05f, chargePoint), (PulledAt, pulled), (LetGoAt, pulled + new Vector3(-0.012f, 0f, -0.006f)), (2f, handRest));
            // Beim Repetiergewehr lädt die rechte Hand durch, die linke geht gleich zurück.
            if (Cycles) emptyHand = new Curve((0f, handRest), (StowedAt - 0.04f, pouch), (PouchAt, pouch), (0.64f, under + new Vector3(-0.01f, -0.02f, -0.006f)), (0.7f, under), (Weapon.MagInAt, at), (0.86f, at), (1.08f, handRest), (2f, handRest));
        }

        Bounds MagazineBounds()
        {
            var bounds = new Bounds();
            foreach (var filter in magazine.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    bounds.Encapsulate(magazine.InverseTransformPoint(filter.transform.TransformPoint(corner)));
                }
            }
            return bounds;
        }

        void RestMagazine()
        {
            magazine.gameObject.SetActive(true);
            magazine.SetLocalPositionAndRotation(magazineRest, magazineTurn);
            if (handle != null) handle.localPosition = handleRest;
            if (cover != null) cover.localRotation = Quaternion.identity;
            if (Cycles) PoseBolt(1f);
            ShowRounds(weapon.Ammo);
        }

        void ShowRounds(int count)
        {
            if (round != null) round.SetActive(count > 0);
            for (int i = 0; i < belt.Length; i++) belt[i].SetActive(count > i);
            for (int i = 0; i < gauge.Length; i++) gauge[i].SetActive(count * gauge.Length > (gauge.Length - 1 - i) * weapon.Stats.magazineSize);
        }

        Vector3 SwapMagazine(out Vector3 euler)
        {
            bool empty = weapon.ReloadCharges;
            float time = weapon.Stats.reloadTime, t = weapon.ReloadClock / time;
            if (t > 1f) t = 1f + (weapon.ReloadClock - time) / weapon.data.chargeTime;

            var hand = (empty ? emptyHand : swapHand).At(t);
            float hold = empty ? Curve.Window(PouchAt - 0.1f, PouchAt, 0.86f, 1.08f, t) : Curve.Window(0f, GrabAt, 0.86f, 0.98f, t);
            float charge = empty && !Cycles ? Curve.Window(0.9f, ChargeAt - 0.04f, LetGoAt, 1.9f, t) : 0f;
            // Unterwegs neigt sich das frische Magazin und richtet sich erst am Schacht auf.
            var tilt = Quaternion.Euler(22f * Curve.Window(StowedAt, PouchAt, 0.52f, 0.69f, t), 0f, 14f * Curve.Window(StowedAt, PouchAt, 0.52f, 0.69f, t));
            var turn = Quaternion.Slerp(Quaternion.Slerp(Quaternion.identity, tilt * magazineHold, hold), charging, charge);
            leftHand.SetLocalPositionAndRotation(hand, turn);
            if (left != null)
                left.Open = Mathf.Max(empty ? Curve.Window(0f, 0.08f, PouchAt - 0.04f, PouchAt, t) : Mathf.Max(Curve.Window(0f, 0.06f, GrabAt - 0.05f, GrabAt, t), Curve.Window(StowedAt, StowedAt + 0.03f, PouchAt - 0.03f, PouchAt, t)),
                    0.25f * Curve.Window(GrabAt, GrabAt, 0.8f, 0.82f, t), empty && !Cycles ? Mathf.Max(Curve.Window(0.82f, 0.88f, 1.12f, ChargeAt, t), Curve.Window(LetGoAt - 0.04f, LetGoAt, 1.85f, 1.98f, t)) : Curve.Window(0.82f, 0.86f, 0.93f, 0.99f, t));

            bool fresh = t > (StowedAt + PouchAt) * 0.5f, inside = t < Weapon.MagOutAt || t >= Weapon.MagInAt;
            if (inside) magazine.SetLocalPositionAndRotation(magazineRest, magazineTurn);
            else if (fresh || !empty)
            {
                var carried = turn * Quaternion.Inverse(magazineHold);
                magazine.SetLocalPositionAndRotation(hand + carried * (magazineRest - magazineHand), carried * magazineTurn);
            }
            else
            {
                // Fällt erst durch den Schacht, dann frei.
                float fall = (t - Weapon.MagOutAt) * time;
                var down = Vector3.Slerp(Vector3.down, transform.InverseTransformDirection(Vector3.down), fall * 6f);
                magazine.SetLocalPositionAndRotation(magazineRest + down * (0.25f * fall + 4.9f * fall * fall), Quaternion.Euler(-70f * fall, 0f, 30f * fall) * magazineTurn);
            }
            magazine.gameObject.SetActive(fresh || t < StowedAt);
            ShowRounds(fresh ? weapon.Stats.magazineSize : weapon.Ammo);

            float pull = empty ? Curve.Step(ChargeAt + 0.05f, PulledAt, t) : 0f, away = Mathf.InverseLerp(LetGoAt, 1f + Weapon.BoltForwardAt, t);
            if (handle != null) handle.localPosition = handleRest + Vector3.back * (handleTravel * pull * (1f - away));
            // Nach dem letzten Schuss steht der Verschluss schon offen.
            if (cover != null) cover.localRotation = Quaternion.Euler(0f, 0f, -74f * Curve.Window(0.06f, 0.15f, 0.84f, 0.93f, t));
            if (Cycles) PoseBolt(empty ? Mathf.Clamp01(t - 1f) : 1f);
            else bolt.localPosition = boltRest + Vector3.back * (empty ? boltTravel * (1f + 0.27f * pull) * (1f - away) : 0f);

            euler = (empty ? EmptyTurn : SwapTurn).At(t);
            return (empty ? EmptyShift : SwapShift).At(t);
        }
    }
}
