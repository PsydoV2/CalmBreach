using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Hält die Anzeige im Spiel und alle Menüs zusammen: Fadenkreuz, Hitmarker, Munition, Blendung, Pause. Alles außer dem Punkt in der Mitte zeigt sich nur, wenn es etwas zu sagen hat.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        const float TipTime = 7f, GoalTime = 4f;

        public PlayerController player;
        public StyleSheet look;
        [Tooltip("Macht den Hintergrund im Menü unscharf")] public Volume menuBlur;
        [Tooltip("Bildwirkung der Zeitlupe")] public Volume focusLook;
        [Tooltip("Bildwirkung nach eigenen Treffern")] public Volume hurtLook;
        [Tooltip("Farbe der Spritzer am Visier")] public Color bloodColor = new Color(0.4f, 0.03f, 0.04f);
        [Header("Farben")]
        public Color textColor = Color.white;
        public Color accentColor = Color.yellow;
        public Color hurtColor = new Color(0.96f, 0.45f, 0.32f);

        Reticle reticle;
        VisualElement playing;
        GearStrip gear;
        VisualElement tips;
        Fader tipsFade, goalsFade, focusFade, healthFade;
        VisualElement prompt;
        KeyCap promptKey;
        Label promptText;
        VisualElement promptMore;
        VisualElement promptFill;
        ThinBar focus, health;
        Label notice;
        Fader noticeFade;
        Curtain curtain;
        VisualElement edge;
        ThreatRing threats;
        VisorSpatter spatter;
        float hurtWeight, hurtSpeed;
        VisualElement goals;
        Label enemiesLeft, hostagesFree;
        Label[] objectives;
        ResultScreen result;
        VisualElement blind, goggles, lens, mask;
        LoadoutMenu loadout;
        Overview overview;
        Lesson lesson;
        PauseMenu pause;
        SettingsMenu settings;
        AboutScreen about;
        CareerScreen career;
        Label course;
        Fader courseFade;
        MissionMenu missions;
        MenuFocus menuFocus;
        VisualElement arrival;
        bool backToMissions;
        float blindness;
        float markerClock = 1f;
        bool markerKill;
        int shownEnemies = -1, shownHostages = -1;

        Arsenal Arsenal => player.arsenal;
        public Captions Captions { get; private set; }

        /// <summary>Zeigt, was im Einsatz noch offen ist, dazu Munition und Granaten. Auf dem Schießstand gibt es nichts zu zeigen.</summary>
        public void ShowOverview(bool pressed)
        {
            if (overview == null || Game.I.mission.Arriving) return;
            overview.Show(pressed);
            leads.Show(pressed ? 3f : 0.1f);
            gear.Show(pressed ? 3f : 0.1f);
        }

        /// <summary>Deckkraft der Einsatzübersicht.</summary>
        public float OverviewAlpha => overview?.Alpha ?? 0f;
        /// <summary>Wegweiser zu dem, was noch offen ist.</summary>
        public Leads Leads => leads;
        Leads leads;

        public bool PauseOpen
        {
            get => Ui.IsOpen(pause);
            set
            {
                if (value && !PauseOpen) pause.Refresh();
                Ui.Open(pause, value);
            }
        }

        /// <summary>Verneint eine offene Rückfrage. false, wenn keine offen war.</summary>
        public bool Unask() => PauseOpen && pause.Dismiss();

        /// <summary>Im Einsatz gibt es nur bis zum Aufbruch andere Ausrüstung.</summary>
        public bool MayEquip => Game.I.mission == null || !Game.I.mission.Underway;

        /// <summary>So weit ist die Taste für den Neustart schon gehalten, 0 bis 1.</summary>
        public float Restarting { get; set; }

        /// <summary>Kurzer Satz oben in der Mitte, der von selbst wieder geht.</summary>
        public void Tell(string text, float seconds = 3f)
        {
            notice.text = text;
            noticeFade.Show(seconds);
        }

        /// <summary>Was dort gerade steht, sonst null.</summary>
        public string Told => noticeFade.Alpha > 0.05f ? notice.text : null;

        /// <summary>Einstellungen, erreichbar aus der Pause. Danach geht es dorthin zurück.</summary>
        public bool SettingsOpen
        {
            get => Ui.IsOpen(settings);
            set
            {
                if (value == SettingsOpen) return;
                Ui.Open(settings, value);
                if (value) settings.Open();
                else settings.Close();
                PauseOpen = !value;
            }
        }

        /// <summary>Version, Mitwirkende und Fehlerbericht, erreichbar aus der Pause auf dem Schießstand.</summary>
        public bool AboutOpen
        {
            get => Ui.IsOpen(about);
            set
            {
                if (value == AboutOpen) return;
                if (value) about.Open(Reports.Pending);
                Ui.Open(about, value);
                // Nach dem Hinweis auf einen Absturz geht es gleich ins Spiel.
                PauseOpen = !value && !Reports.Pending;
                if (!value) Reports.Pending = false;
            }
        }

        /// <summary>Laufbahn, Erfolge und Einrichtung, erreichbar aus der Pause auf dem Schießstand.</summary>
        public bool CareerOpen
        {
            get => Ui.IsOpen(career);
            set
            {
                if (value == CareerOpen) return;
                if (value) career.Open();
                Ui.Open(career, value);
                PauseOpen = !value;
            }
        }

        /// <summary>Die Uhr des Parcours, nur solange er läuft.</summary>
        public void ShowClock(string text)
        {
            if (course.text != text) course.text = text;
            courseFade.Show(0.4f);
        }

        /// <summary>Was das Gamepad oder die Pfeiltasten im Menü gerade gewählt haben.</summary>
        public VisualElement Focused => menuFocus.At;

        public void Navigate(GameInput input) => menuFocus.Update(ResultOpen ? result : AboutOpen ? about : CareerOpen ? career : SettingsOpen ? settings : PauseOpen ? pause : LoadoutOpen ? loadout : MissionsOpen ? missions : null, input, Typing, Time.unscaledDeltaTime);

        public bool LoadoutOpen
        {
            get => Ui.IsOpen(loadout);
            set
            {
                if (value == LoadoutOpen) return;
                Ui.Open(loadout, value);
                if (value) loadout.Open();
                else loadout.Close();
                if (value || !backToMissions) return;
                backToMissions = false;
                MissionsOpen = true;
            }
        }

        /// <summary>Einsatzauswahl, nur auf dem Schießstand.</summary>
        public bool MissionsOpen
        {
            get => Ui.IsOpen(missions);
            set
            {
                bool open = value && Game.I.mission == null;
                if (open) missions.Refresh();
                Ui.Open(missions, open);
            }
        }

        /// <summary>Im Namensfeld eines Speicherplatzes wird getippt.</summary>
        public bool Typing => LoadoutOpen && loadout.Typing;
        public bool ResultOpen => Ui.IsOpen(result);
        public bool MenuOpen => PauseOpen || SettingsOpen || AboutOpen || CareerOpen || LoadoutOpen || MissionsOpen || ResultOpen;
        public string PromptText => prompt.ClassListContains("prompt--on") ? promptText.text : null;
        public int ThreatArcs => threats.Arcs;
        public GearStrip Gear => gear;
        /// <summary>Deckkraft von Zielen, Tipps, Fokus und Gesundheit.</summary>
        public float[] Shown => new[] { goalsFade.Alpha, tipsFade.Alpha, focusFade.Alpha, healthFade.Alpha };
        public string Rank => result.RankText;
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
            goggles = Ui.Still("screen goggles");
            mask = Ui.Still("screen");
            mask.style.backgroundImage = MaskTexture();
            lens = Ui.Still("lens");
            lens.style.backgroundImage = LensTexture();
            reticle = new Reticle { lineColor = textColor };
            gear = new GearStrip(Arsenal);
            tips = Ui.Still("tips");
            var stored = LoadoutStore.Load();
            var time = Daily.Active != null ? Daily.Active.Time : stored.time;
            var weather = Daily.Active != null ? Daily.Active.Weather : stored.weather;
            bool dark = Game.I.mission != null && Sky.AtNight(time) && stored.helmet == Helmet.Nachtsicht;
            // Im Einsatz bleibt das Bild frei, nur an die Nachtsicht wird erinnert. Alle Tasten stehen im Pausenmenü.
            var hints = Game.I.mission == null ? new[] { (Act.Einsätze, "Einsatz wählen"), (Act.Pause, "Steuerung") } : dark ? new[] { (Act.Nachtsicht, "Nachtsicht") } : new (Act, string)[0];
            foreach (var (key, what) in hints)
                tips.Add(Ui.Still("tip").Holding(new KeyCap(key), Ui.Text(what, "text")));
            promptKey = new KeyCap(Act.Nachladen);
            promptText = Ui.Text("Nachladen", "text");
            promptFill = Ui.Still("prompt__fill");
            prompt = Ui.Still("prompt").Holding(Ui.Still("prompt__box").Holding(promptFill, promptKey, promptText), promptMore = Ui.Still("prompt__more").Holding(new KeyCap(Act.Türkamera), Ui.Text("Türkamera", "text small soft")));
            focus = new ThinBar("bar--focus", accentColor);
            health = new ThinBar("bar--health", textColor);
            threats = new ThreatRing { notice = accentColor, hurt = hurtColor };
            enemiesLeft = Ui.Text("", "goals__count");
            hostagesFree = Ui.Text("", "goals__count");
            bool onMission = Game.I.mission != null;
            goals = Ui.Still("goals");
            objectives = new Label[onMission ? Game.I.mission.Objectives.Length : 0];
            if (onMission) goals.Holding(
                Ui.Still("goals__line").Holding(hostagesFree, Ui.Text("Geiseln", "text soft")),
                Ui.Still("goals__line").Holding(enemiesLeft, Ui.Text("Gegner", "text soft")));
            for (int i = 0; i < objectives.Length; i++) goals.Add(Ui.Still("goals__line").Holding(objectives[i] = Ui.Text("", "goals__count"), Ui.Text(Game.I.mission.Objectives[i].Label, "text soft")));
            notice = Ui.Text("", "text notice");
            noticeFade = new Fader(notice, 0.1f);
            course = Ui.Text("", "course");
            courseFade = new Fader(course, 0.15f);
            tipsFade = new Fader(tips, 0.2f);
            goalsFade = new Fader(goals, 0.12f);
            focusFade = new Fader(focus);
            healthFade = new Fader(health);
            if (!(onMission && Game.I.mission.Training)) tipsFade.Show(TipTime);
            edge = Ui.Still("screen");
            edge.style.backgroundImage = EdgeTexture();
            spatter = new VisorSpatter { color = bloodColor };
            playing = Ui.Still("screen").Holding(gear, focus, health, tips, goals, threats, prompt, notice, course);
            playing.Add(Captions = new Captions());
            overview = onMission ? new Overview(Game.I.mission) : null;
            if (onMission) playing.Add(overview);
            leads = onMission ? new Leads(Game.I.mission, accentColor) : null;
            if (onMission) playing.Insert(0, leads);
            lesson = onMission && Game.I.mission.Training ? new Lesson(Game.I.mission.tutorial) : null;
            if (lesson != null) playing.Add(lesson);

            arrival = Ui.Still("arrival");
            if (onMission) arrival.Holding(
                Ui.Text(Game.I.mission.info.displayName, "title arrival__title"),
                Ui.Text(weather == Weather.Klar ? time.ToString() : $"{time}, {weather}", "text arrival__line"),
                Ui.Text(Daily.Active != null ? $"Täglicher Einsatz: {Daily.NameOf(Daily.Active.Rule)}" : "", "text arrival__line arrival__rule"),
                Ui.Still("tip arrival__skip").Holding(new KeyCap(Act.Springen), Ui.Text("Überspringen", "text")));

            loadout = new LoadoutMenu(Arsenal, () => LoadoutOpen = false);
            pause = new PauseMenu(PauseItems());
            missions = new MissionMenu(Game.I.missions, Arsenal, Mission.Begin, Mission.Begin, () => { MissionsOpen = false; backToMissions = LoadoutOpen = true; }, () => MissionsOpen = false);
            settings = new SettingsMenu(Game.I.feel, () => SettingsOpen = false);
            about = new AboutScreen(() => AboutOpen = false);
            career = new CareerScreen(() => CareerOpen = false);
            result = new ResultScreen(() => Mission.Restart(), () => Mission.Restart(true), ToRange, Quit);
            root.Holding(edge, spatter, mask, lens, goggles, blind, playing, reticle, arrival, loadout, pause, missions, settings, about, career, result);
            curtain = new Curtain();
            foreach (var screen in new VisualElement[] { loadout, pause, missions, settings, about, career, result }) Ui.Open(screen, false);
            if (Reports.Pending && !onMission && Tutorial.Seen) AboutOpen = true;
            menuFocus = new MenuFocus(root);
            root.Add(curtain);
            Language.Changed += Retell;
            threats.style.display = onMission ? DisplayStyle.Flex : DisplayStyle.None;
            if (player.health != null)
            {
                player.health.Hurt += threats.AddHit;
                player.health.Hurt += Spatter;
            }
        }

        void Retell() => Ui.Retell(GetComponent<UIDocument>().rootVisualElement);

        void OnDisable()
        {
            Language.Changed -= Retell;
            settings?.Close();
            Captions?.Release();
            overview?.Release();
            lesson?.Release();
            if (player != null && player.health != null)
            {
                player.health.Hurt -= threats.AddHit;
                player.health.Hurt -= Spatter;
            }
            if (edgeTexture != null) Destroy(edgeTexture);
            if (lensTexture != null) Destroy(lensTexture);
            if (maskTexture != null) Destroy(maskTexture);
        }

        /// <summary>Spritzer am Visier, die gerade zu sehen sind.</summary>
        public int VisorDrops => spatter.Drops;
        /// <summary>Stärke der Bildwirkung nach einem Treffer, 0 bis 1.</summary>
        public float HurtLook => hurtLook != null ? hurtLook.weight : 0f;

        void Spatter(Vector3 from) => spatter.Splash(player.look.cam.transform, from, player.health.Shock * Game.I.feel.hurtSpatter * Mathf.Min(1f, Game.I.feel.bloodAmount));

        Texture2D edgeTexture, lensTexture, maskTexture;

        /// <summary>Weicher Gummirand der Gasmaske: breites Sichtfenster, unten in der Mitte ragt die Nase hinein.</summary>
        Texture2D MaskTexture()
        {
            const int width = 256, height = 144;
            maskTexture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float across = Mathf.Abs((x + 0.5f) / width * 2f - 1f), up = (y + 0.5f) / height * 2f - 1f;
                    float far = Mathf.Pow(Mathf.Pow(across, 3.4f) + Mathf.Pow(Mathf.Abs(up), 3.4f), 1f / 3.4f);
                    if (up < 0f) far += 0.3f * Mathf.Exp(-across * across * 22f) * Mathf.Clamp01(-up * 1.6f - 0.5f);
                    float rim = Mathf.InverseLerp(0.9f, 1.03f, far), light = 0.035f + 0.05f * Mathf.Clamp01(1f - Mathf.Abs(rim - 0.45f) * 4f);
                    maskTexture.SetPixel(x, y, new Color(light, light, light * 1.08f, 0.97f * Mathf.SmoothStep(0f, 1f, rim)));
                }
            maskTexture.Apply();
            return maskTexture;
        }

        /// <summary>Runder, weicher Rand der Türkamera.</summary>
        Texture2D LensTexture()
        {
            const int size = 256;
            lensTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float far = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    lensTexture.SetPixel(x, y, new Color(0.03f, 0.03f, 0.04f, 0.94f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.84f, far))));
                }
            lensTexture.Apply();
            return lensTexture;
        }

        /// <summary>Weicher dunkler Rand, der bei Verletzung stärker wird. Kein Rot, kein Blinken.</summary>
        Texture2D EdgeTexture()
        {
            const int size = 64;
            edgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float far = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    edgeTexture.SetPixel(x, y, new Color(0.05f, 0.05f, 0.08f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.35f, far))));
                }
            edgeTexture.Apply();
            return edgeTexture;
        }

        PauseMenu.Entry[] PauseItems()
        {
            void Reset()
            {
                PauseOpen = false;
                player.StartOver();
            }
            var mission = Game.I.mission;
            // Punkte gibt es auch für einen Abbruch, das soll man vor der Entscheidung wissen.
            string Loss() => mission.WorthNow > 0 ? $"Dieser Anlauf endet hier. Für das Geschaffte bekommst du {mission.WorthNow} Punkte." : "Dieser Anlauf endet hier.";
            PauseMenu.Entry
                resume = new PauseMenu.Entry("weiter", "Weiter", () => PauseOpen = false, s => s.uiBack),
                gear = new PauseMenu.Entry("zur-ausruestung", "Ausrüstung", () => Switch(() => LoadoutOpen = true), s => s.uiTab) { Possible = () => MayEquip },
                options = new PauseMenu.Entry("einstellungen", "Einstellungen", () => SettingsOpen = true, s => s.uiTab),
                quit = new PauseMenu.Entry("beenden", "Beenden", () => { if (mission != null) mission.GiveUp(); Quit(); });
            if (mission == null) return new[]
            {
                resume, gear, options, new PauseMenu.Entry("zuruecksetzen", "Schießstand zurücksetzen", Reset, s => s.uiConfirm),
                new PauseMenu.Entry("andere-karte", "Einsätze", () => Switch(() => MissionsOpen = true), s => s.uiTab), new PauseMenu.Entry("laufbahn", "Laufbahn", () => Switch(() => CareerOpen = true), s => s.uiTab), new PauseMenu.Entry("tutorial", "Tutorial", Tutorial.Play, s => s.uiTab),
                new PauseMenu.Entry("ueber", "Über das Spiel", () => Switch(() => AboutOpen = true), s => s.uiTab), quit
            };
            if (mission.Training) return new[]
            {
                resume, new PauseMenu.Entry("ueberspringen", "Schritt überspringen", () => { PauseOpen = false; mission.tutorial.Skip(); }, s => s.uiConfirm), options,
                new PauseMenu.Entry("zuruecksetzen", "Tutorial neu starten", Reset, s => s.uiConfirm), new PauseMenu.Entry("andere-karte", "Zum Schießstand", () => Tutorial.Leave(false), s => s.uiTab), quit
            };
            quit.Ask = Loss;
            return new[]
            {
                resume, gear, options, new PauseMenu.Entry("zuruecksetzen", "Einsatz neu starten", Reset, s => s.uiConfirm) { Ask = Loss },
                new PauseMenu.Entry("andere-karte", "Zum Schießstand", () => { mission.GiveUp(); ToRange(); }, s => s.uiTab) { Ask = Loss }, quit
            };
        }

        static void ToRange() => Passage.To(Game.RangeScene);

        public void ShowResult(Mission mission)
        {
            SettingsOpen = false;
            LoadoutOpen = PauseOpen = false;
            result.Fill(mission);
            Ui.Open(result, true);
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
            bool menu = MenuOpen, arriving = Game.I.mission != null && Game.I.mission.Arriving;
            bool hidden = menu || arriving;
            Passage.Open();
            curtain.Refresh();
            noticeFade.Update(dt);
            courseFade.Update(dt);
            arrival.EnableInClassList("arrival--on", arriving && !MenuOpen);

            markerClock += dt / (feel.hitmarkerTime * (markerKill ? 1.8f : 1f));
            float t = Mathf.Clamp01(markerClock);
            reticle.markerAlpha = 1f - t * t;
            reticle.markerSize = (markerKill ? 1.45f : 1f) * Mathf.Lerp(1.35f, 1f, Mathf.Clamp01(t * 4f));

            blindness = Mathf.MoveTowards(blindness, 0f, Time.deltaTime / 1.6f);
            blind.style.opacity = blindness * (2f - blindness);
            var gasMask = Game.I.gasMask;
            goggles.style.opacity = Mathf.Max(Game.I.nightVision.Cover, DoorCamera.Cover, gasMask.Cover);
            float worn = DoorCamera.Showing || LoadoutOpen ? 0f : Mathf.SmoothStep(0f, 1f, gasMask.Worn * 2f - 1f);
            mask.style.opacity = worn;
            mask.style.scale = new Scale(Vector2.one * Mathf.Lerp(1.25f, 1f, worn));
            lens.style.opacity = Mathf.SmoothStep(0f, 1f, DoorCamera.Reached * 1.6f);

            var item = Arsenal.Current;
            var gun = item.Gun;
            var launcher = item as Launcher;
            bool reloading = gun != null && gun.Reloading || launcher != null && launcher.Reloading;
            reticle.crosshairAlpha = hidden || reloading || DoorCamera.Showing ? 0f : Mathf.Clamp01(1f - item.AimBlend * 2f) * (gun != null && gun.LaserShown ? 1f - gun.CantBlend : 1f);
            reticle.reload = reloading && !hidden ? gun != null ? gun.ReloadProgress : launcher.ReloadProgress : -1f;
            reticle.shape = Settings.Now.crosshair;
            reticle.MarkDirtyRepaint();
            Resize(Settings.Now.hudSize);

            playing.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            gear.Refresh(dt);
            RefreshPrompt(gun != null && gun.Ammo == 0 && !reloading);
            RefreshMission(dt);
            Captions.Refresh(menu ? 0f : dt);
            // Neben der Lektion ist unten in der Mitte nur auf breiten Bildschirmen Platz.
            Captions.EnableInClassList("captions--beside", lesson != null && playing.layout.width < 2100f);
            if (overview != null)
            {
                overview.Refresh(menu ? 0f : dt);
                // Beides steht an derselben Stelle.
                goals.visible = overview.Alpha <= 0f && lesson == null;
                // Der Hinweis in der Mitte liefe sonst durch lange Zeilen der Übersicht.
                notice.visible = overview.Alpha <= 0f;
            }
            if (!hidden) lesson?.Refresh(dt);
            if (!MenuOpen && !arriving)
            {
                tipsFade.Update(dt);
                goalsFade.Update(dt);
            }
            focusFade.Update(dt);
            healthFade.Update(dt);
            if (menuBlur != null) menuBlur.weight = Mathf.MoveTowards(menuBlur.weight, menu ? 1f : 0f, dt * 7f);
        }

        float size = 1f;

        /// <summary>Die Anzeigen wachsen aus einer entsprechend kleineren Fläche, so bleibt jede an ihrem Rand und die Mitte in der Mitte.</summary>
        void Resize(float wanted)
        {
            if (Mathf.Approximately(size, wanted)) return;
            size = wanted;
            playing.style.right = playing.style.bottom = StyleKeyword.Auto;
            playing.style.width = playing.style.height = Length.Percent(100f / size);
            playing.style.transformOrigin = new TransformOrigin(0f, 0f);
            playing.style.scale = new Scale(Vector2.one * size);
        }

        /// <summary>Tür oder Geisel vor dem Spieler gehen dem Hinweis aufs Nachladen vor.</summary>
        void RefreshPrompt(bool empty)
        {
            var reach = player.interaction;
            string hint = reach != null ? reach.Hint : null;
            var key = Act.Benutzen;
            float progress = reach != null ? reach.Progress : 0f;
            // Mit der Sprengladung in der Hand zählt zuerst, was die Maustaste tut.
            if (Arsenal.Current is Charge charge && charge.Prompt != null)
            {
                hint = charge.Prompt;
                progress = charge.Progress;
                key = Act.Schießen;
            }
            if (hint == null && Game.I.gasMask.Prompt is string mask)
            {
                hint = mask;
                key = Act.Gasmaske;
            }
            if (hint == null && Arsenal.Current is Launcher { Prompt: string action } launcher)
            {
                hint = action;
                key = launcher.PromptKey;
            }
            if (hint == null && !empty && player.motor.CanClimb)
            {
                hint = "Hinüberklettern";
                key = Act.Springen;
            }
            // Erst nach einem Augenblick, damit ein Versehen nicht aufblitzt.
            if (Restarting > 0.12f)
            {
                hint = Game.I.mission != null && Game.I.mission.Homeward ? "Halten: Einsatz abschließen" : "Halten: Einsatz neu starten";
                key = Act.Neustart;
                progress = Restarting;
            }
            bool show = (hint != null || empty) && !DoorCamera.Showing;
            promptMore.style.display = show && reach != null && key == Act.Benutzen && DoorCamera.Offers(reach) ? DisplayStyle.Flex : DisplayStyle.None;
            prompt.EnableInClassList("prompt--on", show);
            promptFill.style.width = Length.Percent(100f * Mathf.Clamp01(progress));
            if (!show) return;
            promptKey.Act = hint != null ? key : Act.Nachladen;
            promptText.text = hint ?? "Nachladen";
        }

        void RefreshMission(float dt)
        {
            var clock = Game.I.clock;
            focus.Set(clock.Charge);
            if (clock.Focus > 0.05f) focusFade.Show(0.6f);
            if (focusLook != null) focusLook.weight = clock.Focus * Game.I.feel.focusLook;

            float fit = player.health != null ? player.health.Value : 1f;
            health.Set(fit);
            if (fit < 0.995f) healthFade.Show(0.6f);
            // Kurz unscharf und blass, danach bleibt nur ein Hauch, solange er angeschlagen ist. Nichts blinkt.
            float shock = player.health != null ? Mathf.Max(player.health.Shock, 0.3f * Mathf.InverseLerp(0.5f, 0.1f, fit)) : 0f;
            hurtWeight = Mathf.SmoothDamp(hurtWeight, shock, ref hurtSpeed, shock > hurtWeight ? 0.03f : 0.16f, Mathf.Infinity, dt + 1e-6f);
            if (hurtLook != null) hurtLook.weight = hurtWeight < 0.01f ? 0f : hurtWeight * Game.I.feel.hurtLook;
            spatter.Refresh(clock.PlayerDelta);
            float dark = (1f - fit) * 0.85f;
            edge.style.opacity = Mathf.MoveTowards(edge.resolvedStyle.opacity, dark, dt * 1.5f);

            var mission = Game.I.mission;
            if (mission == null) return;
            int enemies = mission.EnemiesLeft, hostages = mission.HostagesFree;
            if (enemies != shownEnemies || hostages != shownHostages)
            {
                shownEnemies = enemies;
                shownHostages = hostages;
                enemiesLeft.text = enemies.ToString();
                hostagesFree.text = $"{hostages}/{mission.hostages.Length}";
                goalsFade.Show(GoalTime);
            }
            for (int i = 0; i < objectives.Length; i++)
            {
                string status = mission.Objectives[i].Status;
                if (objectives[i].text == status) continue;
                objectives[i].text = status;
                goalsFade.Show(GoalTime);
            }
            threats.Refresh(mission, player.look.cam.transform);
            leads.Refresh(player.look.cam, MenuOpen || mission.Arriving ? 0f : dt);
        }
    }
}
