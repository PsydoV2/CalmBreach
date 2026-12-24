using System.IO;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Lässt SoundMixer alle Geräusche mischen und bereitet sie für verzögerungsfreies Abspielen vor.</summary>
    public static class SoundBuilder
    {
        public const string Folder = "Assets/_Game/Audio";
        const float MusicQuality = 0.6f;

        [MenuItem("CalmBreach/Geräusche neu mischen")]
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            SoundMixer.Build("Aufnahmen", Folder);
            MusicMixer.Build("Aufnahmen", Folder);
            AssetDatabase.Refresh();
            foreach (var path in Directory.GetFiles(Folder, "*.wav"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                var settings = importer.defaultSampleSettings;
                if (Path.GetFileName(path).StartsWith("music_"))
                {
                    if (settings.loadType == AudioClipLoadType.CompressedInMemory && settings.compressionFormat == AudioCompressionFormat.Vorbis && settings.quality == MusicQuality) continue;
                    // Gepackt im Speicher statt von der Platte gestreamt: So stockt die Musik auch dann nicht, wenn gerade ein Einsatz geladen wird.
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = MusicQuality;
                    settings.preloadAudioData = true;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                    continue;
                }
                if (settings.loadType == AudioClipLoadType.DecompressOnLoad && settings.compressionFormat == AudioCompressionFormat.PCM && settings.preloadAudioData) continue;
                // Unkomprimiert im Speicher: kein Dekodieren, also keine Verzögerung beim Schuss.
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        public static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{name}.wav");

        /// <summary>Alle Varianten name_0, name_1 und so weiter.</summary>
        public static AudioClip[] Clips(string name)
        {
            int count = 0;
            while (File.Exists($"{Folder}/{name}_{count}.wav")) count++;
            if (count == 0) Debug.LogWarning("Keine Geräusche für " + name);
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Clip($"{name}_{i}");
            return clips;
        }
    }
}
