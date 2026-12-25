using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CalmBreach
{
    /// <summary>
    /// Fehlerberichte. Das Spiel merkt, wenn es zuletzt nicht normal beendet wurde, und kann Protokolle und Angaben zum PC in eine ZIP-Datei legen.
    /// Verschickt wird nie etwas, das entscheidet der Spieler. Name und Ordner des Windows-Kontos werden vorher entfernt.
    /// </summary>
    public static class Reports
    {
        /// <summary>Das Spiel lief zuletzt nicht bis zum Ende. Einmal gezeigt, dann erledigt.</summary>
        public static bool Pending;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Fehlerberichte");
        static string Marker => Path.Combine(Application.persistentDataPath, "laeuft.txt");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            Pending = false;
            if (Application.isEditor || Application.isBatchMode) return;
            try
            {
                Pending = File.Exists(Marker);
                File.WriteAllText(Marker, DateTime.Now.ToString("s"));
                Application.quitting += () => File.Delete(Marker);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("Kein Merker für Abstürze: " + problem.Message);
            }
        }

        /// <summary>Schreibt den Bericht und gibt seinen Pfad zurück, null, wenn es nicht ging.</summary>
        public static string Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, $"CalmBreach-{DateTime.Now:yyyy-MM-dd-HHmmss}.zip");
                using var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create);
                Put(zip, "Angaben.txt", Facts());
                Copy(zip, Path.Combine(Application.persistentDataPath, "Player.log"));
                Copy(zip, Path.Combine(Application.persistentDataPath, "Player-prev.log"));
                Copy(zip, Settings.File.FilePath);
                string crashes = Path.Combine(Path.GetTempPath(), Application.companyName, Application.productName, "Crashes");
                if (Directory.Exists(crashes))
                {
                    string last = Directory.GetDirectories(crashes).OrderByDescending(Directory.GetLastWriteTime).FirstOrDefault();
                    if (last != null) Copy(zip, Path.Combine(last, "error.log"));
                }
                return path;
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning("Bericht nicht gespeichert: " + problem.Message);
                return null;
            }
        }

        /// <summary>Alles, was man zum Nachstellen braucht, und nichts über den Menschen davor.</summary>
        public static string Facts()
        {
            var text = new StringBuilder();
            void Line(string what, object value) => text.Append(what).Append(": ").Append(value).Append("\r\n");
            Line("CalmBreach", Application.version);
            Line("Unity", Application.unityVersion);
            Line("Zeit", DateTime.Now.ToString("s"));
            Line("Karte", SceneManager.GetActiveScene().name);
            Line("System", SystemInfo.operatingSystem);
            Line("Prozessor", $"{SystemInfo.processorType}, {SystemInfo.processorCount} Kerne");
            Line("Arbeitsspeicher", SystemInfo.systemMemorySize + " MB");
            Line("Grafikkarte", $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB");
            Line("Grafiktreiber", SystemInfo.graphicsDeviceVersion);
            Line("Bild", $"{Screen.width} × {Screen.height}, {Settings.Now.quality}, {(Settings.Now.fullscreen ? "Vollbild" : "Fenster")}");
            Line("Sprache", Language.Now);
            Line("Steam", SteamLink.Ready ? "verbunden" : "nein");
            return text.ToString();
        }

        static void Copy(ZipArchive zip, string path)
        {
            if (!File.Exists(path)) return;
            // Das laufende Protokoll hält Unity selbst noch offen.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            Put(zip, Path.GetFileName(path), Clean(reader.ReadToEnd()));
        }

        static void Put(ZipArchive zip, string name, string text)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.Write(text);
        }

        /// <summary>Entfernt Benutzerordner, Kontonamen und Namen des Rechners.</summary>
        public static string Clean(string text)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string way in new[] { home, home.Replace('\\', '/'), home.Replace("\\", "\\\\") })
                if (way.Length > 3) text = Replace(text, way, "<Benutzerordner>");
            if (Environment.UserName.Length > 2) text = Replace(text, Environment.UserName, "<Name>");
            if (Environment.MachineName.Length > 2) text = Replace(text, Environment.MachineName, "<Rechner>");
            return text;
        }

        static string Replace(string text, string what, string with) => System.Text.RegularExpressions.Regex.Replace(text, System.Text.RegularExpressions.Regex.Escape(what), with, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
}
