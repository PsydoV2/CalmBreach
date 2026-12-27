using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Bombe als Ziel. Sie liegt bei jedem Anlauf woanders und verrät sich durch leises Ticken in der Nähe. Entschärft wird sie am
    /// Zündkasten (BombFuse), Draht für Draht. Auf höheren Stufen läuft nach dem Betreten des Gebäudes eine großzügige Frist.
    /// Kugeln und Splitter lösen sie nicht aus.
    /// </summary>
    public sealed class Bomb : Objective
    {
        public const float DefuseTime = 3.5f;
        const float Beat = 1f;
        const float Near = 9f, Far = 17f; // so weit trägt das Ticken, im geräumten Haus weiter
        const float WhiteTime = 1.8f;

        [Tooltip("Mehr Plätze als Bomben: Jeder Anlauf wählt neu. Die Vorderseite zeigt nach +Z")] public Transform[] spots;
        [Tooltip("Große Häuser: so viele Sekunden mehr Frist")] public float more;
        public BombFuse fuse;
        [Tooltip("Rückt mit jedem Ticken weiter")] public Transform secondHand;
        [Tooltip("Zeigt die verbleibenden Minuten")] public Transform minuteHand;
        [Tooltip("Je Draht: heil")] public GameObject[] wires;
        [Tooltip("Je Draht: durchtrennt")] public GameObject[] cut;

        float nextTick, white;
        int ticks;
        string status = "";

        public override string Label => "Bombe";
        public override string Status => status;
        public override string Task => "Bombe entschärfen";
        public override int Remaining => Done ? 0 : 1;
        /// <summary>Wer danach fragt, bekommt die Restzeit immer zu sehen.</summary>
        public override string Detail => Done || Limit <= 0f ? "" : $"noch {Mathf.CeilToInt(Left) / 60}:{Mathf.CeilToInt(Left) % 60:00}";
        public override IEnumerable<Vector3> Places { get { if (!Done) yield return fuse.UsePoint; } }
        public override bool Done => Cut == wires.Length;
        public override bool Failed => white >= 1f;
        public override bool Critical => true;

        /// <summary>0 bis 1, bleibt beim Loslassen stehen.</summary>
        public float Defused { get; private set; }
        /// <summary>Durchtrennte Drähte.</summary>
        public int Cut { get; private set; }
        /// <summary>Der Spieler war im Gebäude, ab dann läuft die Frist.</summary>
        public bool Entered { get; private set; }
        public float Elapsed { get; set; }
        /// <summary>Frist in Sekunden, 0 = keine.</summary>
        public float Limit => LimitOf(Game.I.mission.Level) is var limit && limit > 0f ? limit + more : 0f;
        public float Left => Mathf.Max(0f, Limit - Elapsed);
        /// <summary>Die Frist ist um, das Bild wird weiß.</summary>
        public bool Expired => white > 0f;

        public static float LimitOf(Difficulty level) => level switch
        {
            Difficulty.Fordernd => 480f,
            Difficulty.Meisterlich => 360f,
            _ => 0f
        };

        void Awake()
        {
            if (spots.Length > 0) PlaceAt(spots[Random.Range(0, spots.Length)]);
            foreach (var wire in cut) wire.SetActive(false);
        }

        public void PlaceAt(Transform spot) => transform.SetPositionAndRotation(spot.position, spot.rotation);

        public void Defuse(float seconds)
        {
            if (Done || Expired) return;
            Defused = Mathf.Min(1f, Defused + seconds / DefuseTime);
            var game = Game.I;
            while (Cut < wires.Length && Defused >= (Cut + 1f) / wires.Length - 1e-4f)
            {
                wires[Cut].SetActive(false);
                cut[Cut].SetActive(true);
                Cut++;
                game.sound.Play(game.sounds.bombSnip, game.feel.volumeMechanics, 0.04f, fuse.UsePoint);
            }
            if (Done) game.sound.Play(game.sounds.bombSafe, game.feel.volumeFeedback, 0f);
        }

        void Update()
        {
            var mission = Game.I.mission;
            if (white > 0f && white < 1f)
            {
                white = Mathf.Min(1f, white + Time.unscaledDeltaTime / WhiteTime);
                Game.I.hud.Blind(Mathf.SmoothStep(0f, 1f, white));
            }
            if (mission.Quiet || Done || Expired) { Tell(); return; }

            Entered |= mission.sky.inside.Contains(mission.player.transform.position + Vector3.up);
            if (Entered) Elapsed += Time.deltaTime;
            if (Limit > 0f && Left <= 0f) white = 0.001f;
            Tick(mission);
            Tell();
        }

        void Tick(Mission mission)
        {
            if (Time.time < nextTick) return;
            nextTick = Time.time + Beat;
            secondHand.localRotation = Quaternion.Euler(0f, 0f, -6f * ++ticks);
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, -30f * (Limit > 0f ? Left / 60f : 10f));
            float reach = mission.EnemiesLeft == 0 ? Far : Near;
            float distance = Vector3.Distance(transform.position, mission.player.look.cam.transform.position);
            if (distance < reach) Game.I.sound.Play(Game.I.sounds.bombTick, Game.I.feel.volumeMechanics * 0.6f * (1f - Mathf.Pow(distance / reach, 3f)), 0.02f, fuse.UsePoint, 0.6f);
        }

        /// <summary>Die Restzeit steht nur da, wenn man die Bombe ansieht. In der letzten Minute kommt sie alle zehn Sekunden kurz dazu.</summary>
        void Tell()
        {
            int seconds = Mathf.CeilToInt(Left);
            bool timed = Limit > 0f && Entered && !Done && !Failed;
            if (timed && !Looked && seconds <= 60) seconds = Mathf.CeilToInt(seconds / 10f) * 10;
            status = timed && (Looked || seconds <= 60) ? $"{seconds / 60}:{seconds % 60:00}" : $"{Cut}/{wires.Length}";
        }

        bool Looked
        {
            get
            {
                var eye = Game.I.look.cam.transform;
                var way = fuse.UsePoint - eye.position;
                return way.magnitude < 4f && Vector3.Angle(eye.forward, way) < 16f && Sight.Clear(eye.position, fuse.UsePoint);
            }
        }
    }
}
