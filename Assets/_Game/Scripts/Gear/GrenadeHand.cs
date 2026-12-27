using UnityEngine;

namespace CalmBreach
{
    public enum GrenadeKind { Splitter, Blend, Rauch, Gas }

    /// <summary>Granate in der Hand: Taste halten holt aus, loslassen wirft.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class GrenadeHand : HeldItem
    {
        const float RaiseTime = 0.3f;
        const float ThrowTime = 0.36f;
        const float ReleaseAt = 0.07f;
        const float PullAt = 0.5f; // Anteil am Ausholen, bei dem der Ring herauskommt

        // Rechte Hand: vor die Brust, dann neben den Kopf. Beim Wurf nach vorn und im Schwung nach links unten.
        static readonly Curve RaiseShift = new Curve((0f, new Vector3(-0.02f, -0.34f, 0f)), (0.38f, new Vector3(-0.07f, -0.035f, 0.02f)), (0.56f, new Vector3(-0.065f, -0.03f, 0.02f)), (1f, default));
        static readonly Curve RaiseTurn = new Curve((0f, new Vector3(20f, 0f, 0f)), (0.38f, new Vector3(6f, 0f, 14f)), (0.56f, new Vector3(4f, 0f, 9f)), (1f, new Vector3(-34f, 6f, -10f)));
        static readonly Curve ThrowShift = new Curve((0f, default), (ReleaseAt, new Vector3(-0.07f, 0.055f, 0.22f)), (0.13f, new Vector3(-0.13f, -0.05f, 0.24f)), (0.24f, new Vector3(-0.2f, -0.28f, 0.1f)), (ThrowTime, new Vector3(-0.2f, -0.55f, 0f)));
        static readonly Curve ThrowTurn = new Curve((0f, new Vector3(-34f, 6f, -10f)), (ReleaseAt, new Vector3(38f, 0f, 4f)), (0.15f, new Vector3(82f, -14f, 16f)), (ThrowTime, new Vector3(100f, -20f, 20f)));
        // Linke Hand am Ring, in Koordinaten der Granate
        static readonly Curve PullShift = new Curve((0f, new Vector3(-0.2f, -0.12f, -0.02f)), (0.38f, new Vector3(-0.042f, 0.012f, -0.012f)), (0.46f, new Vector3(-0.042f, 0.012f, -0.012f)), (0.62f, new Vector3(-0.12f, 0.02f, -0.02f)), (1f, new Vector3(-0.4f, -0.4f, -0.1f)));
        static readonly Quaternion PullTurn = Quaternion.LookRotation(Vector3.up, Vector3.right);

        public Transform eye;
        public HandMotion motion;
        public Grenade fragPrefab;
        public Grenade flashPrefab;
        public Grenade smokePrefab;
        [Tooltip("Werfen nur Gegner mit Maske, der Spieler verschießt Gas")] public Grenade gasPrefab;
        public GameObject fragModel;
        public GameObject flashModel;
        public GameObject smokeModel;
        [Tooltip("Ring und Splint je Modell, in der Reihenfolge der Arten")] public GameObject[] pins;
        [Tooltip("Ring in der linken Hand")] public GameObject pulled;
        public Hand left, right;
        public Texture2D fragIcon, flashIcon, smokeIcon, fragHudIcon, flashHudIcon, smokeHudIcon;
        public Vector3 raisedPosition = new Vector3(0.12f, -0.115f, 0.4f);

        GrenadeKind kind;
        float raise;
        float throwClock = -1f;
        bool released, pinned;
        bool wantsThrow;

        public int Frags { get; private set; }
        public int Flashes { get; private set; }
        public int Smokes { get; private set; }
        public bool Busy { get; private set; }

        public void Refill(int frags, int flashes, int smokes = 0)
        {
            Smokes = smokes;
            Frags = frags;
            Flashes = flashes;
        }

        public void Prepare(GrenadeKind which)
        {
            if (Busy || motion.Inspecting || Left(which) == 0) return;
            kind = which;
            Busy = true;
            raise = 0f;
            throwClock = -1f;
            released = wantsThrow = false;
            pinned = true;
            Show(true);
            ShowModel(which);
            ShowPins(true);
        }

        public int Left(GrenadeKind which) => which switch { GrenadeKind.Splitter => Frags, GrenadeKind.Blend => Flashes, _ => Smokes };

        GameObject Model(GrenadeKind which) => which switch { GrenadeKind.Splitter => fragModel, GrenadeKind.Blend => flashModel, _ => smokeModel };

        /// <summary>Wirft, sobald ausgeholt ist.</summary>
        public void Throw(GrenadeKind which)
        {
            if (Busy && which == kind) wantsThrow = true;
        }

        /// <summary>Bricht ab, solange die Granate noch in der Hand ist.</summary>
        public void Cancel()
        {
            if (!Busy) return;
            Busy = false;
            Show(false);
        }

        /// <summary>Zeigt im Menü, was in der Auswahl steckt.</summary>
        public void Display(GrenadeKit kit)
        {
            var kinds = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                bool part = Gear.Count(kit, (GrenadeKind)i) > 0;
                Model((GrenadeKind)i).SetActive(part);
                if (part) kinds.Add(Model((GrenadeKind)i));
            }
            ShowPins(true);
            for (int i = 0; i < kinds.Count; i++) kinds[i].transform.localPosition = Vector3.forward * (0.055f * (kinds.Count - 1 - 2 * i));
        }

