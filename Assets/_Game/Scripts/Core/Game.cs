using UnityEngine;

namespace CalmBreach
{
    /// <summary>Zugriffspunkt für die gemeinsamen Dienste einer Szene.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public GameFeelConfig feel;
        public SoundBank sounds;
        public TimeController clock;
        public AudioDirector sound;
        public FxDirector fx;
        public Hud hud;
        public PlayerLook look;
        public NightVision nightVision;
        [Tooltip("Nur im Einsatz, auf dem Schießstand leer")] public Mission mission;
        [Tooltip("Zur Auswahl im Schießstand")] public MissionInfo[] missions;

        /// <summary>Hier beginnt das Spiel, von hier geht es in die Einsätze.</summary>
        public const string RangeScene = "Schiessstand";
        public const string HouseScene = "Haus", HotelScene = "Hotel";

        void Awake()
        {
            I = this;
            feel.LoadSaved();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 240;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        /// <summary>Etwas war zu hören. radius ist die Reichweite ohne Wände dazwischen.</summary>
        public void Noise(Vector3 point, float radius)
        {
            if (mission != null) mission.Noise(point, radius);
        }

        /// <summary>Gesamte Rückmeldung für einen Treffer: Marker, Ton, Hitstop, Wackeln.</summary>
        public void ReportHit(HitResult result)
        {
            if (result == HitResult.None) return;

            bool kill = result == HitResult.Kill || result == HitResult.HeadKill;
            bool head = result == HitResult.Head || result == HitResult.HeadKill;

            hud.ShowHitmarker(kill, head);
            clock.Hitstop(kill ? feel.hitstopKillMs : feel.hitstopHitMs);
            sound.Play(sounds.hit, feel.volumeFeedback * 0.8f, 0.05f);
            if (head) sound.Play(sounds.headshot, feel.volumeFeedback * 0.8f, 0.03f);
            if (kill)
            {
                clock.AddCharge(feel.focusPerKill);
                sound.Play(sounds.kill, feel.volumeFeedback, 0f);
                look.Shake(feel.shakePerKill);
            }
        }
    }
}
