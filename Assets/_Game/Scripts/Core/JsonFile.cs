using System.IO;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Eine kleine Datei im Speicherordner des Spielers. Unlesbares wird beiseitegelegt, dann gilt der Standard.</summary>
    public sealed class JsonFile<T> where T : class, new()
    {
        public readonly string Standard;
        /// <summary>Tests schreiben in eine eigene Datei, damit die des Spielers unberührt bleibt.</summary>
        public string Name;

        public JsonFile(string name) => Standard = Name = name;

        public string FilePath => Path.Combine(Application.persistentDataPath, Name);

        public T Load()
        {
            var value = new T();
            if (!File.Exists(FilePath)) return value;
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), value);
                return value;
            }
            catch (System.ArgumentException)
            {
                Debug.LogWarning("Unlesbar, Standard wird benutzt: " + FilePath);
                File.Copy(FilePath, FilePath + ".alt", true);
                return new T();
            }
        }

        public void Save(T value) => File.WriteAllText(FilePath, JsonUtility.ToJson(value, true));

        public void Delete() => File.Delete(FilePath);
    }
}
