using UnityEngine;

namespace CalmBreach
{
    /// <summary>Etwas Wichtiges stand auf einem Möbel, das gerade zerbricht: Beweise und Bomben fallen auf den Boden und bleiben ganz.</summary>
    public sealed class Tumbling : MonoBehaviour
    {
        const int Solid = Layers.ShotMask & ~(1 << Layers.Target);

        float speed, floor;

        public static void Release(Bounds area)
        {
            if (Game.I.mission == null) return;
            foreach (var goal in Game.I.mission.Objectives)
            {
                if (goal is EvidenceGoal evidence)
                {
                    foreach (var item in evidence.items)
                        if (!item.Taken && area.Contains(item.transform.position + Vector3.up * 0.03f)) Let(item.transform);
                }
                else if (goal is Bomb && area.Contains(goal.transform.position + Vector3.up * 0.03f)) Let(goal.transform);
            }
        }

        static void Let(Transform thing)
        {
            if (!thing.TryGetComponent<Tumbling>(out var fall)) fall = thing.gameObject.AddComponent<Tumbling>();
            fall.enabled = true;
            fall.speed = 0f;
            fall.floor = Ground(thing);
        }

        static float Ground(Transform thing)
        {
            float best = thing.position.y;
            float nearest = 6f;
            foreach (var hit in Physics.RaycastAll(thing.position + Vector3.up * 0.1f, Vector3.down, nearest, Solid, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(thing) || hit.distance > nearest) continue;
                nearest = hit.distance;
                best = Mathf.Min(thing.position.y, hit.point.y);
            }
            return best;
        }

        void Update()
        {
            speed += 9.81f * Time.deltaTime;
            var at = transform.position;
            at.y = Mathf.Max(floor, at.y - speed * Time.deltaTime);
            transform.position = at;
            if (at.y > floor) return;
            enabled = false;
            if (speed > 0.8f) Game.I.sound.Play(Game.I.sounds.woodFall, Game.I.feel.volumeMechanics * 0.6f, 0.08f, at);
        }
    }
}