        void ShowPins(bool inside)
        {
            foreach (var pin in pins) pin.SetActive(inside);
            pulled.SetActive(!inside);
        }

        void ShowModel(GrenadeKind which)
        {
            for (int i = 0; i < 3; i++)
            {
                Model((GrenadeKind)i).transform.localPosition = Vector3.zero;
                Model((GrenadeKind)i).SetActive((GrenadeKind)i == which);
            }
        }

        void Update()
        {
            if (!Busy) return;
            raise = Mathf.MoveTowards(raise, 1f, Game.I.clock.PlayerDelta / RaiseTime);
            if (pinned && raise >= PullAt)
            {
                pinned = false;
                ShowPins(false);
                Game.I.sound.Play(Game.I.sounds.grenadePin, Game.I.feel.volumeMechanics, 0.04f);
            }
            if (throwClock < 0f)
            {
                if (!wantsThrow || raise < 1f) return;
                throwClock = 0f;
                Game.I.sound.Play(Game.I.sounds.whoosh, Game.I.feel.volumeMechanics * 0.6f, 0.1f);
            }

            throwClock += Game.I.clock.PlayerDelta;
            if (!released && throwClock >= ReleaseAt) Release();
            if (throwClock < ThrowTime) return;
            Busy = false;
            Show(false);
        }

        const float Lift = 2.2f, HoleReach = 9f;

        void Release()
        {
            released = true;
            if (Game.I.mission != null) Game.I.mission.SetOut();
            Game.I.sound.Play(Game.I.sounds.grenadeSpoon, Game.I.feel.volumeMechanics * 0.6f, 0.05f);
            if (kind == GrenadeKind.Splitter) Frags--;
            else if (kind == GrenadeKind.Blend) Flashes--;
            else Smokes--;
            Model(kind).SetActive(false);

            // Nicht in oder hinter einer nahen Wand starten.
            var direction = eye.forward;
            float reach = Physics.SphereCast(eye.position, 0.06f, direction, out var hit, 0.5f, Layers.ShotMask, QueryTriggerInteraction.Ignore) ? hit.distance : 0.5f;
            Grenade.Clearance(eye.position, direction, HoleReach, out float hole);
            if (hole > 0f && hole < 0.55f) reach = Mathf.Min(0.5f, Grenade.Clearance(eye.position, direction, 0.5f, out _));
            // Wer auf ein Loch zielt, trifft es: Der Bogen führt dann genau hindurch statt darüber an die Wand.
            float speed = Game.I.feel.throwSpeed, lift = hole > 0f ? Mathf.Min(Lift, 0.5f * -Physics.gravity.y * Mathf.Max(0f, hole - reach) / speed) : Lift;
            var grenade = Instantiate(kind == GrenadeKind.Splitter ? fragPrefab : kind == GrenadeKind.Blend ? flashPrefab : smokePrefab, eye.position + direction * reach, eye.rotation);
            grenade.Launch(direction * speed + Vector3.up * lift + motion.motor.Velocity * (hole > 0f ? 0.2f : 0.6f));
        }

        void LateUpdate()
        {
            bool thrown = throwClock >= 0f;
            var shift = thrown ? ThrowShift.At(throwClock) : RaiseShift.At(raise);
            var turn = thrown ? ThrowTurn.At(throwClock) : RaiseTurn.At(raise);
            right.Open = released ? 1f - 0.6f * Curve.Step(0.16f, 0.3f, throwClock) : 0f;
            left.transform.SetLocalPositionAndRotation(PullShift.At(raise), PullTurn);
            left.Open = 1f - Curve.Step(0.25f, 0.38f, raise);
            float drop = motion.Drop;
            motion.Drop = 0f; // die Hand mit der Granate bleibt oben, nur die Waffe ist weggesteckt
            motion.Place(this, raisedPosition + shift + motion.Bob, Quaternion.Euler(turn + motion.Sway));
            motion.Drop = drop;
        }
    }
}
