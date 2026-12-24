using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ziel: diese Person lebend festnehmen. Dazu gehört das Prefab "Gegner Zielperson".</summary>
    public sealed class ArrestTarget : Objective
    {
        public Enemy person;

        public override string Label => "Zielperson";
        public override string Status => Failed ? "verfehlt" : person.Arrested ? "festgenommen" : person.Surrendered ? "gibt auf" : "offen";
        public override bool Done => person.Alive && person.Arrested;
        public override bool Failed => !person.Alive;
    }
}
