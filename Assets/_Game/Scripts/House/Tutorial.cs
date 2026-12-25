using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CalmBreach
{
    /// <summary>
    /// Einweisung im Übungshaus. Läuft beim allerersten Spielstart von allein und danach nur noch auf Wunsch. Jeder Schritt gilt erst,
    /// wenn der Spieler ihn wirklich getan hat. Die Schritte selbst stehen in Tutorial.Steps.cs, die Anzeige ist Lesson.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public sealed partial class Tutorial : MonoBehaviour
    {
        [Serializable]
        public sealed class Progress
        {
            public bool seen;
        }

        /// <summary>Ein Handgriff. Text und Prüfung werden jedes Bild gefragt.</summary>
        public sealed class Line
        {
            public Act[] Keys;
            public Func<string> Text;
            public Func<bool> Check;
            public bool Done;
        }

        public sealed class Step
        {
            public string Title;
            public Func<string> Note = () => "";
            /// <summary>In diesem Raum findet er statt, leer = überall.</summary>
            public Rect? Room;
            public string Way = "Geh weiter durch das offene Tor.";
            /// <summary>Begin: wird zum aktuellen Schritt. Arrive: Der Spieler ist im Raum. Skip: holt nach, was beim Überspringen fehlt.</summary>
            public Action Begin, Arrive, Tick, End, Skip;
            public Line[] Lines;
        }

        public static readonly JsonFile<Progress> File = new JsonFile<Progress>("tutorial.json");
        /// <summary>Der Schießstand öffnet beim Laden gleich die Einsatzauswahl.</summary>
        public static bool OpenMissions;

        const float Linger = 1.1f; // so lange bleibt ein geschaffter Schritt noch stehen

        public Mission mission;
        [Tooltip("In der Reihenfolge des Rundgangs")] public Rect[] rooms;
        [Tooltip("In der Reihenfolge des Rundgangs, das letzte führt hinaus")] public SinkingGate[] gates;
        public Door front, inner;
        [Tooltip("Puppen auf der Schießbahn und hinter der dünnen Wand")] public TargetGroup lane, behind;

        List<Step> steps;
        int index;
        float nextAt = float.PositiveInfinity;
        string warning;
        float warnUntil;

        public Step Current => steps[index];
        public int Number => index + 1;
        public int Count => steps.Count;
        /// <summary>Der Spieler ist dort, wo der Schritt stattfindet.</summary>
        public bool Arrived { get; private set; }
        /// <summary>Alles gezeigt, von hier geht es in die Einsatzauswahl.</summary>
        public bool Over => index == steps.Count - 1;
        public bool Warning => Time.unscaledTime < warnUntil;
        public string Note => Warning ? warning : Keys.Fill(Current.Note());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => OpenMissions = false;

        public static bool Seen => File.Load().seen;

        public static void Remember() => File.Save(new Progress { seen = true });

        public static void Play() => SceneManager.LoadScene(Game.TutorialScene);

        /// <summary>Zurück zum Schießstand. Wer absichtlich geht, bekommt die Einweisung nicht noch einmal ungefragt.</summary>
        public static void Leave(bool chooseMission)
        {
            Remember();
            if (Game.I.mission != null && Game.I.mission.Training && Game.I.mission.tutorial.Over) Feats.Grant("TUTORIAL");
            OpenMissions = chooseMission;
            SceneManager.LoadScene(Game.RangeScene);
        }

        /// <summary>Von allem etwas, damit jeder Schritt möglich ist. Die Auswahl des Spielers bleibt unberührt.</summary>
        public static Loadout Kit() => new Loadout { difficulty = Difficulty.Gelassen, grenades = GrenadeKit.Vielseitig, special = SpecialKind.Granatwerfer, helmet = Helmet.Nachtsicht, primaryParts = { "Lampe" }, secondaryParts = { "Laser" } };

        void Awake() => steps = Plan();

        void Start()
        {
            mission.ThreatDice = 1f;
            Douse();
            if (mission.player.arsenal.secondary.LightOn) mission.player.arsenal.secondary.ToggleLight(); // den Laser schaltet man später selbst ein
            Current.Begin?.Invoke();
        }

        void Update()
        {
            if (Game.I.hud.MenuOpen) return;
            var step = Current;
            if (!Arrived)
            {
                var at = mission.player.transform.position;
                if (step.Room is Rect room && !room.Contains(new Vector2(at.x, at.z))) return;
                Arrived = true;
                step.Arrive?.Invoke();
            }
            step.Tick?.Invoke();
            foreach (var line in step.Lines)
            {
                if (line.Done || !line.Check()) continue;
                line.Done = true;
                Ui.Sound(s => s.uiClick);
            }
            if (!step.Lines.All(l => l.Done))
            {
                nextAt = float.PositiveInfinity;
                return;
            }
            if (float.IsPositiveInfinity(nextAt))
            {
                nextAt = Time.unscaledTime + Linger;
                Ui.Sound(s => s.uiConfirm);
                step.End?.Invoke();
            }
            if (Time.unscaledTime >= nextAt) Next();
        }

        void Next()
        {
            nextAt = float.PositiveInfinity;
            warnUntil = 0f;
            Arrived = false;
            index++;
            Current.Begin?.Invoke();
        }

        /// <summary>Weiter, auch wenn etwas nicht klappen will.</summary>
        public void Skip()
        {
            if (Over) return;
            if (float.IsPositiveInfinity(nextAt))
            {
                Current.Skip?.Invoke();
                Current.End?.Invoke();
            }
            Next();
        }

        void Warn(string text)
        {
            warning = text;
            warnUntil = Time.unscaledTime + 5f;
        }
    }
}
