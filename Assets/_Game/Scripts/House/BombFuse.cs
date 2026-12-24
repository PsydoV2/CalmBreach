using UnityEngine;

namespace CalmBreach
{
    /// <summary>Zündkasten der Bombe. F halten trennt die drei Drähte nacheinander, Loslassen behält den Stand.</summary>
    public sealed class BombFuse : Usable
    {
        public Bomb bomb;

        public override bool Ready => !bomb.Done && !bomb.Expired;
        public override string UseHint => bomb.Defused > 0f ? $"Halten: Draht {bomb.Cut + 1} von {bomb.wires.Length}" : "Halten: Bombe entschärfen";
        public override Vector3 UsePoint => transform.position + Vector3.up * 0.18f;
        public override float Progress => bomb.Defused;

        public override void Use(float seconds) => bomb.Defuse(seconds);
    }
}
