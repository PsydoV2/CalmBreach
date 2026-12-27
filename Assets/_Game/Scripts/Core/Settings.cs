using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace CalmBreach
{
    public enum Quality { Niedrig, Mittel, Hoch, Höchste }
    public enum Crosshair { Aus, Punkt, Groß, Kreuz }

    /// <summary>Alles, was der Spieler im Einstellungsmenü wählt.</summary>
    [Serializable]
    public sealed class SettingsData
    {
        [Serializable]
        public sealed class Tuned
        {
            public string field;
            public float value;
        }

        [Serializable]
        public sealed class Binding
        {
            public string act;
            public int slot;
            public string path;
        }

        /// <summary>"" = wie Windows eingestellt ist.</summary>
        public string language = "";
        public bool fullscreen = true;
        /// <summary>0 = Auflösung des Monitors.</summary>
        public int width, height;
        public Quality quality = Quality.Hoch;
        public bool vSync = true;
        /// <summary>Bilder pro Sekunde ohne Bildabgleich, -1 = unbegrenzt.</summary>
        public int frameRate = 240;
        public float brightness;
        /// <summary>Verwischen bei schnellen Drehungen, 0 = aus.</summary>
        public float motionBlur = 0.35f;
        /// <summary>Untertitel: 0 = aus, 1 = normal, 2 = groß.</summary>
        public int captions = 1;
        /// <summary>Wackeln bei Schüssen und Druckwellen, 0 = aus.</summary>
        public float shake = 1f;
        /// <summary>Gang, Neigung und Federn der Kamera, 0 = aus.</summary>
        public float headMotion = 1f;
        public Crosshair crosshair = Crosshair.Punkt;
        /// <summary>Größe der Anzeigen im Spiel.</summary>
        public float hudSize = 1f;

        public bool invertY, aimToggle, crouchHold, sneakToggle, sprintToggle, leanToggle;
        public float padSensitivity = 1f, padDeadzone = 0.12f;
        public bool aimHelp = true, rumble = true;

        /// <summary>Hier geänderte Werte der GameFeelConfig. Was fehlt, behält den Wert aus dem Asset.</summary>
        public List<Tuned> feel = new List<Tuned>();
        public List<Binding> keys = new List<Binding>();
    }

    /// <summary>
    /// Einstellungen des Spielers. Lautstärken, Empfindlichkeit und Sichtfeld leben weiter nur in GameFeelConfig. Hier steht nur, welche davon der Spieler im Menü geändert hat.
    /// </summary>
    public static class Settings
    {
        public static readonly JsonFile<SettingsData> File = new JsonFile<SettingsData>("einstellungen.json");
        public static SettingsData Now { get; private set; } = new SettingsData();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Now = new SettingsData();

        /// <summary>Zu Beginn jeder Szene.</summary>
        public static void Load(GameFeelConfig feel)
        {
            Now = File.Load();
            Language.Use(Now.language);
            foreach (var tuned in Now.feel) typeof(GameFeelConfig).GetField(tuned.field)?.SetValue(feel, tuned.value);
            Keys.Load(Now.keys);
            Screenwork.Apply(Now);
        }

        public static void Save() => File.Save(Now);

        public static void Speak(Tongue tongue)
        {
            Now.language = tongue.ToString();
            Language.Use(Now.language);
            Keys.Load(Now.keys);
        }

        /// <summary>Ändert einen Wert der GameFeelConfig und merkt sich nur diesen.</summary>
        public static void Tune(FieldInfo field, float value)
        {
            field.SetValue(Game.I.feel, value);
            var tuned = Now.feel.Find(t => t.field == field.Name);
            if (tuned == null) Now.feel.Add(tuned = new SettingsData.Tuned { field = field.Name });
            tuned.value = value;
        }
    }
}
