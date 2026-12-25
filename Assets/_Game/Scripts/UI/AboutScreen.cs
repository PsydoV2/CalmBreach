using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Über das Spiel: Version, Mitwirkende, Lizenzen und der Knopf für einen Fehlerbericht. Nach einem Absturz steht oben ein Hinweis dazu.</summary>
    public sealed class AboutScreen : VisualElement
    {
        static readonly (string heading, string[] lines)[] Parts =
        {
            ("Ein Spiel von PsydoV2", new[] { "Code, Grafik, Musik, Texte und Übersetzung sind zusammen mit Claude entstanden, einer KI von Anthropic." }),
            ("Geräusche und Stimmen", new[]
            {
                "Echte Aufnahmen von OpenGameArt und Wikimedia Commons, von ihren Urhebern als CC0 freigegeben. Danke an alle, die sie aufgenommen haben, darunter:",
                "The Free Firearm Sound Library, Kenney, isaiah658, qubodup, independent.nu",
                "Wodencafe, Pvanp7, Arlo Barnes, Flame not lame, Grendelkhan, Sapaa"
            }),
            ("Schrift", new[] { "Barlow, © 2017 The Barlow Project Authors, SIL Open Font License 1.1" }),
            ("Technik", new[] { "Unity", "Steamworks.NET, © 2013–2022 Riley Labrecque, MIT-Lizenz" }),
            ("Lizenzen", new[] { "Die vollständigen Texte stehen in der Datei Lizenzen.txt im Ordner des Spiels." })
        };

        readonly VisualElement crash;
        readonly Label status = Ui.Text("", "text small soft about__status");

        /// <summary>Zeigt den Ordner mit dem Bericht. Prüfungen setzen etwas anderes ein.</summary>
        public static Action<string> Reveal = path => Application.OpenURL("file:///" + Reports.Folder.Replace('\\', '/'));

        public AboutScreen(Action close)
        {
            name = "ueber-das-spiel";
            this.With("screen fade pause");
            Button Item(string id, string text, Action action, Func<SoundBank, AudioClip> sound)
            {
                var button = Ui.Button(text, "pause__item", action, sound);
                button.name = id;
                return button;
            }
            Add(Ui.Box("pause__menu").Holding(
                Ui.Text("Über das Spiel", "title about__title"), Ui.Text("Version " + Application.version, "text soft about__version"),
                Item("bericht-speichern", "Fehlerbericht speichern", SaveReport, s => s.uiConfirm), status,
                Ui.Still("grow"), Item("ueber-zurueck", "Zurück", close, s => s.uiBack)));

            crash = Ui.Still("about__crash").Holding(
                Ui.Text("Das Spiel wurde zuletzt nicht normal beendet", "heading"),
                Ui.Text("Falls es abgestürzt ist, hilft ein Fehlerbericht bei der Suche. Er enthält Angaben zu deinem PC und die Protokolle der letzten Sitzungen, aber nicht deinen Namen. Er bleibt auf deinem PC, bis du ihn selbst verschickst.", "text about__text"));
            var list = new ScrollView(ScrollViewMode.Vertical).With("about__list");
            foreach (var (heading, lines) in Parts)
            {
                list.Add(Ui.Text(heading, "controls__group about__heading"));
                foreach (string line in lines) list.Add(Ui.Text(line, "text about__text"));
            }
            Add(Ui.Box("settings about").Holding(crash, list));
        }

        public void Open(bool afterCrash)
        {
            crash.style.display = afterCrash ? DisplayStyle.Flex : DisplayStyle.None;
            status.text = "";
        }

        void SaveReport()
        {
            string path = Reports.Save();
            status.text = path == null ? "Das hat nicht geklappt. Ist noch Platz auf der Festplatte?" : "Gespeichert. Häng die ZIP-Datei an, wenn du den Fehler meldest.";
            if (path != null) Reveal(path);
        }
    }
}
