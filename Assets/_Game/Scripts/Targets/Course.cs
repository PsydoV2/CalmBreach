using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Parcours auf dem Schießstand: Nach drei Sekunden läuft die Uhr, bis alle Puppen liegen. Jeder Schuss daneben kostet eine Sekunde.
    /// Die Uhr misst echte Zeit, der Fokus hilft also beim Treffen, aber nicht bei der Zeit.
    /// </summary>
    public sealed class Course : Usable
    {
        const float HoldTime = 0.5f, Lead = 3f, PerMiss = 1f, Longest = 240f;
        public const float Swift = 40f;

        public TargetGroup[] groups;
        [Tooltip("Leuchtet, solange der Parcours läuft")] public Renderer lamp;
        public Material on, off;

        float held, lastTouch = -10f, clock;
        bool wait;
        int beeped;

        public static Course Current { get; private set; }
        public bool Running => Current == this;
        public int Misses { get; private set; }
        /// <summary>Sekunden mit Zuschlägen, vor dem Start negativ.</summary>
        public float Seconds => clock + Mathf.Max(0f, Misses * PerMiss);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => Current = null;

        public override bool Ready => !wait;
        public override string UseHint => Running ? "Halten: Parcours abbrechen" : "Halten: Parcours starten";
        public override Vector3 UsePoint => lamp.bounds.center;
        public override float Progress => held / HoldTime;

        public override void Use(float seconds)
        {
            lastTouch = Time.unscaledTime;
            if (wait) return;
            held += seconds;
            if (held < HoldTime) return;
            held = 0f;
            wait = true; // erst loslassen, sonst bricht dieselbe Taste gleich wieder ab
            if (Running) Stop("Parcours abgebrochen.");
            else Begin();
        }

        public void Begin()
        {
            Current = this;
            clock = -Lead;
            Misses = beeped = 0;
            foreach (var group in groups) group.ResetAll();
            TargetGroup.Held = true;
            lamp.sharedMaterial = on;
        }

        public void CountShot(HitResult result)
        {
            if (clock > 0f && result == HitResult.None) Misses++;
        }

        void Stop(string told)
        {
            Current = null;
            TargetGroup.Held = false;
            lamp.sharedMaterial = off;
            foreach (var group in groups) group.ResetAll();
            Game.I.hud.Tell(told, 5f);
        }

        void Update()
        {
            if (Time.unscaledTime > lastTouch + 0.15f)
            {
                held = 0f;
                wait = false;
            }
            if (!Running || Game.I.hud.MenuOpen) return;
            var game = Game.I;
            clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (clock < 0f)
            {
                int count = Mathf.CeilToInt(-clock);
                if (count != beeped) game.sound.Play(game.sounds.uiTab, game.feel.volumeFeedback, 0f);
                beeped = count;
                // Wer vor dem Start schießt, trifft nichts, was zählt.
                foreach (var group in groups) if (group.AliveCount < group.members.Length) group.ResetAll();
                game.hud.ShowClock(count.ToString());
                return;
            }
            if (beeped > 0)
            {
                beeped = 0;
                game.sound.Play(game.sounds.uiConfirm, game.feel.volumeFeedback, 0f);
            }
            game.hud.ShowClock(Misses > 0 ? $"{Write(clock)}  +{Misses}" : Write(clock));
            if (groups.All(g => g.AliveCount == 0))
            {
                float time = Seconds;
                bool best = Tally.NoteCourse(time);
                if (time < Swift) Feats.Grant("COURSE");
                Stop(best ? $"Parcours in {Write(time)}. Neue Bestzeit." : $"Parcours in {Write(time)}. Bestzeit {Write(Tally.File.Load().course)}.");
            }
            else if (clock > Longest) Stop("Parcours abgebrochen.");
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (!Running) return;
            Current = null;
            TargetGroup.Held = false;
        }

        /// <summary>31,4 s wird zu 0:31,4.</summary>
        public static string Write(float seconds)
        {
            int tenths = Mathf.FloorToInt(seconds * 10f);
            return $"{tenths / 600}:{tenths / 10 % 60:00},{tenths % 10}";
        }
    }
}
