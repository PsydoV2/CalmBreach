using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CalmBreach
{
    /// <summary>
    /// Einziger Weg von einer Szene in die andere: Das Bild geht weich zu, die neue Szene lädt dahinter, dann geht es wieder auf.
    /// Vor einem Einsatz zeigt der Vorhang ein Bild des Ortes. Gezeichnet wird er in Curtain.
    /// </summary>
    public static class Passage
    {
        const float CloseTime = 0.45f, QuickTime = 0.22f, OpenTime = 0.7f, BlinkTime = 0.9f;

        /// <summary>Für Prüfungen: Szenen wechseln sofort und ohne Vorhang.</summary>
        public static bool Swift;

        static float covered = 1f;

        /// <summary>Unterwegs: Eingaben gelten nicht, Gegner halten still.</summary>
        public static bool Busy { get; private set; }
        /// <summary>0 = freie Sicht, 1 = Vorhang zu.</summary>
        public static float Covered => Swift ? 0f : covered;
        /// <summary>Beim Start des Spiels: das Ladebild, das der Vorhang noch ausblendet.</summary>
        public static LoadingView.Content Welcome { get; private set; }
        /// <summary>Wohin es geht. null, wenn der Vorhang schlicht bleibt.</summary>
        public static MissionInfo Goal { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            covered = 1f; // auch das erste Bild des Spiels geht weich auf
            Busy = Swift = false;
            Goal = null;
            Welcome = null;
        }

        /// <summary>Beim Start des Spiels: Der Vorhang der ersten Szene beginnt geschlossen und zeigt dasselbe Bild.</summary>
        public static void Greet(LoadingView.Content content)
        {
            Welcome = content;
            covered = 1f;
        }

        /// <summary>Das Ladebild ist ausgeblendet.</summary>
        public static void Greeted() => Welcome = null;

        /// <summary>quick: Neustart derselben Karte, da soll niemand warten.</summary>
        public static void To(string scene, MissionInfo goal = null, bool quick = false)
        {
            if (Busy) return;
            if (Swift || Game.I == null)
            {
                SceneManager.LoadScene(scene);
                return;
            }
            Busy = true;
            Goal = goal;
            Game.I.StartCoroutine(Travel(scene, quick ? QuickTime : CloseTime));
        }

        static IEnumerator Travel(string scene, float time)
        {
            while (covered < 1f)
            {
                yield return null;
                covered = Mathf.Min(1f, covered + Step / time);
            }
            yield return null; // einmal ganz zu sehen, bevor das Laden das Bild anhält
            SceneManager.LoadSceneAsync(scene);
        }

        /// <summary>Blendet kurz ab, tut dahinter etwas und blendet wieder auf. Die Szene bleibt.</summary>
        public static void Blink(System.Action behind)
        {
            if (Busy) return;
            if (Swift)
            {
                behind();
                return;
            }
            Busy = true;
            Goal = null;
            Game.I.StartCoroutine(Close(behind));
        }

        static IEnumerator Close(System.Action behind)
        {
            while (covered < 1f)
            {
                yield return null;
                covered = Mathf.Min(1f, covered + Step / BlinkTime);
            }
            behind();
            yield return null;
            Busy = false;
        }

        /// <summary>Die neue Szene steht.</summary>
        public static void Arrived() => Busy = false;

        /// <summary>Jedes Bild: öffnet den Vorhang, sobald niemand mehr unterwegs ist.</summary>
        public static void Open()
        {
            if (!Busy && covered > 0f) covered = Mathf.Max(0f, covered - Step / OpenTime);
        }

        // Direkt nach dem Laden dauert ein Bild lange, die Blende soll dabei nicht springen.
        static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.04f);
    }
}
