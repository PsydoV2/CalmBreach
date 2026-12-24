using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Tränengas. Wer keine Maske trägt, hustet, rennt hinaus oder hält sich die Augen zu, zielt danach schlecht und gibt leichter auf.
    /// Mit Maske macht es ihm nichts aus.
    /// </summary>
    public sealed partial class Enemy
    {
        const float Harmful = 0.12f, ChokeTime = 0.8f, AirTime = 5f;

        [Tooltip("Sichtbare Maske, leer bei Zielpersonen")] public GameObject mask;

        float fumes, coughNext;
        bool bolted;

        public bool Masked { get; private set; }
        /// <summary>Hat Gas abbekommen und ringt nach Luft.</summary>
        public bool Choking => Alive && fumes > 0.5f;

        public void PutOnMask(bool on)
        {
            Masked = on && mask != null;
            if (mask != null) mask.SetActive(Masked);
        }

        void Breathe()
        {
            Vector3 from = default;
            bool inside = !Masked && SmokeCloud.GasAt(Head, out from) > Harmful;
            fumes = Mathf.MoveTowards(fumes, inside ? 1f : 0f, Time.deltaTime / (inside ? ChokeTime : AirTime));
            if (fumes < 0.5f)
            {
                bolted = false;
                return;
            }
            if (Time.time > coughNext)
            {
                coughNext = Time.time + Random.Range(1.2f, 2.6f);
                voice.Cry(Sounds.cough);
            }
            if (!inside || Surrendered) return;
            if (!bolted)
            {
                bolted = true;
                // Die meisten wollen nur hinaus.
                if (Random.value < 0.65f) Dread(from);
            }
            if (!Fleeing && float.IsPositiveInfinity(fleeAt)) dummy.Stun(0.6f);
        }
    }
}
