using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>Platz, an dem man vor einer Gefahr sicher ist und trotzdem zurückschießen kann.</summary>
    public sealed class CoverSpot
    {
        public Vector3 Position;
        /// <summary>-1 lehnt nach links heraus, 1 nach rechts, 0 kommt nach oben hoch. Rechts und links von ihm aus, wenn er zur Gefahr schaut.</summary>
        public int Side;
        /// <summary>Kniend sieht er schon genug.</summary>
        public bool Low;
        /// <summary>Verdeckt ihn auch im Stehen.</summary>
        public bool Tall;
        public float Score;
    }

    /// <summary>
    /// Sucht rund um einen Gegner nach Deckung: Türrahmen, Wandecken, Tische, Regale, was immer gerade dort steht. Die Suche verteilt sich auf mehrere Bilder,
    /// das kostet kaum Zeit und wirkt wie ein kurzes Umsehen.
    /// </summary>
    public sealed class CoverSearch
    {
        const float Spacing = 0.55f, Reach = 6.6f;
        const int PerFrame = 45;
        const float LeanStep = 0.32f, LeanEye = 0.54f; // Schritt zur Seite, und so weit kommt der Kopf insgesamt
        public const float StepOut = LeanStep;

        static Vector3[] offsets;

        readonly Enemy owner;
        readonly List<CoverSpot> found = new List<CoverSpot>();
        readonly NavMeshPath path = new NavMeshPath();
        Vector3 center, danger, foe;
        Vector3? avoid;
        int next = -1;

        public CoverSearch(Enemy owner) => this.owner = owner;

        public bool Running => next >= 0;
        public CoverSpot Best { get; private set; }

        public void Stop() => next = -1;

        /// <summary>danger: Augen des Spielers oder die Stelle, an der er auftauchen wird. foe: wo er zuletzt war, dort läuft niemand hin. avoid: Platz, den er gerade aufgibt.</summary>
        public void Begin(Vector3 danger, Vector3 foe, Vector3? avoid = null)
        {
            if (offsets == null)
            {
                var all = new List<Vector3>();
                int steps = Mathf.CeilToInt(Reach / Spacing);
                for (int x = -steps; x <= steps; x++)
                    for (int z = -steps; z <= steps; z++)
                        if (new Vector2(x, z).magnitude * Spacing <= Reach) all.Add(new Vector3(x, 0f, z) * Spacing);
                offsets = all.ToArray();
            }
            this.danger = danger;
            this.foe = foe;
            this.avoid = avoid;
            center = owner.transform.position;
            found.Clear();
            Best = null;
            next = 0;
        }

        /// <summary>Gibt true zurück, sobald die Suche fertig ist. Best ist dann der beste Platz oder null.</summary>
        public bool Step()
        {
            if (!Running) return true;
            for (int i = 0; i < PerFrame && next < offsets.Length; i++, next++)
            {
                var spot = Rate(center + offsets[next]);
                if (spot != null) found.Add(spot);
            }
            if (next < offsets.Length) return false;
            next = -1;
            found.Sort((a, b) => b.Score.CompareTo(a.Score));
            for (int i = 0; i < found.Count && i < 7; i++)
            {
                if (!owner.agent.isOnNavMesh || !owner.agent.CalculatePath(found[i].Position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0f;
                var corners = path.corners;
                bool past = false;
                for (int c = 1; c < corners.Length; c++)
                {
                    length += Vector3.Distance(corners[c - 1], corners[c]);
                    int steps = Mathf.CeilToInt(Vector3.Distance(corners[c - 1], corners[c]) / 0.8f);
                    for (int s = 1; s <= steps; s++) past |= TooClose(Vector3.Lerp(corners[c - 1], corners[c], (float)s / steps));
                }
                if (past || length > Vector3.Distance(center, found[i].Position) * 1.8f + 1.5f) continue;
                Best = found[i];
                break;
            }
            return true;
        }

        CoverSpot Rate(Vector3 wish)
        {
            if (!NavMesh.SamplePosition(wish, out var hit, 0.2f, owner.agent.areaMask)) return null;
            var at = hit.position;
            var way = Vector3.ProjectOnPlane(danger - at, Vector3.up);
            float range = way.magnitude;
            if (range < 2.2f || TooClose(at)) return null;
            // Geduckt muss er ganz verschwinden.
            if (Seen(at, 1.02f) || Seen(at, 0.5f)) return null;

            var right = Vector3.Cross(Vector3.up, way / range);
            var spot = new CoverSpot { Position = at };
            float score;
            if (!Seen(at, 1.66f))
            {
                // Höher als er selbst: Es geht nur seitlich.
                float side = Random.value < 0.5f ? 1f : -1f;
                if (!Leans(at, right * side) && !Leans(at, right * (side = -side))) return null;
                spot.Side = (int)side;
                spot.Tall = true;
                spot.Low = !Seen(at, 1.28f) && Random.value < 0.4f && !Blocked(at + right * (side * LeanEye), 1.28f);
                score = 0.6f;
            }
            else
            {
                spot.Low = Seen(at, 1.3f);
                score = spot.Low ? 0.45f : 0.3f;
            }

            // Wer auch vor einem Schritt zur Seite noch sicher ist, muss nicht gleich wieder weg.
            foreach (int side in new[] { -1, 1 })
                if (Sight.Open(at + Vector3.up * 0.95f, danger + right * (side * 0.8f))) score -= 0.25f;
            float distance = Vector3.Distance(at, center);
            score -= 0.13f * distance + 0.22f * Mathf.Max(0f, 4.5f - range) + 0.05f * Mathf.Max(0f, range - 14f);
            // Nicht dem Spieler entgegen
            if (distance > 1f) score -= 0.35f * Mathf.Max(0f, Vector3.Dot((at - center) / distance, way / range));
            if (avoid.HasValue) score -= 0.9f * Mathf.InverseLerp(2.5f, 0.8f, Vector3.Distance(at, avoid.Value));
            float friend = Game.I.mission.Crowd(at, owner);
            if (friend < 1.1f) return null;
            score -= 0.5f * Mathf.InverseLerp(3f, 1.1f, friend);
            foreach (var grenade in Grenade.Live)
                if (Vector3.Distance(grenade.transform.position, at) < 5f) return null;
            spot.Score = score + Random.value * 0.25f;
            return spot;
        }

        /// <summary>Näher als vier Meter an den Spieler geht er nicht heran, es sei denn, er kommt von noch näher.</summary>
        bool TooClose(Vector3 at)
        {
            if (Mathf.Abs(foe.y - 1.2f - at.y) > 1.6f) return false;
            var way = Vector3.ProjectOnPlane(foe - at, Vector3.up);
            return way.magnitude < Mathf.Min(4f, Vector3.ProjectOnPlane(foe - center, Vector3.up).magnitude - 0.2f);
        }

        bool Seen(Vector3 at, float height) => Sight.Open(at + Vector3.up * height, danger);
        bool Blocked(Vector3 at, float height) => !Seen(at, height);

        bool Leans(Vector3 at, Vector3 side) =>
            !NavMesh.Raycast(at, at + side * LeanStep, out _, owner.agent.areaMask) && Seen(at + side * LeanEye, 1.6f);
    }
}
