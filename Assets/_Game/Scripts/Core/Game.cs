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
        public GasMask gasMask;
        [Tooltip("Nur im Einsatz, auf dem Schießstand leer")] public Mission mission;
        [Tooltip("Zur Auswahl im Schießstand")] public MissionInfo[] missions;

        /// <summary>Hier beginnt das Spiel, von hier geht es in die Einsätze.</summary>
        public const string RangeScene = "Schiessstand";
        public const string HouseScene = "Haus", HotelScene = "Hotel", OfficeScene = "Buero", WarehouseScene = "Lagerhalle", InstituteScene = "Institut";
        /// <summary>Das Übungshaus der Einweisung.</summary>
        public const string TutorialScene = "Uebungshaus";

        void Awake()
        {
            I = this;
            Passage.Arrived();
            Settings.Load(feel);
            _ = Career.Now; // hält beim ersten Start fest, was der Spieler schon hatte
            if (mission == null) Daily.Active = null;
            if (mission != null || Tutorial.Seen) return;
            // Allererster Start: erst die Einweisung. Das eine Bild bis dahin bleibt dunkel.
            look.cam.enabled = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(TutorialScene);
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

        // Kills in schneller Folge steigen in einer warmen Tonleiter an, danach beginnt sie von vorn.
        static readonly float[] Scale = { 1f, 1.122f, 1.26f, 1.498f };
        const float StreakTime = 3.5f;
        int streak;
        float lastKill = -100f;

        /// <summary>Kills ohne längere Pause dazwischen.</summary>
        public int Streak => streak;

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
                Rumble.Pulse(0.22f, 0.08f, 0.13f);
                clock.AddCharge(feel.focusPerKill);
                streak = Time.unscaledTime - lastKill < StreakTime ? streak + 1 : 1;
                lastKill = Time.unscaledTime;
                sound.Tone(sounds.kill, feel.volumeFeedback, Scale[Mathf.Min(streak, Scale.Length) - 1]);
                look.Shake(feel.shakePerKill);
                look.Pull(feel.killPull);
            }
        }
    }
}
