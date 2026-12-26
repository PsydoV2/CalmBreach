using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CalmBreach
{
    public enum ReloadStage { Start, MagOut, MagIn, BoltBack, BoltForward, Done, Shell }

    /// <summary>Schießen, Zielen und Nachladen. Das Aussehen übernimmt WeaponView.</summary>
    [DefaultExecutionOrder(-80)]
    public sealed partial class Weapon : HeldItem
    {
        const float FireBuffer = 0.15f;
        // Ein Ruckler verbraucht höchstens so viel vom Puffer, sonst ginge der Klick verloren.
        const float MaxBufferStep = 0.05f;
        // Zeitpunkte als Anteil der jeweiligen Phase
        public const float MagOutAt = 0.2f;
        public const float MagInAt = 0.78f;
        public const float BoltBackAt = 0.25f;
        public const float BoltForwardAt = 0.6f;
        // Patrone für Patrone: Anheben, dann je Patrone ein Takt, am Ende die Hand zurück an den Vorderschaft
        public const float ShellInAt = 0.6f;
        public const float ShellLift = 0.24f;
        public const float ShellClose = 0.2f;
        const float ShellBackAt = 0.42f, ShellForwardAt = 0.72f;
        /// <summary>Ab hier hält die Hand die Patrone.</summary>
        public const float ShellGrabAt = 0.1f;
        const float CantSpread = 0.45f;

        public WeaponData data;
        public Transform eye;
        public Transform muzzle;
        public PlayerLook look;
        public PlayerMotor motor;
        public WeaponView view;

        bool triggerHeld;
        bool aimHeld, cantHeld;
        float fireBuffer;
        float nextShot;
        float reloadClock;
        bool reloadCharges;
        float shellClock, closeClock;
        bool interrupted, holding;
        Door breached;
        ReloadStage stage = ReloadStage.Done;

        public event Action Fired;
        public event Action<ReloadStage> ReloadStageReached;

        public int Ammo { get; private set; }
        public WeaponStats Stats { get; private set; }
        public bool LightOn { get; private set; } = true;
        float aimBlend, aimSpeed, cantBlend, cantSpeed;
        public override float AimBlend => aimBlend;
        /// <summary>0 = aufrecht, 1 = um 45 Grad gekippt.</summary>
        public float CantBlend => cantBlend;
        public override float Raised => Mathf.Max(aimBlend, cantBlend);
        public override Vector3 Tip => transform.InverseTransformPoint(muzzle.position);
        /// <summary>Streuung in der aktuellen Haltung, in Grad.</summary>
        public float Spread => Mathf.Lerp(Stats.hipSpread * Mathf.Lerp(1f, CantSpread, CantBlend), data.aimSpread, AimBlend)
            + data.bloom * Stats.bloom * Game.I.feel.recoilBloom * Heat * Hold.z
            + Game.I.feel.moveSpread * motor.MoveWeight * Mathf.Lerp(1f, 0.3f, AimBlend);
        /// <summary>Der Laserpunkt ist gerade zu sehen.</summary>
        public bool LaserShown { get; set; }
        /// <summary>Zielen bleibt auch im Fokus in Echtzeit.</summary>
        static float AimDelta => Time.captureFramerate > 0 ? Time.captureDeltaTime : Mathf.Max(1e-5f, Time.unscaledDeltaTime);
        public override float Zoom => Stats.zoom;
        public override Weapon Gun => this;
        public override float SpeedFactor => data.speedFactor;
        public bool Reloading => stage != ReloadStage.Done;
        public bool ReloadCharges => reloadCharges;
        /// <summary>Sekunden seit Beginn des Nachladens.</summary>
        public float ReloadClock => reloadClock;

        /// <summary>Lädt Patrone für Patrone.</summary>
        public bool Shells => data.shellTime > 0f;
        /// <summary>Fortschritt der Patrone in der Hand, unter 0 greift die Hand erst danach.</summary>
        public float ShellPhase => shellClock / data.shellTime;
        /// <summary>Die letzte Patrone steckt, die Hand kehrt zurück.</summary>
        public bool Closing { get; private set; }
        /// <summary>Patronen, die außen am Gehäuse stecken. Beim Laden kommen sie zuerst dran.</summary>
        public int Spare { get; private set; }
        public int SpareSize => view.spare.Length;
        /// <summary>Das Rohr ist voll, jetzt wandern Patronen vom Gürtel in den Halter.</summary>
        public bool Stocking { get; private set; }
        /// <summary>Die aktuelle Patrone kommt aus dem Halter, sonst vom Gürtel.</summary>
        public bool FromHolder { get; private set; }
        /// <summary>Platz im Halter, um den es gerade geht.</summary>
        public int HolderSlot { get; private set; }
        /// <summary>0 bis 1, solange nach dem Laden repetiert wird.</summary>
        public float PumpProgress => Closing && reloadCharges ? closeClock / data.chargeTime : 0f;

        public float ReloadProgress => Shells ? ((Stocking ? Spare : Ammo) + (stage == ReloadStage.Shell || Closing ? 0f : Mathf.Clamp01(ShellPhase / ShellInAt))) / (Stocking ? SpareSize : Stats.magazineSize) : reloadClock / (Stats.reloadTime + (reloadCharges ? data.chargeTime : 0f));

        /// <summary>Baut die gewählten Teile an und übernimmt ihre Werte.</summary>
        public void Configure(List<AttachmentData> parts)
        {
            Stats = WeaponStats.From(data, parts);
            view.Mount(parts);
        }

        public void Refill()
        {
            stage = ReloadStage.Done;
            holding = false;
            Ammo = Stats.magazineSize;
            Spare = SpareSize;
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
            Closing = false;
            if (holding && FromHolder) Spare++;
            holding = false;
            aimBlend = aimSpeed = cantBlend = cantSpeed = 0f;
            fireBuffer = 0f;
            aimHeld = triggerHeld = cantHeld = false;
            Settle();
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

        public override void SetCant(bool held)
        {
            if (held != cantHeld && Ready && !Reloading)
                Game.I.sound.Play(held ? Game.I.sounds.aimIn : Game.I.sounds.aimOut, Game.I.feel.volumeMechanics * 0.5f, 0.05f, null, 0f);
            cantHeld = held;
        }

        public override void SetTrigger(bool held, bool pressed)
        {
            triggerHeld = held;
            if (!pressed) return;

            fireBuffer = FireBuffer;
            if (Reloading && Shells) interrupted = true;
            if (Ammo == 0 && !Reloading && Ready)
                Game.I.sound.Play(data.dryFire, Game.I.feel.volumeMechanics, 0.03f);
        }

        public override void Reload()
        {
            if (!Ready || Reloading) return;
            Stocking = Ammo == Stats.magazineSize;
            if (Stocking && (!Shells || Spare == SpareSize)) return;
            reloadCharges = Ammo == 0 && data.chargeTime > 0f;
            reloadClock = 0f;
            shellClock = -ShellLift;
            Closing = interrupted = holding = false;
            NextShell();
            Reach(ReloadStage.Start);
        }

        void Update()
        {
            Cool(Game.I.clock.PlayerDelta);
            // Sofort los, weich ins Ziel. Auch ein Abbruch mitten im Anlegen dreht ohne Ruck um.
            float wanted = aimHeld && Ready && !Reloading ? 1f : 0f;
            aimBlend = Mathf.SmoothDamp(aimBlend, wanted, ref aimSpeed, Mathf.Max(0.01f, Game.I.feel.aimTime * Stats.aimTime) * 0.42f, Mathf.Infinity, AimDelta);
            aimBlend = Mathf.Abs(aimBlend - wanted) < 0.002f ? wanted : Mathf.Clamp01(aimBlend);
            float tilted = cantHeld && Ready && !Reloading ? 1f : 0f;
            cantBlend = Mathf.SmoothDamp(cantBlend, tilted, ref cantSpeed, Mathf.Max(0.01f, Game.I.feel.aimTime * Stats.aimTime) * 0.55f, Mathf.Infinity, AimDelta);
            cantBlend = Mathf.Abs(cantBlend - tilted) < 0.002f ? tilted : Mathf.Clamp01(cantBlend);
            if (!Ready) return; // ein Klick beim Ziehen bleibt im Puffer

            if (Reloading)
            {
                if (Shells) UpdateShells();
                else UpdateReload();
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

            float spread = Spread;
            var offset = Random.insideUnitCircle * spread;
            var direction = eye.rotation * Quaternion.Euler(offset.y, offset.x, 0f) * Vector3.forward;

            // Bewegte Puppen verschieben ihre Trefferflächen erst im nächsten Physikschritt, hier zählt das aktuelle Bild.
            Physics.SyncTransforms();
            var best = HitResult.None;
            for (int i = 0; i < data.pellets; i++)
            {
                var scatter = Random.insideUnitCircle * Stats.pelletSpread;
                var path = Quaternion.LookRotation(direction, eye.up) * Quaternion.Euler(scatter.y, scatter.x, 0f) * Vector3.forward;
                var end = Travel(eye.position, path, ref best);
                Smashable.Shoot(eye.position, end, path, data.damage, data.impactFactor);
                if (i < 3) game.fx.Tracer(muzzle.position, end);
            }
            // Erst nach allen Schrotkugeln, sonst träfen die letzten ein Türblatt, das schon wegfliegt.
            if (breached != null) breached.Breach(direction);
            breached = null;
            game.ReportHit(best);
            game.Noise(eye.position, Stats.suppressed ? 11f : 30f);
            if (game.mission != null) game.mission.CountShot(best);
            else if (Course.Current != null) Course.Current.CountShot(best);

            Recoil();
            float weight = Mathf.Clamp(Stats.kick * data.kickFactor, 0.5f, 2f);
            Rumble.Pulse(0.1f * weight, (Stats.suppressed ? 0.16f : 0.26f) * weight, 0.07f + 0.03f * weight);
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
                if (!Skin.Find(ref hit, direction))
                {
                    // Neben dem Laub, zwischen den Kisten: Da ist nichts zu sehen, also fliegt die Kugel weiter.
                    var past = Skin.Past(hit.collider, hit.point, direction);
                    left -= Vector3.Distance(origin, past);
                    origin = past + direction * 0.01f;
                    if (left <= 0f) return past;
                    continue;
                }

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
                else if (data.maxLayers >= EnemyShield.PierceLayers && hit.collider.TryGetComponent<EnemyShield>(out var plate) && !plate.Dropped)
                {
                    // Nur das schwerste Kaliber geht durch einen Schild.
                    plate.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = direction, Damage = damage });
                    damage *= 0.7f;
                    layer++;
                    exit = hit.point + direction * 0.09f;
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

        /// <summary>Eine Patrone nach der anderen. Wer dabei abdrückt, schießt, sobald die Hand wieder am Vorderschaft ist.</summary>
        void UpdateShells()
        {
            float dt = Game.I.clock.PlayerDelta;
            reloadClock += dt;
            if (!Closing)
            {
                shellClock += dt;
                float phase = ShellPhase;
                bool pushed = stage == ReloadStage.Shell;
                if (!pushed && !holding && phase >= ShellGrabAt)
                {
                    holding = true;
                    if (FromHolder) Spare--;
                }
                if (!pushed && phase >= ShellInAt)
                {
                    holding = false;
                    if (Stocking) Spare++;
                    else Ammo++;
                    Reach(ReloadStage.Shell);
                }
                else if (pushed && phase >= 1f)
                {
                    shellClock = 0f;
                    stage = ReloadStage.Start;
                    NextShell();
                }
                // Eine Patrone, die schon in der Hand liegt, geht noch hinein.
                bool full = Stocking ? Spare == SpareSize : Ammo == Stats.magazineSize;
                if (!holding && (full || interrupted && Ammo > 0))
                {
                    Closing = true;
                    closeClock = 0f;
                }
                return;
            }

            closeClock += dt;
            if (reloadCharges)
            {
                float charge = closeClock / data.chargeTime;
                if (stage != ReloadStage.BoltBack && stage != ReloadStage.BoltForward && charge >= ShellBackAt) Reach(ReloadStage.BoltBack);
                if (stage == ReloadStage.BoltBack && charge >= ShellForwardAt) Reach(ReloadStage.BoltForward);
                if (charge < 1f) return;
            }
            else if (closeClock < ShellClose) return;
            Closing = false;
            if (interrupted) fireBuffer = FireBuffer;
            Reach(ReloadStage.Done);
        }

        void NextShell()
        {
            FromHolder = !Stocking && Spare > 0;
            HolderSlot = Stocking ? Spare : Spare - 1;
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
                case ReloadStage.Shell: Game.I.sound.Play(data.magIn, volume * 0.85f, 0.06f); break;
                case ReloadStage.BoltBack: Game.I.sound.Play(data.boltBack, volume, 0.03f); break;
                case ReloadStage.BoltForward: Game.I.sound.Play(data.boltForward, volume, 0.03f); break;
            }
            ReloadStageReached?.Invoke(reached);
        }
    }
}
