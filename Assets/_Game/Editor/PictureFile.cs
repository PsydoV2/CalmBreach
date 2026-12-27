using System.IO;
using System.Threading;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Schreibt erzeugte Bilder. Liest gerade ein anderes Programm die Datei, etwa Git für seine Änderungsansicht, wartet es kurz,
    /// statt den ganzen Neuaufbau abzubrechen.
    /// </summary>
    static class PictureFile
    {
        const int Tries = 100, Pause = 200;

        public static void Write(string path, byte[] bytes)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    File.WriteAllBytes(path, bytes);
                    return;
                }
                catch (IOException) when (i < Tries) { Thread.Sleep(Pause); }
            }
        }
    }
}
