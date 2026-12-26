using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Verdrahtete Tür: Hinter ihr steht eine Ladung, ein Draht führt zum Türblatt. Öffnen oder Eintreten zündet sie nach einem kurzen Klicken.
    /// Vor der Tür verrät sie sich durch den Draht an der Klinke, die Türkamera zeigt die Ladung selbst. Wer dicht an die Klinke schaut, kann den
    /// Draht mit gehaltenem F durchtrennen. Gegner hängen ihn zum Durchgehen aus, ziehen die Tür hinter sich zu und spannen ihn wieder. Oder er nimmt einen anderen Weg oder zündet sie mit einem Schuss von weitem.
    /// </summary>
    public sealed class DoorTrap : Usable, IHittable
    {
        public const float CutTime = 1.5f, Delay = 0.75f;
        const float ClueRange = 1.35f, Inside = 1f;
        // Wieder scharf: Der Letzte ist hindurch, aber noch in der Nähe, und vor der Tür steht niemand.
        const float Clearance = 1.3f, StillNear = 5f, PlayerAway = 2.2f, LookEvery = 0.2f;

        public Transform device, clue;
        [Tooltip("1 m lang entlang Z")] public Transform wire;
        [Tooltip("Lose Enden, erst nach dem Durchtrennen zu sehen")] public GameObject cutEnd;
        public Collider shape;
        [Tooltip("Zustandslicht, erlischt nach dem Entschärfen")] public Renderer signal;
        public Material signalOff;
        /// <summary>Übungsladung: Sie klickt nur, und ist die Tür wieder zu, hängt auch der Draht wieder.</summary>
        public bool Practice { get; set; }

        Door door;
        float held, lastTouch = -10f, blastAt = float.PositiveInfinity;
        bool snipped, spoiled, slack;
        float lookAt;

        public Door Door => door;
        public bool Armed { get; private set; }
        public bool Disarmed { get; private set; }
        /// <summary>Ein Gegner hat den Draht gerade ausgehängt, die Tür ist so lange harmlos.</summary>
        public bool Slack => slack;
        /// <summary>Zündet gleich.</summary>
        public bool Triggered => spoiled || !float.IsPositiveInfinity(blastAt);

        static Vector3 Eye => Game.I.look.cam.transform.position;

        /// <summary>Platz der Ladung vor dieser Tür. side: 1 = in Blickrichtung der Zarge, -1 = gegenüber.</summary>
        public static Vector3 Spot(Door door, int side) => door.transform.parent.TransformPoint(new Vector3(0.12f, 0f, side * Inside));

        public void Arm(Door target, int side)
        {
            door = target;
            Armed = true;
            var frame = door.transform.parent;
            transform.SetPositionAndRotation(frame.position, frame.rotation * Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f));
            device.position = Spot(door, side);
            // Der Draht läuft um die Klinke und zur Zarge, auf der Seite, von der man kommt.
            clue.SetPositionAndRotation(frame.TransformPoint(new Vector3(0.45f, 1.05f, -side * 0.085f)), frame.rotation * Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f));
            cutEnd.SetActive(false);
            door.Moved += OnMoved;
            Tighten();
        }

        void OnDestroy()
        {
            if (door != null) door.Moved -= OnMoved;
        }

        void Tighten()
        {
            var from = device.position + Vector3.up * 0.13f;
            var line = door.lockPoint.position - from;
            wire.SetPositionAndRotation(from + line * 0.5f, Quaternion.LookRotation(line));
            wire.localScale = new Vector3(1f, 1f, line.magnitude);
        }

        // --- Benutzen --------------------------------------------------------------------

        /// <summary>Der Spieler steht auf der Seite der Ladung und kann direkt an ihr arbeiten.</summary>
        bool Behind => transform.InverseTransformPoint(Eye).z > 0f;
        public override bool Ready => Armed && !Triggered && (slack || !door.Open) && Vector3.Distance(Eye, UsePoint) < (Behind || slack ? 2f : ClueRange);
        public override string UseHint => "Halten: Draht durchtrennen";
        public override Vector3 UsePoint => Behind || slack ? device.position + Vector3.up * 0.34f : clue.position;
        public override float Facing => 0.94f;
        public override float Progress => held / CutTime;

        public override void Use(float seconds)
        {
            lastTouch = Time.unscaledTime;
            held += seconds;
            Game.I.look.arsenal.hands.Touch(UsePoint, 0.12f);
            if (held < CutTime) return;
            Disarm();
            Disarmed = true;
            var game = Game.I;
            game.sound.Play(game.sounds.bombSnip, game.feel.volumeMechanics * 1.3f, 0.03f, UsePoint, 0.5f);
            game.sound.Play(game.sounds.bombSafe, game.feel.volumeMechanics * 0.8f, 0f, device.position, 0.5f);
        }

        /// <summary>Der Draht ist ab, die Ladung bleibt harmlos liegen.</summary>
        public void Disarm()
        {
            Armed = false;
            snipped = true;
            slack = false;
            clue.gameObject.SetActive(true);
            held = 0f;
            signal.sharedMaterial = signalOff;
            wire.gameObject.SetActive(false);
            cutEnd.SetActive(true);
        }

        void OnMoved(bool friendlyToThem)
        {
            if (!Armed || Triggered || slack) return;
            if (friendlyToThem)
            {
                // Die eigenen Leute hängen den Draht vorher aus. Übungsladungen gehen dabei einfach ab.
                if (Practice) Disarm();
                else
                {
                    slack = true;
                    lookAt = Time.time + 1f;
                    wire.gameObject.SetActive(false);
                    clue.gameObject.SetActive(false);
                }
                return;
            }
            if (Practice) spoiled = true;
            else blastAt = Time.time + Delay;
            wire.gameObject.SetActive(false);
            var game = Game.I;
            game.sound.Play(game.sounds.grenadeSpoon, game.feel.volumeMechanics * 1.8f, 0.02f, device.position, 0.6f);
        }

        /// <summary>Hinter dem Letzten geht die Tür wieder zu, dann hängt auch der Draht wieder.</summary>
        void Rehang()
        {
            if (Time.time < lookAt) return;
            lookAt = Time.time + LookEvery;
            if (door.Breached)
            {
                Disarm();
                return;
            }
            var mission = Game.I.mission;
            var middle = door.transform.parent.TransformPoint(new Vector3(0f, 0f, 0f));
            float Away(Vector3 at) => Mathf.Abs(at.y - middle.y) > 2f ? float.MaxValue : Vector3.ProjectOnPlane(at - middle, Vector3.up).magnitude;
            if (Away(mission.player.transform.position) < PlayerAway) return;
            foreach (var hostage in mission.hostages) if (Away(hostage.dummy.pelvis.position) < Clearance) return;
            bool someone = false;
            foreach (var enemy in mission.enemies)
            {
                if (!enemy.isActiveAndEnabled) continue;
                float away = Away(enemy.Alive ? enemy.transform.position : enemy.dummy.pelvis.position);
                if (away < Clearance) return;
                someone |= enemy.Alive && !enemy.Surrendered && away < StillNear;
            }
            if (!someone) return;
            if (door.Open) door.Use(transform.forward, true);
            else if (Mathf.Abs(door.Angle) < 1f)
            {
                slack = false;
                wire.gameObject.SetActive(true);
                clue.gameObject.SetActive(true);
                Tighten();
            }
        }

        public HitResult TakeHit(in HitInfo hit)
        {
            if (!Practice && (Armed || snipped)) blastAt = Mathf.Min(blastAt, Time.time + 0.02f);
            return HitResult.None;
        }

        void Update()
        {
            if (Time.unscaledTime > lastTouch + 0.15f) held = Mathf.MoveTowards(held, 0f, Time.deltaTime * 2f);
            if (slack && Armed) Rehang();
            if (spoiled && !door.Open)
            {
                spoiled = false;
                wire.gameObject.SetActive(true);
            }
            if (Time.time < blastAt) return;
            blastAt = float.PositiveInfinity;
            Armed = false;
            shape.enabled = false;
            var blast = Instantiate(Game.I.mission.player.arsenal.grenades.fragPrefab, device.position + Vector3.up * 0.15f, Quaternion.identity);
            blast.everyone = true;
            blast.radius = 4f;
            blast.Detonate();
            gameObject.SetActive(false);
        }
    }
}
