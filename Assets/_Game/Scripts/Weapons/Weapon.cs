using System;
using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    public enum ReloadStage { Start, MagOut, MagIn, BoltBack, BoltForward, Done }

    /// <summary>Schießen, Zielen und Nachladen. Das Aussehen übernimmt WeaponView.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed class Weapon : HeldItem
    {
        const float FireBuffer = 0.15f;
        // Ein Ruckler verbraucht höchstens so viel vom Puffer, sonst ginge der Klick verloren.
        const float MaxBufferStep = 0.05f;
        // Zeitpunkte als Anteil der jeweiligen Phase
        public const float MagOutAt = 0.2f;
        public const float MagInAt = 0.78f;
        public const float BoltBackAt = 0.25f;
        public const float BoltForwardAt = 0.6f;

        public WeaponData data;
        public Transform eye;
        public Transform muzzle;
        public PlayerLook look;
        public PlayerMotor motor;
        public WeaponView view;

        bool triggerHeld;
        bool aimHeld;
        float fireBuffer;
        float nextShot;
        float reloadClock;
        bool reloadCharges;
        Door breached;
        ReloadStage stage = ReloadStage.Done;

        public event Action Fired;
        public event Action<ReloadStage> ReloadStageReached;

        public int Ammo { get; private set; }
        public WeaponStats Stats { get; private set; }
        public bool LightOn { get; private set; } = true;
        float aimBlend, aimSpeed;
        public override float AimBlend => aimBlend;
        /// <summary>Zielen bleibt auch im Fokus in Echtzeit.</summary>
        static float AimDelta => Time.captureFramerate > 0 ? Time.captureDeltaTime : Mathf.Max(1e-5f, Time.unscaledDeltaTime);
        public override float Zoom => Stats.zoom;
        public override Weapon Gun => this;
        public override float SpeedFactor => data.speedFactor;
        public bool Reloading => stage != ReloadStage.Done;
        public bool ReloadCharges => reloadCharges;
        /// <summary>Sekunden seit Beginn des Nachladens.</summary>
        public float ReloadClock => reloadClock;

        public float ReloadProgress => reloadClock / (Stats.reloadTime + (reloadCharges ? data.chargeTime : 0f));

        /// <summary>Baut die gewählten Teile an und übernimmt ihre Werte.</summary>
        public void Configure(List<AttachmentData> parts)
        {
            Stats = WeaponStats.From(data, parts);
            view.Mount(parts);
        }

        public void Refill()
        {
            stage = ReloadStage.Done;
            Ammo = Stats.magazineSize;
        }

        public void ToggleLight()
        {
            LightOn = !LightOn;
            view.ApplyLight();
            Game.I.sound.Play(Game.I.sounds.switchClick, Game.I.feel.volumeMechanics * 0.5f, 0.03f);
        }

        void OnDisable()
        {
            // Beim Wegstecken bricht das Nachladen ab.
            stage = ReloadStage.Done;
            aimBlend = aimSpeed = 0f;
            fireBuffer = 0f;
            aimHeld = triggerHeld = false;
        }

        public override void SetAim(bool held)
        {
            if (held != aimHeld && Ready && !Reloading)
            {
                var sounds = Game.I.sounds;
                Game.I.sound.Play(held ? sounds.aimIn : sounds.aimOut, Game.I.feel.volumeMechanics * 0.5f, 0.05f, null, 0f);
            }
            aimHeld = held;
        }

        public override void SetTrigger(bool held, bool pressed)
        {
            triggerHeld = held;
            if (!pressed) return;

            fireBuffer = FireBuffer;
            if (Ammo == 0 && !Reloading && Ready)
                Game.I.sound.Play(data.dryFire, Game.I.feel.volumeMechanics, 0.03f);
        }

        public override void Reload()
        {
            if (!Ready || Reloading || Ammo == Stats.magazineSize) return;
            reloadCharges = Ammo == 0;
            reloadClock = 0f;
            Reach(ReloadStage.Start);
        }

        void Update()
        {
            // Sofort los, weich ins Ziel. Auch ein Abbruch mitten im Anlegen dreht ohne Ruck um.
            float wanted = aimHeld && Ready && !Reloading ? 1f : 0f;
            aimBlend = Mathf.SmoothDamp(aimBlend, wanted, ref aimSpeed, Mathf.Max(0.01f, Game.I.feel.aimTime * Stats.aimTime) * 0.42f, Mathf.Infinity, AimDelta);
            aimBlend = Mathf.Abs(aimBlend - wanted) < 0.002f ? wanted : Mathf.Clamp01(aimBlend);
            if (!Ready) return; // ein Klick beim Ziehen bleibt im Puffer

            if (Reloading)
            {
                UpdateReload();
                return;
            }

            bool buffered = fireBuffer > 0f;
            fireBuffer -= Mathf.Min(Time.unscaledDeltaTime, MaxBufferStep);
            bool wants = buffered || (data.automatic && triggerHeld);
            if (!wants || Game.I.clock.PlayerTime < nextShot) return;

            if (Ammo == 0)
            {
                Reload();
                return;
            }

            // Schließt lückenlos an den vorigen Schuss an, damit die Feuerrate nicht von der Bildrate abhängt.
            bool continuous = Game.I.clock.PlayerTime - nextShot < Game.I.clock.PlayerDelta;
            nextShot = (continuous ? nextShot : Game.I.clock.PlayerTime) + 60f / data.roundsPerMinute;
            fireBuffer = 0f;
            Fire();
        }

        void Fire()
        {
            var game = Game.I;
            var feel = game.feel;
            Ammo--;

            if (Stats.suppressed) game.sound.Shot(data.shotSuppressed, data.shotTail, feel.volumeShot * 0.45f, feel.volumeShot * feel.volumeTail * 0.12f);
            else game.sound.Shot(data.shot, data.shotTail, feel.volumeShot, feel.volumeShot * feel.volumeTail);

            float spread = Mathf.Lerp(Stats.hipSpread, data.aimSpread, AimBlend);
            var offset = UnityEngine.Random.insideUnitCircle * spread;
            var direction = eye.rotation * Quaternion.Euler(offset.y, offset.x, 0f) * Vector3.forward;

            // Bewegte Puppen verschieben ihre Trefferflächen erst im nächsten Physikschritt, hier zählt das aktuelle Bild.
            Physics.SyncTransforms();
            var best = HitResult.None;
            for (int i = 0; i < data.pellets; i++)
            {
                var scatter = UnityEngine.Random.insideUnitCircle * data.pelletSpread;
                var path = Quaternion.LookRotation(direction, eye.up) * Quaternion.Euler(scatter.y, scatter.x, 0f) * Vector3.forward;
                var end = Travel(eye.position, path, ref best);
                if (i < 3) game.fx.Tracer(muzzle.position, end);
            }
            // Erst nach allen Schrotkugeln, sonst träfen die letzten ein Türblatt, das schon wegfliegt.
            if (breached != null) breached.Breach(direction);
            breached = null;
            game.ReportHit(best);
            game.Noise(eye.position, Stats.suppressed ? 11f : 30f);
            if (game.mission != null) game.mission.CountShot(best);

            look.Kick(Stats.recoil * motor.RecoilFactor);
            Rumble.Pulse(0.1f, Stats.suppressed ? 0.16f : 0.26f, 0.09f);
            Fired?.Invoke();
        }

        /// <summary>Verfolgt die Kugel durch Wände und Türen, bis sie etwas aufhält. Gibt den Endpunkt zurück.</summary>
        Vector3 Travel(Vector3 origin, Vector3 direction, ref HitResult best)
        {
            var game = Game.I;
            var start = origin;
            float damage = data.damage;
            float left = data.range;

            for (int layer = 0, guard = 0; guard < 24; guard++)
            {
                if (!Trace(origin, direction, left, guard == 0, out var hit)) return origin + direction * left;

                Vector3 exit;
                bool canPass = layer < data.maxLayers;
                if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && (canPass || panel.IsOpen(hit.point)))
                {
                    if (data.breachRange > 0f && hit.distance + Vector3.Distance(start, origin) < data.breachRange)
                    {
                        var door = panel.GetComponentInParent<Door>();
                        if (door != null && Vector3.Distance(door.lockPoint.position, hit.point) < 0.5f) breached = door;
                    }
                    if (panel.Punch(hit.point, direction, data.holeRadius, out exit))
                    {
                        game.fx.PanelPunch(panel, hit.point, exit, direction);
                        damage *= panel.damageFactor;
                        layer++;
                    }
                }
                else if (canPass && hit.collider.TryGetComponent<Penetrable>(out var thin) && thin.TryPass(hit.collider, hit.point, direction, out var back))
                {
                    game.fx.Impact(hit, direction);
                    game.fx.Impact(back, -direction);
                    damage *= thin.damageFactor;
                    layer++;
                    exit = back.point;
                }
                else
                {
                    var target = hit.collider.GetComponentInParent<IHittable>();
                    if (target is Breakable pane && pane.glass)
                    {
                        pane.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = direction, Damage = damage });
                        left -= hit.distance;
                        origin = hit.point + direction * 0.05f;
                        continue;
                    }
                    if (target == null) game.fx.Impact(hit, direction);
                    else
                    {
                        var result = target.TakeHit(new HitInfo
                        {
                            Point = hit.point,
                            Normal = hit.normal,
                            Direction = direction,
                            Damage = damage,
                            ImpactFactor = data.impactFactor
                        });
                        if (result > best) best = result;
                    }
                    return hit.point;
                }

                left -= Vector3.Distance(origin, exit);
                origin = exit + direction * 0.01f;
                if (left <= 0f) return exit;
            }
            return origin;
        }

        /// <summary>Exakter Strahl. Trifft er kein Ziel, hilft ein schmaler Schlauch bei knappen Fehlschüssen.</summary>
        bool Trace(Vector3 origin, Vector3 direction, float range, bool assist, out RaycastHit hit)
        {
            bool direct = Physics.Raycast(origin, direction, out hit, range, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            if (direct && hit.collider.gameObject.layer == Layers.Target) return true;

            float radius = Game.I.feel.bulletAssist;
            float reach = direct ? hit.distance : range;
            if (assist && radius > 0f && Physics.SphereCast(origin, radius, direction, out var near, reach, 1 << Layers.Target, QueryTriggerInteraction.Ignore)
                && !Spared(near.collider))
            {
                bool visible = !Physics.Linecast(origin, near.point, Layers.ShotMask & ~(1 << Layers.Target), QueryTriggerInteraction.Ignore);
                if (visible)
                {
                    hit = near;
                    return true;
                }
            }
            return direct;
        }

        /// <summary>Die Trefferhilfe zieht nie auf Geiseln.</summary>
        static bool Spared(Collider shape) => shape.TryGetComponent<Hitbox>(out var part) && part.owner.friendly;

        void UpdateReload()
        {
            reloadClock += Game.I.clock.PlayerDelta;
            float main = reloadClock / Stats.reloadTime;
            float charge = data.chargeTime > 0f ? (reloadClock - Stats.reloadTime) / data.chargeTime : 1f;

            if (stage == ReloadStage.Start && main >= MagOutAt) Reach(ReloadStage.MagOut);
            if (stage == ReloadStage.MagOut && main >= MagInAt) Reach(ReloadStage.MagIn);
            if (reloadCharges)
            {
                if (stage == ReloadStage.MagIn && charge >= BoltBackAt) Reach(ReloadStage.BoltBack);
                if (stage == ReloadStage.BoltBack && charge >= BoltForwardAt) Reach(ReloadStage.BoltForward);
                if (stage == ReloadStage.BoltForward && charge >= 1f) Reach(ReloadStage.Done);
            }
            else if (stage == ReloadStage.MagIn && main >= 1f)
            {
                Reach(ReloadStage.Done);
            }
        }

        void Reach(ReloadStage reached)
        {
            stage = reached;
            float volume = Game.I.feel.volumeMechanics;
            switch (reached)
            {
                case ReloadStage.MagOut: Game.I.sound.Play(data.magOut, volume, 0.03f); break;
                case ReloadStage.MagIn:
                    Ammo = Stats.magazineSize;
                    Game.I.sound.Play(data.magIn, volume, 0.03f);
                    break;
                case ReloadStage.BoltBack: Game.I.sound.Play(data.boltBack, volume, 0.03f); break;
                case ReloadStage.BoltForward: Game.I.sound.Play(data.boltForward, volume, 0.03f); break;
            }
            ReloadStageReached?.Invoke(reached);
        }
    }
}
