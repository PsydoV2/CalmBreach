using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Beschriftung und Bereich eines Werts. Gilt für den Inspector und das Regler-Panel im Spiel.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class FeelAttribute : PropertyAttribute
    {
        public readonly string Label;
        public readonly float Min;
        public readonly float Max;
        public readonly string Tip;

        public FeelAttribute(string label, float min, float max, string tip = "")
        {
            Label = label;
            Min = min;
            Max = max;
            Tip = tip;
        }
    }
}
