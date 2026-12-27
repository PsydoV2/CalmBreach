using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Geworfene oder verschossene Granate. Splitter reißt Wände auf und wirft um, Blend macht handlungsunfähig, Rauch nimmt die Sicht,
    /// Tränengas den Atem. Geschosse aus dem Werfer fliegen im Bogen, durchschlagen Glas und zünden beim Aufschlag, aber erst nach ein
    /// paar Metern. Davor prallen sie ab.
    /// </summary>
    public sealed class Grenade : MonoBehaviour
    {
        const int SolidMask = Layers.ShotMask & ~(1 << Layers.Target);

        public GrenadeKind kind;
        public Rigidbody body;
        [Min(0.1f)] public float fuse = 2.2f;
        [Min(0.5f)] public float radius = 5.5f;
        [Min(0f)] public float damage = 190f;
        [Tooltip("So weit reißt die Explosion Trockenbau und Türen auf")] [Min(0f)] public float breachRadius = 1.9f;
        [Min(0f)] public float stunTime = 4f;
        [Tooltip("Rauch und Tränengas")] public SmokeCloud cloud;
        [Tooltip("Geschoss aus dem Werfer: So weit muss es fliegen, bis es scharf ist. 0 = geworfen")] [Min(0f)] public float armed;
        [Tooltip("Aus, solange ein Geschoss fliegt")] public Collider shape;
        /// <summary>Von einem Gegner geworfen: verletzt nur den Spieler.</summary>
        [System.NonSerialized] public bool hostile;
        /// <summary>Sprengfalle: verletzt jeden, auch den Spieler.</summary>
        [System.NonSerialized] public bool everyone;

        const float HostileReach = 5f, HostileHits = 6.5f; // so viele Treffer eines Gegners richtet sie aus nächster Nähe an

        static readonly List<Grenade> thrown = new List<Grenade>();
        /// <summary>Feindliche Granaten, die gleich hochgehen.</summary>
        public static IReadOnlyList<Grenade> Hostile => thrown;

        static readonly List<Grenade> live = new List<Grenade>();
        /// <summary>Eigene Splitter- und Blendgranaten, vor denen Gegner davonlaufen.</summary>
        public static IReadOnlyList<Grenade> Live => live;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            thrown.Clear();
            live.Clear();
        }

        void OnDisable()
        {
            thrown.Remove(this);
            live.Remove(this);
        }

        float explodeAt = float.PositiveInfinity;
        float nextSound;
        bool noticed;
        bool flying;
        Vector3 flight;
        float flown;

        bool Clouds => kind == GrenadeKind.Rauch || kind == GrenadeKind.Gas;
        /// <summary>Unterwegs aus dem Werfer.</summary>
        public bool Flying => flying;

        public void Launch(Vector3 velocity)
        {
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 14f;
            explodeAt = Time.time + fuse;
            if (hostile) thrown.Add(this);
            else if (!Clouds) live.Add(this);
        }

        // --- Durch Löcher ------------------------------------------------------------

        /// <summary>So groß muss ein Loch mindestens sein, etwas knapper als die Granate selbst.</summary>
        const float BallRadius = 0.034f, Slim = 0.028f;
        static readonly Collider[] near = new Collider[16];

        /// <summary>Durchlöcherte Wände und Türen sind für die Physik ganz. Passt die Granate durch das Loch, zählt die Wand für sie nicht.</summary>
        void FixedUpdate()
        {
            if (flying || body.isKinematic) return;
            Vector3 at = body.position, way = body.linearVelocity;
            int count = Physics.OverlapCapsuleNonAlloc(at, at + way * (Time.fixedDeltaTime * 1.5f), BallRadius + 0.03f, near, SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (near[i].TryGetComponent<PerforatedPanel>(out var panel)) Physics.IgnoreCollision(shape, near[i], panel.Fits(at, way, Slim));
        }

        /// <summary>So weit ist der Weg für eine Granate frei. Löcher in Wänden halten sie nicht auf, hole ist die Entfernung zum ersten davon, sonst 0.</summary>
        public static float Clearance(Vector3 from, Vector3 way, float most, out float hole)
        {
            hole = 0f;
            float gone = 0f;
            for (int guard = 0; guard < 6 && gone < most; guard++)
            {
                var at = from + way * gone;
                // Der Strahl findet das Loch in der Mitte, die Kugel stößt schon am Rand der Wand an.
                if (!Physics.Raycast(at, way, out var hit, most - gone, Layers.ShotMask, QueryTriggerInteraction.Ignore)) return most;
                if (!hit.collider.TryGetComponent<PerforatedPanel>(out var panel) || !panel.Fits(hit.point, way, Slim)) return gone + hit.distance;
                if (hole <= 0f) hole = gone + hit.distance;
                gone += hit.distance + 0.03f;
            }
            return most;
        }

        // --- Geschoss aus dem Werfer -------------------------------------------------

        const float ShellRadius = 0.02f, DudFuse = 1.3f;

        public void Shoot(Vector3 velocity)
        {
            flying = true;
            flight = velocity;
            shape.enabled = false;
            body.isKinematic = true;
        }

        void Fly()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            flight += Physics.gravity * dt;
            var way = flight.normalized;
            var at = transform.position;
            float left = flight.magnitude * dt;
            for (int guard = 0; guard < 8; guard++)
            {
                if (!Physics.SphereCast(at, ShellRadius, way, out var hit, left, Layers.ShotMask, QueryTriggerInteraction.Ignore))
                {
                    at += way * left;
                    flown += left;
                    break;
                }
                float skip;
                if (hit.collider.GetComponentInParent<Breakable>() is Breakable pane && pane.glass)
                {
                    pane.TakeHit(new HitInfo { Point = hit.point, Normal = hit.normal, Direction = way, Damage = damage });
                    skip = hit.distance + 0.05f;
                }
                else if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point)) skip = hit.distance + 0.22f;
                else
                {
                    flown += hit.distance;
                    transform.position = at + way * Mathf.Max(0f, hit.distance - 0.03f);
                    Strike(hit, way);
                    return;
                }
                at += way * skip;
                flown += skip;
                left -= skip;
                if (left <= 0f) break;
            }
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, flown * 90f));
            if (flown > 150f) Destroy(gameObject);
        }

        void Strike(RaycastHit hit, Vector3 way)
        {
            flying = false;
            shape.enabled = true;
            body.isKinematic = false;
            body.linearVelocity = Vector3.Reflect(flight, hit.normal) * 0.16f;
            body.angularVelocity = Random.insideUnitSphere * 14f;
            if (flown >= armed)
            {
                Burst();
                return;
            }
            // Noch nicht scharf: Es prallt ab und geht erst nach einem Moment hoch. Wen es trifft, den haut es um.
            hit.collider.GetComponentInParent<TargetDummy>()?.Knock(way, 1.4f);
            Game.I.sound.Play(Game.I.sounds.grenadeBounce, Game.I.feel.volumeMechanics, 0.08f, transform.position);
            explodeAt = Time.time + DudFuse;
            if (!Clouds) live.Add(this);
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < 0.8f || Time.time < nextSound) return;
            nextSound = Time.time + 0.08f;
            if (!noticed && !hostile && !Clouds && Game.I.mission != null) Game.I.mission.Warn(transform.position);
            noticed = true;
            Game.I.sound.Play(Game.I.sounds.grenadeBounce, Game.I.feel.volumeMechanics * Mathf.Clamp01(speed / 7f), 0.08f, transform.position);
        }

        void Update()
        {
            if (flying)
            {
                Fly();
                return;
            }
            if (Time.time >= explodeAt) Burst();
        }

        /// <summary>Sofort hochgehen lassen.</summary>
        public void Detonate() => Burst();

        void Burst()
        {
            explodeAt = float.PositiveInfinity;
            if (Clouds)
            {
                Smoke();
                return;
            }
            if (kind == GrenadeKind.Splitter) ExplodeFrag();
            else ExplodeFlash();
            Destroy(gameObject);
        }

        /// <summary>Die Dose bleibt liegen und qualmt.</summary>
        void Smoke()
        {
            var game = Game.I;
            var center = transform.position + Vector3.up * 0.3f;
            game.sound.Play(game.sounds.smokePop, game.feel.volumeShot * 0.7f, 0.04f, center);
            game.sound.Play(game.sounds.smokeHiss, game.feel.volumeMechanics * 0.9f, 0.03f, center);
            game.fx.Dust(center, Vector3.up, 10);
            Instantiate(cloud, center, Quaternion.identity).Begin(transform);
            game.Noise(center, 14f);
            enabled = false;
        }

        void ExplodeFrag()
        {
            var game = Game.I;
            var center = transform.position + Vector3.up * 0.12f;
            Physics.SyncTransforms();

            // Zuerst die Ziele: Eine Wand schützt noch, bevor sie aufreißt.
            var best = HitResult.None;
            if (hostile || everyone) HurtPlayer(center);
            if (!hostile) foreach (var (dummy, exposure) in DummiesInReach(center))
            {
                var chest = dummy.chestBone;
                var point = chest.body.worldCenterOfMass;
                var away = (point - center).normalized;
                float near = 1f - Mathf.Clamp01(Vector3.Distance(point, center) / radius);
                var result = dummy.TakeHit(new HitInfo
                {
                    Point = point - away * 0.14f, Normal = -away, Direction = (away + Vector3.up * 0.45f).normalized,
                    Damage = damage * Mathf.Sqrt(near) * exposure, ImpactFactor = Mathf.Lerp(0.6f, 1.7f, near), Blast = true
                }, chest);
                if (result > best) best = result;
            }

            foreach (var shape in Physics.OverlapSphere(center, radius, SolidMask, QueryTriggerInteraction.Ignore))
            {
                var closest = shape.ClosestPoint(center);
                float distance = Vector3.Distance(center, closest);
                var away = distance > 0.01f ? (closest - center) / distance : Vector3.up;
                if (shape.GetComponentInParent<Breakable>() is Breakable deco && distance < radius * 0.7f)
                {
                    deco.TakeHit(new HitInfo { Point = closest, Direction = away, Damage = damage });
                    continue;
                }
                if (distance > breachRadius || !shape.TryGetComponent<PerforatedPanel>(out var panel)) continue;

                var through = panel.transform.forward * Mathf.Sign(Vector3.Dot(panel.transform.forward, away));
                float hole = Mathf.Lerp(0.55f, 0.1f, distance / breachRadius);
                if (panel.Punch(closest, through, hole, out var exit)) game.fx.PanelPunch(panel, closest, exit, through);
                game.fx.Shards(closest, through, panel.SurfaceColor, 24);
                shape.GetComponentInParent<Door>()?.Breach(through);
            }

            Smashable.Blast(center, radius * 0.85f, damage * 4.5f);

            game.Noise(center, 40f);
            game.fx.Explosion(center);
            game.sound.Blast(game.sounds.explosion, game.sounds.explosionTail, game.feel.volumeShot, game.feel.volumeShot * game.feel.volumeTail, center);
            float close = 1f - Mathf.Clamp01(Vector3.Distance(center, game.look.cam.transform.position) / 16f);
            game.look.Shake(0.9f * close);
            if (!hostile && !everyone) game.ReportHit(best);
        }

        /// <summary>Feste Wände schützen, dünne nur halb. Der Schild hält auf, was von vorn kommt.</summary>
        void HurtPlayer(Vector3 center)
        {
            var mission = Game.I.mission;
            if (mission == null || mission.Quiet) return;
            var chest = mission.Eye + Vector3.down * 0.35f;
            float distance = Vector3.Distance(center, chest);
            if (distance > HostileReach) return;
            float exposure = 1f;
            if (Blocked(center, chest) && Blocked(center, mission.Eye))
            {
                Physics.Linecast(center, chest, out var wall, SolidMask, QueryTriggerInteraction.Ignore);
                if (wall.collider == null || !wall.collider.TryGetComponent<PerforatedPanel>(out _) && wall.collider.GetComponentInParent<Smashable>() == null) return;
                exposure = 0.35f;
            }
            if (mission.health.Shielded((chest - center).normalized)) exposure *= 0.2f;
            mission.health.Hit(center, mission.Damage * HostileHits * Mathf.Pow(1f - distance / HostileReach, 0.7f) * exposure * (everyone ? 0.75f : 1f));
        }

        void ExplodeFlash()
        {
            var game = Game.I;
            var center = transform.position + Vector3.up * 0.12f;
            Physics.SyncTransforms();
            foreach (var (dummy, exposure) in DummiesInReach(center)) dummy.Stun(stunTime * exposure);

            game.Noise(center, 30f);
            game.fx.FlashBurst(center);
            game.sound.Blast(game.sounds.flashbang, game.sounds.flashbangTail, game.feel.volumeShot, game.feel.volumeShot * game.feel.volumeTail, center);

            // Wer hinsieht, wird kurz geblendet.
            var eye = game.look.cam.transform;
            var toFlash = center - eye.position;
            if (toFlash.magnitude > radius * 1.6f || Blocked(center, eye.position)) return;
            float shade = game.look.arsenal.Loadout.Dazzle;
            game.sound.Muffle((1f - toFlash.magnitude / (radius * 1.6f)) * game.feel.selfFlash * shade);
            float facing = Mathf.InverseLerp(-0.1f, 0.85f, Vector3.Dot(eye.forward, toFlash.normalized));
            game.hud.Blind(facing * (1f - toFlash.magnitude / (radius * 2.2f)) * game.feel.selfFlash * shade);
        }

        /// <summary>Alle stehenden Ziele im Umkreis. Trockenbau und Türen dämpfen, Festes schützt ganz.</summary>
        List<(TargetDummy dummy, float exposure)> DummiesInReach(Vector3 center)
        {
            var seen = new HashSet<TargetDummy>();
            var result = new List<(TargetDummy, float)>();
            foreach (var shape in Physics.OverlapSphere(center, radius, 1 << Layers.Target, QueryTriggerInteraction.Ignore))
            {
                var dummy = shape.GetComponentInParent<TargetDummy>();
                if (dummy == null || !seen.Add(dummy)) continue;
                var point = dummy.chestBone.body.worldCenterOfMass;
                float exposure = 1f;
                if (Physics.Linecast(center, point, out var cover, SolidMask, QueryTriggerInteraction.Ignore))
                {
                    bool thin = cover.collider.TryGetComponent<PerforatedPanel>(out _) || cover.collider.TryGetComponent<Penetrable>(out _) || cover.collider.TryGetComponent<Breakable>(out _);
                    if (!thin && Blocked(center, dummy.head.position)) continue;
                    exposure = thin ? 0.45f : 0.7f;
                }
                result.Add((dummy, exposure));
            }
            return result;
        }

        static bool Blocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, out var hit, SolidMask, QueryTriggerInteraction.Ignore)
            && !(hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point))
            && !(hit.collider.TryGetComponent<Breakable>(out var pane) && pane.glass);
    }
}
