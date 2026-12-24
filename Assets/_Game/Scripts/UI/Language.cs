using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CalmBreach
{
    public enum Tongue { Deutsch, English }

    /// <summary>
    /// Sprache der Oberfläche. Im Code stehen alle Texte auf Deutsch, English.cs hält dazu die Übersetzung. Ui.Text und Ui.Button übersetzen
    /// von selbst, auch bei jeder späteren Zuweisung. Neue Texte brauchen nur eine Zeile in English.cs, LanguageTests findet vergessene.
    /// </summary>
    public static class Language
    {
        static readonly Dictionary<string, string> told = new Dictionary<string, string>();
        static readonly Regex Hole = new Regex(@"\\\{\d\}"), Word = new Regex(@"\p{L}*\p{Ll}\p{L}{2,}|\p{L}{2,}\p{Ll}\p{L}*");
        static readonly string[] Seams = { "\n", ". ", ": ", ", " };
        static (Regex form, string english)[] forms;

        /// <summary>Gilt, solange der Spieler nichts gewählt hat. Prüfungen legen sie fest.</summary>
        public static Tongue? Standard;
        public static Tongue Now { get; private set; }
        /// <summary>Alles Geschriebene neu erzählen.</summary>
        public static event Action Changed;
        /// <summary>Texte, für die eine Übersetzung fehlt.</summary>
        public static HashSet<string> Missing { get; } = new HashSet<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Changed = null;
            Now = Tongue.Deutsch;
            told.Clear();
            Missing.Clear();
        }

        /// <summary>wanted: "" = wie Windows eingestellt ist.</summary>
        public static void Use(string wanted)
        {
            var tongue = Enum.TryParse(wanted, out Tongue chosen) ? chosen : Standard ?? (Application.systemLanguage == SystemLanguage.German ? Tongue.Deutsch : Tongue.English);
            if (tongue == Now) return;
            Now = tongue;
            told.Clear();
            Changed?.Invoke();
        }

        public static string Of(string text)
        {
            if (Now == Tongue.Deutsch || string.IsNullOrEmpty(text)) return text;
            if (told.TryGetValue(text, out string known)) return known;
            string english = Find(text);
            if (english == null)
            {
                english = text;
                if (Word.IsMatch(text)) Missing.Add(text);
            }
            if (told.Count > 4000) told.Clear(); // Uhren und Zähler erzeugen mit der Zeit viele
            told[text] = english;
            Keep(english);
            return english;
        }

        /// <summary>Ist schon fertig übersetzt.</summary>
        public static string Keep(string text)
        {
            if (Now != Tongue.Deutsch && !string.IsNullOrEmpty(text) && !English.Words.ContainsKey(text)) told[text] = text;
            return text;
        }

        static string Find(string text)
        {
            if (English.Words.TryGetValue(text, out string english)) return english;
            forms ??= English.Words.Where(w => w.Key.Contains("{0}")).OrderByDescending(w => w.Key.Length)
                .Select(w => (new Regex("^" + Hole.Replace(Regex.Escape(w.Key), "(.+?)") + "$", RegexOptions.Singleline), w.Value)).ToArray();
            foreach (var (form, pattern) in forms)
            {
                var match = form.Match(text);
                if (!match.Success) continue;
                string built = pattern;
                bool whole = true;
                for (int i = 1; i < match.Groups.Count; i++)
                {
                    string part = Part(match.Groups[i].Value);
                    whole &= part != null;
                    built = built.Replace("{" + (i - 1) + "}", part);
                }
                if (whole) return built;
            }
            foreach (string seam in Seams)
            {
                for (int at = text.IndexOf(seam, 1, StringComparison.Ordinal); at > 0; at = text.IndexOf(seam, at + 1, StringComparison.Ordinal))
                {
                    string left = Part(text.Substring(0, at) + seam.TrimEnd(' ', ',', ':', '\n')) ?? Part(text.Substring(0, at)), right = left == null ? null : Part(text.Substring(at + seam.Length));
                    if (right == null) continue;
                    string bare = seam.Trim();
                    return (bare != "" && left.EndsWith(bare) ? left.Substring(0, left.Length - bare.Length) : left) + seam + right;
                }
            }
            return null;
        }

        /// <summary>Teil eines Textes. Zahlen und Zeichen bleiben, wie sie sind.</summary>
        static string Part(string text) => told.TryGetValue(text, out string known) && !Missing.Contains(text) ? known : Find(text) ?? (Word.IsMatch(text) ? null : text);
    }
}
