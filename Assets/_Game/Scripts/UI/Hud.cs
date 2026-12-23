using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Hält die Anzeige im Spiel und alle Menüs zusammen: Fadenkreuz, Hitmarker, Ausrüstung, Haltung, Blendung, Pause.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        const float TipTime = 14f;

        public PlayerController player;
        public StyleSheet look;
        [Tooltip("Macht den Hintergrund im Menü unscharf")] public Volume menuBlur;
        [Header("Farben")]
        public Color textColor = Color.white;
        public Color accentColor = Color.yellow;

        Reticle reticle;
        VisualElement playing;
        GearStrip gear;
        PostureGauge posture;
        VisualElement tips;
        VisualElement prompt;
        VisualElement blind;
        LoadoutMenu loadout;
        FeelPanel panel;
        PauseMenu pause;
        float blindness;
        float markerClock = 1f;
        bool markerKill;
        float gap = 8f;
        float played;

        Arsenal Arsenal => player.arsenal;

        public bool PanelOpen
        {
            get => Ui.IsOpen(panel);
            set => Ui.Open(panel, value);
        }

        public bool PauseOpen
        {
            get => Ui.IsOpen(pause);
            set => Ui.Open(pause, value);
        }

        public bool LoadoutOpen
        {
            get => Ui.IsOpen(loadout);
            set
            {
                if (value == LoadoutOpen) return;
                Ui.Open(loadout, value);
                if (value) loadout.Open();
                else loadout.Close();
            }
        }

        public bool MenuOpen => PanelOpen || PauseOpen || LoadoutOpen;
        /// <summary>0 = freie Sicht, 1 = ganz weiß.</summary>
        public float Blindness => blindness;
        public float MarkerAlpha => reticle.markerAlpha;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.styleSheets.Add(look);
            Ui.ApplyFont(root);

            blind = Ui.Still("screen blind");
            reticle = new Reticle { lineColor = textColor };
            gear = new GearStrip(Arsenal, textColor, accentColor);
            posture = new PostureGauge { color = textColor };
            tips = Ui.Still("tips");
            foreach (var (key, what) in new[] { ("B", "Ausrüstung"), ("Tab", "Spielgefühl"), ("Esc", "Pause und Steuerung") })
                tips.Add(Ui.Still("tip").Holding(Ui.Key(key), Ui.Text(what, "text")));
            prompt = Ui.Still("prompt").Holding(Ui.Still("prompt__box").Holding(Ui.Key("R"), Ui.Text("Nachladen", "text")));
            playing = Ui.Still("screen").Holding(gear, posture, tips, prompt);

            panel = new FeelPanel(Game.I.feel, () => PanelOpen = false);
            loadout = new LoadoutMenu(Arsenal, () => LoadoutOpen = false);
            pause = new PauseMenu(() => PauseOpen = false, () => Switch(() => LoadoutOpen = true), () => Switch(() => PanelOpen = true),
                () => { player.ResetRange(); PauseOpen = false; }, Quit);
            root.Holding(blind, playing, reticle, panel, loadout, pause);
            foreach (var screen in new VisualElement[] { panel, loadout, pause }) Ui.Open(screen, false);
        }

        void Switch(System.Action open)
        {
            PauseOpen = false;
            open();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ShowHitmarker(bool kill, bool head)
        {
            // Ein Kill-Marker soll nicht von einem späteren normalen Treffer verdrängt werden.
            if (!kill && markerKill && markerClock < 0.5f) return;
            markerClock = 0f;
            markerKill = kill;
            reticle.hitColor = kill || head ? accentColor : textColor;
        }

        /// <summary>Weiches Weiß, das in gut anderthalb Sekunden wieder aufklart.</summary>
        public void Blind(float amount) => blindness = Mathf.Max(blindness, Mathf.Clamp01(amount));

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.unscaledDeltaTime;
            bool hidden = LoadoutOpen || PauseOpen;

            markerClock += dt / (feel.hitmarkerTime * (markerKill ? 1.8f : 1f));
            float t = Mathf.Clamp01(markerClock);
            reticle.markerAlpha = 1f - t * t;
            reticle.markerSize = (markerKill ? 1.45f : 1f) * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t * 4f));

            blindness = Mathf.MoveTowards(blindness, 0f, Time.deltaTime / 1.6f);
            blind.style.opacity = blindness * (2f - blindness);

            var motor = player.motor;
            var item = Arsenal.Current;
            var gun = item.Gun;
            bool reloading = gun != null && gun.Reloading;
            float spread = gun != null ? gun.Stats.hipSpread + gun.data.pelletSpread : 0f;
            gap = Mathf.Lerp(gap, 7f + spread * 5f + motor.MoveWeight * 5f + player.look.Recoil.x * 6f, 1f - Mathf.Exp(-22f * dt));
            reticle.gap = gap;
            reticle.crosshairAlpha = hidden || reloading ? 0f : Mathf.Clamp01(1f - item.AimBlend * 2f);
            reticle.reload = reloading && !hidden ? gun.ReloadProgress : -1f;
            reticle.MarkDirtyRepaint();

            playing.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            // Links unten liegt sonst das Reglerfenster darüber.
            posture.visible = tips.visible = !PanelOpen;
            gear.Refresh();
            posture.Set((int)motor.Stance, player.look.Lean, motor.Loudness * motor.MoveWeight, dt);
            prompt.EnableInClassList("prompt--on", gun != null && gun.Ammo == 0 && !reloading);
            if (!MenuOpen) played += dt;
            tips.EnableInClassList("tips--gone", played > TipTime);
            if (menuBlur != null) menuBlur.weight = Mathf.MoveTowards(menuBlur.weight, hidden ? 1f : 0f, dt * 7f);
        }
    }
}
