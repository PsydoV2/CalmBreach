using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    public enum AttachmentSlot { Visier, Mündung, Griff, Magazin, Seite }

    /// <summary>Ein Anbauteil und seine Wirkung. 1 bedeutet keine Änderung.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Anbauteil", fileName = "Anbauteil")]
    public sealed class AttachmentData : ScriptableObject
    {
        public string displayName = "Anbauteil";
        [TextArea] public string description;
        public AttachmentSlot slot;
        [Tooltip("Leer bedeutet: kein Teil an diesem Platz")] public Texture2D icon;
        [Range(0.3f, 2f)] public float recoil = 1f;
        [Range(0.3f, 2f)] public float hipSpread = 1f;
        [Tooltip("Kleiner ist schneller")] [Range(0.3f, 2f)] public float aimTime = 1f;
        [Tooltip("Kleiner ist schneller")] [Range(0.3f, 2f)] public float reloadTime = 1f;
        [Tooltip("Sichtfeld beim Zielen, kleiner vergrößert")] [Range(0.2f, 1f)] public float zoom = 1f;
        [Tooltip("0 lässt das Magazin der Waffe")] [Min(0)] public int magazineSize;
        public bool suppressed;
    }

    /// <summary>Werte einer Waffe mit allen gewählten Anbauteilen.</summary>
    public struct WeaponStats
    {
        public float recoil, hipSpread, aimTime, reloadTime, zoom;
        public int magazineSize;
        public bool suppressed;

        public static WeaponStats From(WeaponData data, IEnumerable<AttachmentData> parts)
        {
            var stats = new WeaponStats
            {
                recoil = data.recoilFactor, hipSpread = data.hipSpread, aimTime = data.aimTimeFactor,
                reloadTime = data.reloadTime, zoom = 1f, magazineSize = data.magazineSize
            };
            foreach (var part in parts)
            {
                stats.recoil *= part.recoil;
                stats.hipSpread *= part.hipSpread;
                stats.aimTime *= part.aimTime;
                stats.reloadTime *= part.reloadTime;
                stats.zoom *= part.zoom;
                if (part.magazineSize > 0) stats.magazineSize = part.magazineSize;
                stats.suppressed |= part.suppressed;
            }
            return stats;
        }
    }

    public enum GrenadeKit { Splitter, Blend, Gemischt }
    public enum SpecialKind { Türschrotflinte, Ramme, Schild }

    /// <summary>Die Auswahl des Spielers. Anbauteile stehen mit ihrem Asset-Namen darin.</summary>
    [System.Serializable]
    public sealed class Loadout
    {
        public List<string> primaryParts = new List<string>();
        public List<string> secondaryParts = new List<string>();
        public GrenadeKit grenades = GrenadeKit.Gemischt;
        public SpecialKind special = SpecialKind.Türschrotflinte;
        public Difficulty difficulty = Difficulty.Fordernd;
        [Tooltip("Szene des zuletzt gewählten Einsatzes")] public string mission;
        public Daytime time = Daytime.Abend;
        public Weather weather = Weather.Klar;

        public int Frags => grenades == GrenadeKit.Splitter ? 3 : grenades == GrenadeKit.Blend ? 0 : 2;
        public int Flashes => grenades == GrenadeKit.Blend ? 3 : grenades == GrenadeKit.Splitter ? 0 : 1;

        /// <summary>Je Platz genau ein Teil. Unbekanntes oder Fehlendes fällt auf das erste Teil des Platzes zurück.</summary>
        public static List<AttachmentData> Resolve(WeaponData data, List<string> names) =>
            data.attachments.GroupBy(a => a.slot).Select(g => g.FirstOrDefault(a => names.Contains(a.name)) ?? g.First()).ToList();

        public static void Choose(WeaponData data, List<string> names, AttachmentData part)
        {
            names.RemoveAll(n => data.attachments.Any(a => a.slot == part.slot && a.name == n));
            names.Add(part.name);
        }
    }

    /// <summary>Merkt sich Ausrüstung, Schwierigkeit und Einsatz zwischen zwei Spielstarts.</summary>
    public static class LoadoutStore
    {
        public const string DefaultFile = "loadout.json";
        /// <summary>Tests schreiben in eine eigene Datei, damit die Auswahl des Spielers bleibt.</summary>
        public static string FileName = DefaultFile;

        static string FilePath => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public static Loadout Load()
        {
            var loadout = new Loadout();
            if (!System.IO.File.Exists(FilePath)) return loadout;
            try
            {
                JsonUtility.FromJsonOverwrite(System.IO.File.ReadAllText(FilePath), loadout);
            }
            catch (System.ArgumentException)
            {
                Debug.LogWarning("Gespeicherte Ausrüstung ist unlesbar, Standard wird benutzt: " + FilePath);
                return new Loadout();
            }
            return loadout;
        }

        public static void Save(Loadout loadout) => System.IO.File.WriteAllText(FilePath, JsonUtility.ToJson(loadout, true));

        public static void Delete() => System.IO.File.Delete(FilePath);
    }
}
