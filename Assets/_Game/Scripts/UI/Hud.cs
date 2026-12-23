using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Bildschirmanzeige: Fadenkreuz, Hitmarker, Ausrüstung, Blendung, Pause und die Menüs.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        public Arsenal arsenal;
        public PlayerMotor motor;
        [Header("Farben")]
        public Color textColor = Color.white;
        public Color accentColor = Color.yellow;
        public Color panelColor = new Color(0.08f, 0.1f, 0.13f, 0.92f);

        Reticle reticle;
        Label ammo;
        Label grenades;
        VisualElement gear;
        Label hint;
        Label stance;
        readonly Label[] slots = new Label[Arsenal.SlotCount];
        VisualElement blind;
        float blindness;
        LoadoutMenu loadout;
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

        public bool LoadoutOpen
        {
            get => loadout.style.display == DisplayStyle.Flex;
            set
            {
                if (value == LoadoutOpen) return;
                loadout.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                gear.style.display = hint.style.display = value ? DisplayStyle.None : DisplayStyle.Flex;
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
            root.style.color = textColor;

            reticle = new Reticle { lineColor = textColor };
            root.Add(reticle);

            blind = new VisualElement { pickingMode = PickingMode.Ignore };
            FeelPanel.Fill(blind);
            blind.style.backgroundColor = new Color(1f, 0.98f, 0.94f);
            root.Add(blind);

            gear = new VisualElement { pickingMode = PickingMode.Ignore };
            gear.style.position = Position.Absolute;
            gear.style.right = 44f;
            gear.style.bottom = 28f;
            gear.style.alignItems = Align.FlexEnd;
            root.Add(gear);
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = new Label { pickingMode = PickingMode.Ignore };
                slots[i].style.fontSize = 16f;
                gear.Add(slots[i]);
            }
            stance = new Label { pickingMode = PickingMode.Ignore };
            stance.style.fontSize = 16f;
            stance.style.opacity = 0.8f;
            stance.style.marginTop = 8f;
            grenades = new Label { pickingMode = PickingMode.Ignore };
            grenades.style.fontSize = 16f;
            grenades.style.opacity = 0.8f;

            ammo = new Label { pickingMode = PickingMode.Ignore };
            ammo.style.fontSize = 40f;
            ammo.style.unityFontStyleAndWeight = FontStyle.Bold;
            gear.Add(ammo);
            gear.Add(grenades);
            gear.Add(stance);

            hint = new Label(
                "WASD Laufen · Shift Sprint · Alt halten Schleichen · C Ducken · X Hinlegen · Q/E Lehnen · Leertaste Springen\n" +
                "1/2/3 Waffe · R Nachladen · G Splittergranate · V Blendgranate · F Schildstoß · L Licht/Laser\n" +
                "B Ausrüstung · T Alles zurücksetzen · Tab Regler · Esc Pause") { pickingMode = PickingMode.Ignore };
            hint.style.position = Position.Absolute;
            hint.style.left = 28f;
            hint.style.bottom = 32f;
            hint.style.fontSize = 15f;
            hint.style.opacity = 0.65f;
            root.Add(hint);

            panel = new FeelPanel(Game.I.feel, panelColor, accentColor);
            root.Add(panel);
            loadout = new LoadoutMenu(arsenal, panelColor, accentColor, textColor, () => LoadoutOpen = false);
            loadout.style.display = DisplayStyle.None;
            root.Add(loadout);
            pause = BuildPause();
            root.Add(pause);
            PanelOpen = false;
            PauseOpen = false;
        }

        VisualElement BuildPause()
        {
            var cover = new VisualElement();
            FeelPanel.Fill(cover);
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

        /// <summary>Weiches Weiß, das in gut anderthalb Sekunden wieder aufklart.</summary>
        public void Blind(float amount) => blindness = Mathf.Max(blindness, Mathf.Clamp01(amount));

        void Update()
        {
            var feel = Game.I.feel;
            float dt = Time.unscaledDeltaTime;

            markerClock += dt / (feel.hitmarkerTime * (markerKill ? 1.8f : 1f));
            float t = Mathf.Clamp01(markerClock);
            reticle.markerAlpha = 1f - t * t;
            reticle.markerSize = (markerKill ? 1.45f : 1f) * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t * 4f));

            blindness = Mathf.MoveTowards(blindness, 0f, Time.deltaTime / 1.6f);
            blind.style.opacity = blindness * (2f - blindness);

            var item = arsenal.Current;
            var gun = item.Gun;
            bool reloading = gun != null && gun.Reloading;
            float spread = gun != null ? gun.Stats.hipSpread + gun.data.pelletSpread : 0f;
            gap = Mathf.Lerp(gap, 7f + spread * 5f + motor.MoveWeight * 5f + Game.I.look.Recoil.x * 6f, 1f - Mathf.Exp(-22f * dt));
            reticle.gap = gap;
            reticle.crosshairAlpha = Mathf.Clamp01(1f - item.AimBlend * 2f) * (reloading ? 0.35f : 1f) * (LoadoutOpen ? 0f : 1f);
            reticle.MarkDirtyRepaint();

            ammo.text = gun == null || reloading && gun.Ammo == 0 ? "–" : gun.Ammo.ToString();
            ammo.style.color = gun != null && gun.Ammo <= gun.Stats.magazineSize / 5 ? accentColor : textColor;
            grenades.text = $"G Splitter {arsenal.grenades.Frags} · V Blend {arsenal.grenades.Flashes}";
            stance.text = motor.Sneaking ? motor.Stance + " · schleicht" : motor.Stance.ToString();
            for (int i = 0; i < slots.Length; i++)
            {
                bool chosen = i == arsenal.Slot;
                slots[i].text = $"{i + 1}  {arsenal.ItemIn(i).label}";
                slots[i].style.opacity = chosen ? 1f : 0.5f;
                slots[i].style.color = chosen ? accentColor : textColor;
            }
        }
    }
}
