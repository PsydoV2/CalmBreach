using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Sprengladung: gedrückt halten setzt sie an eine Tür oder Trockenbauwand, danach liegt der Zünder in der Hand. Zurücktreten, abdrücken.
    /// Nachladen aus der Nähe nimmt sie wieder ab.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class Charge : HeldItem
    {
        public const int Stock = 3;
        const float Reach = 1.7f;
        const float PlaceTime = 0.85f, ContactAt = 0.5f;
        /// <summary>Näher dran zündet sie nicht.</summary>
        public const float SafeDistance = 1.9f;
        const float FuseTime = 0.32f;
        const int WallMask = Layers.ShotMask & ~(1 << Layers.Target);

        public Transform eye;
        public HandMotion motion;
        [Tooltip("Ladung mit den Händen, die sie halten")] public GameObject carried;
        [Tooltip("Nur die Ladung, davon klebt später eine Kopie an der Wand")] public GameObject pack;
        [Tooltip("Zünder mit Hand")] public GameObject detonator;
        [Tooltip("Hebel, der beim Zünden einknickt")] public Transform lever;
        public Vector3 restPosition = new Vector3(0.04f, -0.29f, 0.56f);
        public Vector3 detonatorPosition = new Vector3(0.13f, -0.15f, 0.42f);

        PlacedCharge placed;
        PerforatedPanel panel;
        Vector3 spot, outward;
        float press, squeeze, raise;
        bool holding, touched, needRelease;

        public int Count { get; private set; }
        public PlacedCharge Placed => placed;
        /// <summary>Fortschritt beim Andrücken, 0 bis 1.</summary>
        public float Progress => press;
        public override float SpeedFactor => 0.96f;
        bool TooClose => placed != null && Vector3.Distance(eye.position, placed.transform.position) < SafeDistance;

        /// <summary>Was die Maustaste gerade bewirkt, sonst null.</summary>
        public string Prompt
        {
            get
            {
                if (!Ready) return null;
                if (placed != null) return placed.Lit ? null : TooClose ? "Erst zurücktreten" : "Zünden";
                return Count > 0 && panel != null ? "Halten: Ladung anbringen" : null;
            }
        }

        public void Refill()
        {
            Count = Stock;
            if (placed != null) Destroy(placed.gameObject);
            placed = null;
            press = 0f;
        }

        void OnDisable()
        {
            press = squeeze = raise = 0f;
            holding = touched = false;
            panel = null;
        }

        public override void SetTrigger(bool held, bool pressed)
        {
            needRelease &= held;
            holding = held && !needRelease;
            if (!pressed || !Ready || placed == null || placed.Lit) return;
            if (TooClose) return;
            squeeze = 1f;
            needRelease = true;
            var game = Game.I;
            game.sound.Play(game.sounds.chargeArm != null ? game.sounds.chargeArm : game.sounds.switchClick, game.feel.volumeMechanics, 0.02f, null, 0f);
            placed.Ignite(FuseTime);
        }

        /// <summary>Eine angebrachte Ladung lässt sich wieder abnehmen.</summary>
        public override void Reload()
        {
            if (!Ready || placed == null || placed.Lit || Vector3.Distance(eye.position, placed.transform.position) > Reach + 0.4f) return;
            Destroy(placed.gameObject);
            placed = null;
            Count++;
            raise = 0f;
            Game.I.sound.Play(Game.I.sounds.gearSwitch, Game.I.feel.volumeMechanics * 0.7f, 0.05f);
        }

        void Update()
        {
            float dt = Game.I.clock.PlayerDelta;
            squeeze = Mathf.MoveTowards(squeeze, 0f, dt / 0.45f);
            raise = Mathf.MoveTowards(raise, 1f, dt / 0.3f);
            if (placed != null || Count == 0) return;
            // Die Stelle bleibt beim Andrücken fest, auch wenn der Blick etwas wandert.
            if (press <= 0f || !Near()) Aim();
            if (!Ready || !holding || panel == null)
            {
                press = Mathf.MoveTowards(press, 0f, dt / 0.3f);
                touched &= press > 0f;
                return;
            }
            press += dt / PlaceTime;
            if (!touched && press >= ContactAt)
            {
                touched = true;
                Game.I.sound.Play(Game.I.sounds.chargePlace, Game.I.feel.volumeMechanics, 0.03f, spot);
            }
            if (press >= 1f) Stick();
        }

        bool Near() => Vector3.Distance(eye.position, spot) < Reach + 0.3f && Vector3.Dot(eye.forward, (spot - eye.position).normalized) > 0.6f;

        /// <summary>Sucht vor dem Spieler eine geschlossene Tür oder eine Trockenbauwand, die ein mannshohes Loch hergibt.</summary>
        void Aim()
        {
            panel = null;
            if (!Physics.Raycast(eye.position, eye.forward, out var hit, Reach, WallMask, QueryTriggerInteraction.Ignore)) return;
            if (!hit.collider.TryGetComponent<PerforatedPanel>(out var found) || Mathf.Abs(hit.normal.y) > 0.3f) return;
            var door = found.GetComponentInParent<Door>();
            if (door != null ? door.Open : !found.Passable(hit.point)) return;
            if (Mathf.Abs(Vector3.Dot(hit.normal, found.transform.forward)) < 0.8f) return;

            var local = found.transform.InverseTransformPoint(hit.point);
            float side = Mathf.Max(0f, found.size.x * 0.5f - 0.22f), floor = -found.size.y * 0.5f;
            local.x = Mathf.Clamp(local.x, -side, side);
            local.y = Mathf.Clamp(local.y, floor + 1f, floor + 1.45f);
            if (found.IsOpen(found.transform.TransformPoint(local))) return;
            panel = found;
            spot = found.transform.TransformPoint(local);
            outward = hit.normal;
        }

        void Stick()
        {
            var copy = Instantiate(pack, spot, Quaternion.LookRotation(outward, Vector3.up));
            copy.transform.localScale = Vector3.one;
            foreach (var part in copy.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Layers.Debris;
            copy.transform.SetParent(panel.transform, true);
            placed = copy.AddComponent<PlacedCharge>();
            placed.Attach(panel, -outward);
            Count--;
            if (Game.I.mission != null) Game.I.mission.SetOut();
            press = raise = 0f;
            touched = false;
            needRelease = true;
            Game.I.Noise(spot, 3f);
        }

        void LateUpdate()
        {
            bool inspecting = motion.Inspecting, trigger = placed != null && !inspecting;
            carried.SetActive(inspecting || !trigger && Count > 0);
            detonator.SetActive(trigger);

            float up = Mathf.SmoothStep(0f, 1f, raise);
            var hidden = new Vector3(0f, -0.3f, -0.05f) * (1f - up);
            if (trigger)
            {
                float nip = Mathf.SmoothStep(0f, 1f, squeeze * 1.6f);
                lever.localRotation = Quaternion.Euler(17f * nip, 0f, 0f);
                motion.Place(this, detonatorPosition + hidden + motion.Bob + new Vector3(0f, 0f, -0.012f) * nip, Quaternion.Euler(motion.Sway + new Vector3(-3f * nip, 0f, 0f)));
                return;
            }

            // Vom Bauch an die Wand führen, andrücken, kurz nachdrücken
            float push = Mathf.SmoothStep(0f, 1f, press / ContactAt);
            float lean = press > ContactAt ? Mathf.Sin((press - ContactAt) / (1f - ContactAt) * Mathf.PI) : 0f;
            var position = restPosition + hidden + motion.Bob + new Vector3(0f, -0.05f, 0f) * motion.Run;
            var rotation = Quaternion.Euler(motion.Sway + new Vector3(26f, -8f, 0f)) * Quaternion.Euler(0f, 180f, 0f);
            if (push > 0f && panel != null)
            {
                var wall = eye.InverseTransformPoint(spot + outward * (0.02f - 0.012f * lean));
                position = Vector3.Lerp(position, wall, push);
                rotation = Quaternion.Slerp(rotation, Quaternion.Inverse(eye.rotation) * Quaternion.LookRotation(outward, Vector3.up), push);
            }
            motion.Place(this, position, rotation);
        }
    }
}
