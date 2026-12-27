using UnityEngine;

namespace CalmBreach
{
    public enum HitResult { None, Body, Head, Kill, HeadKill }

    public struct HitInfo
    {
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 Direction;
        public float Damage;
        public float ImpactFactor;
        /// <summary>Stumpfer Schlag: wirft um, blutet aber nicht.</summary>
        public bool Blunt;
        /// <summary>Druckwelle: wirft den ganzen Körper.</summary>
        public bool Blast;
    }

    /// <summary>Alles, was auf einen Schuss reagiert.</summary>
    public interface IHittable
    {
        HitResult TakeHit(in HitInfo hit);
    }

    /// <summary>Ebenen des Projekts. Angelegt werden sie in ProjectSetup.</summary>
    public static class Layers
    {
        public const int Player = 6;
        public const int Target = 7;
        public const int Debris = 8;
        /// <summary>Offene Türblätter: halten Kugeln auf, aber nicht den Spieler. Er schiebt sie beiseite (Door).</summary>
        public const int Ajar = 9;
        public const int ShotMask = ~((1 << Player) | (1 << Debris) | (1 << 2));
    }
}
