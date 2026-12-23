using UnityEngine;

namespace CalmBreach
{
    public enum SurfaceKind { Stein, Metall, Holz, Teppich, Trockenbau }

    /// <summary>Woraus etwas besteht. Bestimmt Funken, Staub und den Klang von Einschlägen, Schritten und Hülsen. Ohne Angabe gilt Stein.</summary>
    public sealed class Surface : MonoBehaviour
    {
        public SurfaceKind kind = SurfaceKind.Metall;

        public static SurfaceKind Of(Collider collider)
        {
            if (collider.TryGetComponent<Surface>(out var surface)) return surface.kind;
            if (collider.TryGetComponent<PerforatedPanel>(out var panel)) return panel.wood ? SurfaceKind.Holz : SurfaceKind.Trockenbau;
            return SurfaceKind.Stein;
        }
    }
}
