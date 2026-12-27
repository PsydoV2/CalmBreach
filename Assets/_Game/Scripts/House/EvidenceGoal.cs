using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Ziel: alle Beweise sichern. Es gibt mehr Plätze als Beweise, jeder Anlauf verteilt sie neu.</summary>
    public sealed class EvidenceGoal : Objective
    {
        public Evidence[] items;
        [Tooltip("Mehr Plätze als Beweise")] public Transform[] spots;

        public int Taken => items.Count(i => i.Taken);
        public override string Label => "Beweise";
        public override string Status => $"{Taken}/{items.Length}";
        public override string Task => "Beweise sichern";
        public override int Remaining => items.Length - Taken;
        public override string Detail => $"von {items.Length}";
        public override string Thing => "Beweis";
        public override IEnumerable<Vector3> Places => items.Where(i => !i.Taken).Select(i => i.UsePoint);
        public override bool Done => Taken == items.Length;

        void Awake() => Scatter();

        public void Scatter()
        {
            var free = new List<Transform>(spots);
            foreach (var item in items)
            {
                var spot = free[Random.Range(0, free.Count)];
                free.Remove(spot);
                item.transform.SetPositionAndRotation(spot.position, spot.rotation);
            }
        }
    }
}
