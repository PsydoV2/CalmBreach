using System;
using Steamworks;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Verbindung zu Steam: Erfolge, Sprache und Pause beim Öffnen des Overlays. Spielstände gleicht Steam selbst ab (Auto-Cloud, siehe Shop/ANLEITUNG.md).
    /// Ohne Steam oder ohne App-Nummer passiert hier nichts und das Spiel läuft wie gewohnt.
    /// </summary>
    public sealed class SteamLink : MonoBehaviour
    {
        /// <summary>Die App-Nummer aus dem Entwicklerkonto. 0 = noch keine, Steam bleibt aus.</summary>
        public static readonly uint AppId = 0;

        public static bool Ready { get; private set; }

        Callback<GameOverlayActivated_t> overlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            Ready = false;
            if (AppId == 0 || Application.isEditor || Application.isBatchMode) return;
            try
            {
                if (SteamAPI.InitEx(out string why) != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
                {
                    Debug.Log("Ohne Steam gestartet: " + why);
                    return;
                }
            }
            catch (Exception problem) when (problem is DllNotFoundException || problem is BadImageFormatException || problem is EntryPointNotFoundException)
            {
                Debug.Log("Ohne Steam gestartet: " + problem.Message);
                return;
            }
            Ready = true;
            // Wer im Spiel nichts gewählt hat, bekommt die Sprache, die er in Steam eingestellt hat.
            Language.Standard = SteamApps.GetCurrentGameLanguage() == "german" ? Tongue.Deutsch : Tongue.English;
            var host = new GameObject("Steam");
            DontDestroyOnLoad(host);
            host.AddComponent<SteamLink>();
        }

        void Awake()
        {
            overlay = Callback<GameOverlayActivated_t>.Create(change =>
            {
                if (change.m_bActive != 0 && Game.I != null && !Game.I.hud.MenuOpen) Game.I.hud.PauseOpen = true;
            });
            foreach (string id in Feats.Now.earned) SteamUserStats.SetAchievement(id);
            SteamUserStats.StoreStats();
        }

        void Update() => SteamAPI.RunCallbacks();

        void OnApplicationQuit()
        {
            if (!Ready) return;
            Ready = false;
            overlay?.Dispose();
            SteamAPI.Shutdown();
        }

        public static void Unlock(string id)
        {
            if (!Ready) return;
            SteamUserStats.SetAchievement(id);
            SteamUserStats.StoreStats();
        }
    }
}
