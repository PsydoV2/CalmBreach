using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    public enum AttachmentSlot { Visier, Mündung, Griff, Magazin, Seite, Tarnung }

    /// <summary>Ein Anbauteil und seine Wirkung. 1 bedeutet keine Änderung.</summary>
    [CreateAssetMenu(menuName = "CalmBreach/Anbauteil", fileName = "Anbauteil")]
    public sealed class AttachmentData : ScriptableObject
    {
        public string displayName = "Anbauteil";
        [TextArea] public string description;
        public AttachmentSlot slot;
        [Tooltip("Leer bedeutet: kein Teil an diesem Platz")] public Texture2D icon;
        [Header("Rückstoß")]
        [Tooltip("Hochschlag")] [Range(0.3f, 2f)] public float recoil = 1f;
        [Tooltip("Seitlich")] [Range(0.3f, 2f)] public float recoilSide = 1f;
        [Tooltip("Streuung im Feuerstoß")] [Range(0.3f, 2f)] public float bloom = 1f;
        [Tooltip("Sichtbarer Stoß der Waffe")] [Range(0.3f, 2f)] public float kick = 1f;
        [Tooltip("Zusätzlich, solange die Waffe aufliegt: ganz im Liegen, halb geduckt")] [Range(0.2f, 1f)] public float rested = 1f;
        [Header("Handhabung")]
        [Range(0.3f, 2f)] public float hipSpread = 1f;
        [Tooltip("Kleiner ist schneller")] [Range(0.3f, 2f)] public float aimTime = 1f;
        [Tooltip("Kleiner ist schneller")] [Range(0.3f, 2f)] public float reloadTime = 1f;
        [Tooltip("Sichtfeld beim Zielen, kleiner vergrößert")] [Range(0.2f, 1f)] public float zoom = 1f;
        [Tooltip("0 lässt das Magazin der Waffe")] [Min(0)] public int magazineSize;
        public bool suppressed;
        [Tooltip("Streukreis der Schrotkugeln, kleiner ist enger")] [Range(0.3f, 2f)] public float pelletSpread = 1f;
        [Tooltip("Nur Tarnung: ersetzt den Lack. Leer lässt die Werksfarbe")] public Material camo;
    }

    /// <summary>Werte einer Waffe mit allen gewählten Anbauteilen.</summary>
    public struct WeaponStats
    {
        public float damage, rate, recoil, recoilSide, bloom, kick, rested, hipSpread, aimTime, reloadTime, zoom, pelletSpread;
        public int magazineSize;
        public bool suppressed;

        public static WeaponStats From(WeaponData data, IEnumerable<AttachmentData> parts)
        {
            var stats = new WeaponStats
            {
                damage = data.damage * data.pellets, rate = data.roundsPerMinute, recoil = data.recoilFactor, recoilSide = data.recoilFactor * data.recoilSideFactor, bloom = 1f, kick = 1f, rested = 1f, hipSpread = data.hipSpread, aimTime = data.aimTimeFactor,
                reloadTime = data.reloadTime, zoom = 1f, magazineSize = data.magazineSize, pelletSpread = data.pelletSpread
            };
            foreach (var part in parts)
            {
                stats.recoil *= part.recoil;
                stats.recoilSide *= part.recoilSide;
                stats.bloom *= part.bloom;
                stats.kick *= part.kick;
                stats.rested *= part.rested;
                stats.hipSpread *= part.hipSpread;
                stats.aimTime *= part.aimTime;
                stats.reloadTime *= part.reloadTime;
                stats.zoom *= part.zoom;
                stats.pelletSpread *= part.pelletSpread;
                if (part.magazineSize > 0) stats.magazineSize = part.magazineSize;
                stats.suppressed |= part.suppressed;
            }
            // Einzeln geladen dauert ein größeres Magazin von selbst länger.
            if (data.shellTime > 0f) stats.reloadTime = Weapon.ShellLift + Weapon.ShellClose + data.shellTime * stats.magazineSize;
            return stats;
        }
    }

    public enum GrenadeKit { Splitter, Blend, Gemischt, Rauch, Vielseitig }
    public enum SpecialKind { Türschrotflinte, Ramme, Schild, Sprengladung, Granatwerfer }

    public enum Vest { Leicht, Standard, Schwer }
    public enum Helmet { Nachtsicht, Visier, Gehörschutz }

    /// <summary>Anbauteile einer weiteren Waffe.</summary>
    [System.Serializable]
    public sealed class WeaponParts
    {
        public string weapon;
        public List<string> parts = new List<string>();
    }

    /// <summary>Was der Spieler mitnimmt. Waffen und Anbauteile stehen mit ihrem Asset-Namen darin.</summary>
    [System.Serializable]
    public class Gear
    {
        const string Rifle = "Sturmgewehr", Pistol = "Pistole";

        public string primary = Rifle;
        public List<string> primaryParts = new List<string>();
        public List<WeaponParts> morePrimaries = new List<WeaponParts>();
        public string secondary = Pistol;
        public List<string> secondaryParts = new List<string>();
        public GrenadeKit grenades = GrenadeKit.Gemischt;
        public SpecialKind special = SpecialKind.Türschrotflinte;
        public Vest vest = Vest.Standard;
        public Helmet helmet = Helmet.Nachtsicht;
        [Tooltip("Gasmaske in der Tasche am Bein")] public bool mask = true;

        public int Frags => Count(grenades, GrenadeKind.Splitter);
        public int Flashes => Count(grenades, GrenadeKind.Blend);
        public int Smokes => Count(grenades, GrenadeKind.Rauch);

        /// <summary>So viele Granaten einer Art stecken in einem Satz.</summary>
        public static int Count(GrenadeKit kit, GrenadeKind kind)
        {
            var (frags, flashes, smokes) = kit switch
            {
                GrenadeKit.Splitter => (8, 0, 0),
                GrenadeKit.Blend => (0, 8, 0),
                GrenadeKit.Rauch => (0, 4, 4),
                GrenadeKit.Vielseitig => (3, 3, 2),
                _ => (5, 3, 0)
            };
            return kind switch { GrenadeKind.Splitter => frags, GrenadeKind.Blend => flashes, GrenadeKind.Rauch => smokes, _ => 0 };
        }

        /// <summary>Faktor auf das Lauftempo.</summary>
        public float Speed => (vest == Vest.Leicht ? 1.07f : vest == Vest.Schwer ? 0.92f : 1f) * (mask ? 1f : 1.03f);
        /// <summary>Faktor auf erlittenen Schaden.</summary>
        public float Hurt => (vest == Vest.Leicht ? 1.2f : vest == Vest.Schwer ? 0.65f : 1f) * (helmet == Helmet.Visier ? 0.85f : 1f);
        /// <summary>Faktor auf die eigene Blendung.</summary>
        public float Dazzle => helmet == Helmet.Visier ? 0.4f : 1f;

        /// <summary>Jede Waffe merkt sich ihre eigenen Anbauteile.</summary>
        public List<string> PartsOf(WeaponData data)
        {
            if (data.name == Rifle) return primaryParts;
            if (data.name == Pistol) return secondaryParts;
            var entry = morePrimaries.Find(p => p.weapon == data.name);
            if (entry == null) morePrimaries.Add(entry = new WeaponParts { weapon = data.name });
            return entry.parts;
        }

        /// <summary>Übernimmt nur die Ausrüstung von other, alles andere bleibt.</summary>
        public void Take(Gear other) => JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(JsonUtility.FromJson<Gear>(JsonUtility.ToJson(other))), this);

        /// <summary>Je Platz genau ein Teil. Unbekanntes oder Fehlendes fällt auf das erste Teil des Platzes zurück.</summary>
        public static List<AttachmentData> Resolve(WeaponData data, List<string> names) =>
            data.attachments.GroupBy(a => a.slot).Select(g => g.FirstOrDefault(a => names.Contains(a.name)) ?? g.First()).ToList();

        public static void Choose(WeaponData data, List<string> names, AttachmentData part)
        {
            names.RemoveAll(n => data.attachments.Any(a => a.slot == part.slot && a.name == n));
            names.Add(part.name);
        }
    }

    /// <summary>Ein benannter Speicherplatz.</summary>
    [System.Serializable]
    public sealed class Preset
    {
        public string name;
        public bool used;
        public Gear gear = new Gear();
    }

    /// <summary>Ausrüstung, gewählter Einsatz und Speicherplätze.</summary>
    [System.Serializable]
    public sealed class Loadout : Gear
    {
        public const int PresetCount = 4;

        public Difficulty difficulty = Difficulty.Fordernd;
        [Tooltip("Szene des zuletzt gewählten Einsatzes")] public string mission;
        public Order order;
        [Tooltip("Name des Startplatzes, leer ist am Fahrzeug")] public string start;
        public Daytime time = Daytime.Abend;
        public Weather weather = Weather.Klar;
        public List<Preset> presets = new List<Preset>();

        public Preset PresetAt(int index)
        {
            while (presets.Count <= index) presets.Add(new Preset { name = "Platz " + (presets.Count + 1) });
            return presets[index];
        }
    }

    /// <summary>Merkt sich Ausrüstung, Schwierigkeit und Einsatz zwischen zwei Spielstarts.</summary>
    public static class LoadoutStore
    {
        public const string DefaultFile = "loadout.json";
        /// <summary>Tests schreiben in eine eigene Datei, damit die Auswahl des Spielers bleibt.</summary>
        public static string FileName = DefaultFile;

        static string FilePath => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Es wurde schon einmal eine Ausrüstung gewählt.</summary>
        public static bool Exists => System.IO.File.Exists(FilePath);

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
