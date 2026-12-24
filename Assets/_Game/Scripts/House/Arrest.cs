using UnityEngine;

namespace CalmBreach
{
    /// <summary>Wer aufgegeben hat, lässt sich mit Kabelbindern festnehmen: F halten.</summary>
    public sealed class Arrest : Usable
    {
        public const float TieTime = 1.2f;

        public Enemy enemy;

        float tied;
        float lastTouch = -10f;
        bool pulled;

        public override bool Ready => enemy.Alive && enemy.Surrendered && !enemy.Arrested;
        public override string UseHint => "Halten: Festnehmen";
        public override Vector3 UsePoint => enemy.dummy.head.position + Vector3.up * 0.1f;
        public override float Progress => tied / TieTime;

        public override void Use(float seconds)
        {
            if (!Ready) return;
            lastTouch = Time.unscaledTime;
            // Schon beim Anlegen geht er auf die Knie und nimmt die Hände nach hinten.
            enemy.body.OnKnees = enemy.body.Offering = true;
            tied += seconds;
            if (!pulled && tied > TieTime * 0.6f)
            {
                pulled = true;
                Game.I.sound.Play(Game.I.sounds.zipTie, Game.I.feel.volumeMechanics, 0.03f, enemy.dummy.chest.position);
            }
            if (tied < TieTime) return;
            enemy.Arrest();
            Game.I.sound.Play(Game.I.sounds.freed, Game.I.feel.volumeFeedback * 0.7f, 0f);
        }

        void Update()
        {
            if (!Ready || Time.unscaledTime < lastTouch + 0.15f || tied <= 0f) return;
            tied = Mathf.Max(0f, tied - Time.deltaTime * 2f);
            enemy.body.Offering = pulled = false;
        }
    }
}
