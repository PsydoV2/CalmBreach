using UnityEngine;

namespace CalmBreach
{
    /// <summary>Dunkelheit: Ohne Licht sieht er nur nah etwas. Geht der Strom aus, steht er erst blind da und schaltet dann seine Waffenlampe ein.</summary>
    public sealed partial class Enemy
    {
        const float DarkReach = 0.5f, BlindReach = 2.2f;

        float blindUntil, lampAt = float.PositiveInfinity;

        /// <summary>Die Augen haben sich noch nicht an die Dunkelheit gewöhnt.</summary>
        public bool Blinded => Time.time < blindUntil;
        /// <summary>So weit sieht er im Moment.</summary>
        public float Seeing => Blinded ? BlindReach : ViewRange * Mission.sky.Reach * Mathf.Lerp(1f, DarkReach, Mission.Gloom);

        /// <summary>Der Strom ist gerade aus- oder angegangen.</summary>
        public void Blackout(bool dark)
        {
            if (!Alive || Surrendered) return;
            if (!dark)
            {
                blindUntil = 0f;
                lampAt = float.PositiveInfinity;
                Mission.sky.Equip(this);
                return;
            }
            float slow = Mission.Challenge.Reaction;
            blindUntil = Time.time + Random.Range(2.2f, 3.6f) * slow;
            lampAt = Time.time + Random.Range(3f, 7f) * slow;
            Sees = false;
            if (Mood == Mood.Kampf)
            {
                shotsLeft = 0;
                readyAt = Mathf.Max(readyAt, blindUntil);
                return;
            }
            awareness = Mathf.Min(awareness, 0.3f);
            if (Mood != Mood.Ruhig) return;
            // Er bleibt, wo er ist, und horcht.
            Mood = Mood.Aufmerksam;
            Stop();
            heardAt = Head + transform.forward * 4f;
            listenUntil = blindUntil;
            sweepUntil = blindUntil + Random.Range(6f, 12f);
            nextSearch = sweepUntil + 60f;
            calmAt = Time.time + Random.Range(14f, 24f);
        }

        void AdjustToDark()
        {
            if (Time.time < lampAt) return;
            lampAt = float.PositiveInfinity;
            if (gun.lamp == null || gun.lamp.enabled) return;
            gun.Carry(true);
            Game.I.sound.Play(Sounds.switchClick, Game.I.feel.volumeMechanics * 0.7f, 0.05f, transform.position);
        }
    }
}
