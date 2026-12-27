using UnityEngine;
using UnityEngine.Rendering;

namespace CalmBreach
{
    /// <summary>Wie viel Licht in der Luft hängen bleibt. Die Dichte setzt Sky nach Wetter und Tageszeit, die Schritte setzt Screenwork nach Qualität.</summary>
    [VolumeComponentMenu("CalmBreach/Lichtnebel")]
    public sealed class LightHaze : VolumeComponent
    {
        [Tooltip("Anteil je Meter, 0 = klare Luft")] public MinFloatParameter density = new MinFloatParameter(0f, 0f);
        [Tooltip("So weit reicht die Rechnung, in Metern")] public MinFloatParameter reach = new MinFloatParameter(40f, 1f);
        [Tooltip("0 = Licht streut gleichmäßig, 0,9 = fast nur zum Betrachter hin")] public ClampedFloatParameter forward = new ClampedFloatParameter(0.55f, 0f, 0.9f);
        [Tooltip("Mehr Schritte rauschen weniger, 0 = aus")] public ClampedIntParameter steps = new ClampedIntParameter(28, 0, 64);
    }
}
