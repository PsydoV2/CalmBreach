using UnityEngine;
using UnityEngine.Analytics;

namespace CalmBreach
{
    /// <summary>
    /// Das Spiel schickt nichts von allein ins Netz: Hier geht Unitys Statistik aus, die Diagnose schaltet BuildWindows ab.
    /// Zur Kontrolle: Im Protokoll eines Builds darf nichts von cloud.unity3d.com stehen.
    /// </summary>
    static class Privacy
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StaySilent()
        {
            Analytics.initializeOnStartup = false;
            Analytics.limitUserTracking = true;
            Analytics.deviceStatsEnabled = false;
            Analytics.enabled = false;
        }
    }
}
