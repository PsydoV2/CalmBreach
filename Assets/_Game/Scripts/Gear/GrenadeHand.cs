using UnityEngine;

namespace CalmBreach
{
    public enum GrenadeKind { Splitter, Blend }

    /// <summary>Granate in der Hand: Taste halten holt aus, loslassen wirft.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class GrenadeHand : HeldItem
    {
        const float RaiseTime = 0.22f;
        const float ThrowTime = 0.3f;
        const float ReleaseAt = 0.07f;

        public Transform eye;
        public HandMotion motion;
        public Grenade fragPrefab;
        public Grenade flashPrefab;
        public GameObject fragModel;
        public GameObject flashModel;
        public Texture2D fragIcon, flashIcon, fragHudIcon, flashHudIcon;
        public Vector3 raisedPosition = new Vector3(0.12f, -0.115f, 0.4f);

        GrenadeKind kind;
        float raise;
        float throwClock = -1f;
        bool released;
        bool wantsThrow;

        public int Frags { get; private set; }
        public int Flashes { get; private set; }
        public bool Busy { get; private set; }

        public void Refill(int frags, int flashes)
        {
            Frags = frags;
            Flashes = flashes;
        }

        public void Prepare(GrenadeKind which)
        {
            if (Busy || motion.Inspecting || (which == GrenadeKind.Splitter ? Frags : Flashes) == 0) return;
            kind = which;
            Busy = true;
            raise = 0f;
            throwClock = -1f;
            released = wantsThrow = false;
            Show(true);
            ShowModel(which);
            Game.I.sound.Play(Game.I.sounds.grenadePin, Game.I.feel.volumeMechanics, 0.04f);
        }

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
            fragModel.SetActive(kit != GrenadeKit.Blend);
            flashModel.SetActive(kit != GrenadeKit.Splitter);
            float apart = kit == GrenadeKit.Gemischt ? 0.055f : 0f;
            fragModel.transform.localPosition = Vector3.forward * apart;
            flashModel.transform.localPosition = Vector3.back * apart;
        }

        void ShowModel(GrenadeKind which)
        {
            fragModel.transform.localPosition = flashModel.transform.localPosition = Vector3.zero;
            fragModel.SetActive(which == GrenadeKind.Splitter);
            flashModel.SetActive(which == GrenadeKind.Blend);
        }

        void Update()
        {
            if (!Busy) return;
            raise = Mathf.MoveTowards(raise, 1f, Game.I.clock.PlayerDelta / RaiseTime);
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

        void Release()
        {
            released = true;
            Game.I.sound.Play(Game.I.sounds.grenadeSpoon, Game.I.feel.volumeMechanics * 0.6f, 0.05f);
            if (kind == GrenadeKind.Splitter) Frags--;
            else Flashes--;
            fragModel.SetActive(false);
            flashModel.SetActive(false);

            // Nicht in oder hinter einer nahen Wand starten.
            var direction = eye.forward;
            float reach = Physics.SphereCast(eye.position, 0.06f, direction, out var hit, 0.5f, Layers.ShotMask, QueryTriggerInteraction.Ignore) ? hit.distance : 0.5f;
            var grenade = Instantiate(kind == GrenadeKind.Splitter ? fragPrefab : flashPrefab, eye.position + direction * reach, eye.rotation);
            grenade.Launch(direction * Game.I.feel.throwSpeed + Vector3.up * 2.2f + motion.motor.Velocity * 0.6f);
        }

        void LateUpdate()
        {
            float up = Mathf.SmoothStep(0f, 1f, raise);
            float swing = throwClock < 0f ? 0f : Mathf.SmoothStep(0f, 1f, throwClock / ReleaseAt);
            float gone = throwClock < 0f ? 0f : Mathf.SmoothStep(0f, 1f, (throwClock - ReleaseAt) / (ThrowTime - ReleaseAt));
            var position = raisedPosition + new Vector3(0f, -0.3f, 0f) * (1f - up) + new Vector3(-0.08f, 0.04f, 0.2f) * swing + new Vector3(-0.05f, -0.5f, 0f) * gone;
            float drop = motion.Drop;
            motion.Drop = 0f; // die Hand mit der Granate bleibt oben, nur die Waffe ist weggesteckt
            motion.Place(this, position + motion.Bob, Quaternion.Euler(new Vector3(-24f * up + 60f * swing, 0f, 0f) + motion.Sway));
            motion.Drop = drop;
        }
    }
}
