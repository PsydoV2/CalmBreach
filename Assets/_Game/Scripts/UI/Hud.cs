using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Bildschirmanzeige: Fadenkreuz, Hitmarker, Munition, Pause und das Regler-Panel.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        public Weapon weapon;
        public PlayerMotor motor;
        [Header("Farben")]
        public Color textColor = Color.white;
        public Color accentColor = Color.yellow;
        public Color panelColor = new Color(0.08f, 0.1f, 0.13f, 0.92f);

        Reticle reticle;
        Label ammo;
        VisualElement panel;
        VisualElement pause;
        float markerClock = 1f;
        bool markerKill;
        float gap = 8f;

        public bool PanelOpen
        {
            get => panel.style.display == DisplayStyle.Flex;
            set => panel.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public bool PauseOpen
        {
            get => pause.style.display == DisplayStyle.Flex;
            set => pause.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public float MarkerAlpha => reticle.markerAlpha;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Clear();
            root.style.color = textColor;

            reticle = new Reticle { lineColor = textColor };
            root.Add(reticle);

            ammo = new Label { pickingMode = PickingMode.Ignore };
            ammo.style.position = Position.Absolute;
            ammo.style.right = 44f;
            ammo.style.bottom = 32f;
            ammo.style.fontSize = 40f;
            ammo.style.unityFontStyleAndWeight = FontStyle.Bold;
            root.Add(ammo);

            var hint = new Label("WASD Laufen · Shift Sprint · Rechts Zielen · Links Schießen · Q/E Lehnen · R Nachladen · T Alles zurücksetzen · Tab Regler · Esc Pause") { pickingMode = PickingMode.Ignore };
            hint.style.position = Position.Absolute;
            hint.style.left = 28f;
            hint.style.bottom = 32f;
            hint.style.fontSize = 15f;
            hint.style.opacity = 0.65f;
            root.Add(hint);

            panel = new FeelPanel(Game.I.feel, panelColor, accentColor);
            root.Add(panel);
            pause = BuildPause();
            root.Add(pause);
            PanelOpen = false;
            PauseOpen = false;
        }

        VisualElement BuildPause()
        {
            var cover = new VisualElement();
            cover.style.position = Position.Absolute;
            cover.style.left = cover.style.right = cover.style.top = cover.style.bottom = 0f;
            cover.style.alignItems = Align.Center;
            cover.style.justifyContent = Justify.Center;
            cover.style.backgroundColor = new Color(panelColor.r, panelColor.g, panelColor.b, 0.6f);

            var title = new Label("Pause");
            title.style.fontSize = 44f;
            title.style.marginBottom = 20f;
            cover.Add(title);
            cover.Add(FeelPanel.MakeButton("Weiter", () => PauseOpen = false, 220f));
            cover.Add(FeelPanel.MakeButton("Beenden", Quit, 220f));
            return cover;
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

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.unscaledDeltaTime;

            markerClock += dt / (feel.hitmarkerTime * (markerKill ? 1.8f : 1f));
            float t = Mathf.Clamp01(markerClock);
            reticle.markerAlpha = 1f - t * t;
            reticle.markerSize = (markerKill ? 1.45f : 1f) * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t * 4f));

            float target = 7f + weapon.data.hipSpread * 5f + motor.MoveWeight * 5f + Game.I.look.Recoil.x * 6f;
            gap = Mathf.Lerp(gap, target, 1f - Mathf.Exp(-22f * dt));
            reticle.gap = gap;
            reticle.crosshairAlpha = Mathf.Clamp01(1f - weapon.AimBlend * 2f) * (weapon.Reloading ? 0.35f : 1f);
            reticle.MarkDirtyRepaint();

            ammo.text = weapon.Reloading && weapon.Ammo == 0 ? "–" : weapon.Ammo.ToString();
            ammo.style.color = weapon.Ammo <= weapon.data.magazineSize / 5 ? accentColor : textColor;
        }
    }
}
