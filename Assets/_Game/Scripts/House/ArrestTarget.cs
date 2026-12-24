using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ziel: diese Person lebend festnehmen. Dazu gehört das Prefab "Gegner Zielperson".</summary>
    public sealed class ArrestTarget : Objective
    {
        public Enemy person;

        public override string Label => "Zielperson";
        public override string Status => person.Arrested ? "1/1" : "0/1";
        public override string Task => "Zielperson festnehmen";
        public override int Remaining => Done || Failed ? 0 : 1;
        public override string Detail => Failed ? "verfehlt" : person.Surrendered && !person.Arrested ? "gibt auf" : "";
        public override bool Done => person.Alive && person.Arrested;
        public override bool Failed => !person.Alive;
    }
}
