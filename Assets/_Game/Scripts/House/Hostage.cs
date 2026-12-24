using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Gefesselte Geisel. Kniet, bis der Spieler sie losbindet, und steht dann auf.</summary>
    [DefaultExecutionOrder(5)]
    public sealed class Hostage : Usable
    {
        public const float UntieTime = 1.1f;
        const float RiseTime = 0.9f;

        public TargetDummy dummy;
        [Tooltip("Oberschenkel links, rechts, Unterschenkel links, rechts")] public Transform[] legs;
        public GameObject ropes;

        int[] legIndex, armIndex;
        int chestIndex, headIndex;
        float standing;
        float untied;
        float lastTouch = -10f;
        float nextRustle;

        public bool Free { get; private set; }
        public override bool Ready => !Free && dummy.Alive;
        public override string UseHint => "Halten: Geisel befreien";
        public override Vector3 UsePoint => dummy.head.position + Vector3.up * 0.1f;
        public override float Progress => untied / UntieTime;
        public event Action<Hostage> Freed;

        void Start()
        {
            legIndex = Array.ConvertAll(legs, IndexOf);
            armIndex = Array.ConvertAll(dummy.arms, IndexOf);
            chestIndex = IndexOf(dummy.chest);
            headIndex = IndexOf(dummy.head);
        }

        int IndexOf(Transform bone) => Array.FindIndex(dummy.bones, b => b.transform == bone);

        public override void Use(float seconds) => Untie(seconds);

        public void Untie(float seconds)
        {
            if (Free || !dummy.Alive) return;
            lastTouch = Time.unscaledTime;
            untied += seconds;
            if (Time.time > nextRustle)
            {
                nextRustle = Time.time + 1f;
                Game.I.sound.Play(Game.I.sounds.untie, Game.I.feel.volumeMechanics, 0.05f, dummy.chest.position);
            }
            if (untied < UntieTime) return;
            Free = true;
            ropes.SetActive(false);
            Game.I.sound.Play(Game.I.sounds.freed, Game.I.feel.volumeFeedback, 0f);
            Freed?.Invoke(this);
        }

        void Update()
        {
            if (!dummy.Alive) return;
            if (!Free && Time.unscaledTime > lastTouch + 0.15f) untied = Mathf.MoveTowards(untied, 0f, Time.deltaTime * 2f);
            standing = Mathf.MoveTowards(standing, Free ? 1f : 0f, Time.deltaTime / RiseTime);

            // Aufstehen in zwei Schritten: erst ein Fuß vor, dann hoch
            float s = Mathf.SmoothStep(0f, 1f, standing), foot = Mathf.Sin(s * Mathf.PI);
            float shiver = Free ? 0f : Mathf.Sin(Time.time * 2.1f + transform.position.x) * 1.5f;
            for (int i = 0; i < 2; i++)
            {
                float thigh = Mathf.Lerp(4f, 1f, s) + (i == 0 ? 74f * foot : 6f * foot);
                float knee = Mathf.Lerp(-93f, -3f, s) - (i == 0 ? 26f * foot : 0f);
                dummy.Pose[legIndex[i]] = Quaternion.Euler(thigh, 0f, 0f);
                dummy.Pose[legIndex[i + 2]] = Quaternion.Euler(knee, 0f, 0f);
                float inward = i == 0 ? 1f : -1f;
                dummy.Pose[armIndex[i]] = Quaternion.Euler(Mathf.Lerp(-34f, 4f, s), 0f, inward * Mathf.Lerp(4f, -5f, s));
                dummy.Pose[armIndex[i + 2]] = Quaternion.Euler(Mathf.Lerp(8f, 14f, s), 0f, inward * Mathf.Lerp(46f, 0f, s));
            }
            dummy.Pose[chestIndex] = Quaternion.Euler(Mathf.Lerp(-9f, 0f, s) - 16f * foot + shiver, 0f, 0f);
            dummy.Pose[headIndex] = Quaternion.Euler(Mathf.Lerp(-16f, 0f, s) + shiver, 0f, 0f);
            dummy.Drop = Mathf.Lerp(0.42f, 0f, s);
        }
    }
}
