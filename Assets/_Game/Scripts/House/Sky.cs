using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    public enum Daytime { Tag, Abend, Nacht, Mitternacht }
    public enum Weather { Klar, Regen, Nebel }

    /// <summary>
    /// Tageszeit und Wetter eines Einsatzes. Gebaut ist die Karte für einen klaren Abend, alles andere leitet diese Klasse davon ab:
    /// Sonne, Umgebungslicht, Dunst, Himmel, Lampen und Regen. Nachts ist im Haus der Strom abgestellt, um Mitternacht brennt nur noch
    /// das Notlicht. Sonst lässt sich der Strom draußen am Kasten abschalten (FuseBox).
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class Sky : MonoBehaviour
    {
        public Light sun;
        public Volume mood;
        public Material dome;
        [Tooltip("Leuchtende Lampenteile und Scheiben, die nachts dunkel werden")] public Material[] glowing;
        [Tooltip("Je Eintrag der Ersatz für die Nacht")] public Material[] dimmed;
        [Tooltip("Innenraum, hier ist der Dunst dünner")] public Bounds inside;
        [Tooltip("Fällt nur rund ums Haus")] public ParticleSystem[] rain;
        [Tooltip("Um Mitternacht das Einzige, was drinnen leuchtet")] public Material emergency;
        public Mesh emergencyShape;
        [Tooltip("Sichtbare Lichtbahnen, nur in der Lagerhalle")] public SunShafts shafts;

        struct Air
        {
            public Color Above, Around, Below, Haze, Sun, Top, Horizon;
            public Vector3 Angle;
            public float Power, Lamps;
        }

        Air built;
        bool known;
        Material sky;
        readonly List<(Light light, float power)> lamps = new List<(Light, float)>();
        readonly List<(MeshRenderer visual, Material[] lit)> shades = new List<(MeshRenderer, Material[])>();
        float nearIn, farIn, nearOut, farOut, indoors = -1f;

        public Daytime Time { get; private set; } = Daytime.Abend;
        public Weather Weather { get; private set; } = Weather.Klar;
        /// <summary>0 = hell, 1 = stockdunkel, dort, wo die Kamera gerade ist.</summary>
        public float Darkness => Mathf.Lerp(darkOut, darkIn, Indoors);
        /// <summary>Wie Darkness, aber im Schein eines Notlichts ist es hell.</summary>
        public float Gloom => Darkness * (1f - Lit);
        /// <summary>1 = die Kamera steht mitten im Schein eines Notlichts.</summary>
        public float Lit { get; private set; }
        /// <summary>Strom im Haus. Nachts ist er schon abgestellt.</summary>
        public bool Power => switched && Time != Daytime.Nacht;
        public static bool AtNight(Daytime time) => time >= Daytime.Nacht;

        bool switched = true;
        float darkOut, darkIn, litAt;
        Color above, around, below;
        float gleamOut = 1f, gleamIn = 1f; // Spiegelungen, sonst glänzt Metall im Stockdunkeln
        Color shade = Color.white; // färbt das Umgebungslicht drinnen, wenn der Strom weg ist
        readonly List<Light> islands = new List<Light>();
        readonly List<GameObject> bulbs = new List<GameObject>();
        /// <summary>1 = Kamera ist im Haus, 0 = im Freien.</summary>
        public float Indoors => Mathf.Clamp01(indoors);
        /// <summary>So weit sehen Gegner im Vergleich zu klarer Luft.</summary>
        public float Reach => Weather == Weather.Nebel ? 0.6f : Weather == Weather.Regen ? 0.85f : 1f;

        public static string Describe(Daytime time, Weather weather)
        {
            string when = time switch
            {
                Daytime.Tag => "Helles Licht bis in die Ecken.",
                Daytime.Nacht => "Der Strom ist abgestellt. Im Dunkeln fällst du viel später auf, solange deine Lampe aus ist.",
                Daytime.Mitternacht => "Kein Mond, nur einzelne Notlichter. Ohne Nachtsicht siehst du kaum die Hand vor Augen.",
                _ => "Warmes Lampenlicht, tiefe Sonne."
            };
            if (time != Daytime.Nacht) when += " Draußen am Kasten lässt sich der Strom abschalten.";
            return when + weather switch
            {
                Weather.Regen => " Regen schluckt deine Schritte.",
                Weather.Nebel => " Im Nebel sieht niemand weit.",
                _ => ""
            };
        }

        void Start()
        {
            var game = Game.I;
            var loadout = game.mission.player.arsenal.Loadout ?? LoadoutStore.Load();
            if (Daily.Active is Daily daily) Apply(daily.Time, daily.Weather);
            else Apply(loadout.time, loadout.weather);
            if (Daily.Ruled(Rule.Stromausfall)) Switch(false);
            foreach (var enemy in game.mission.enemies) Equip(enemy);
        }

        /// <summary>Nachts tragen sie Licht.</summary>
        public void Equip(Enemy enemy) => enemy.gun.Carry(darkIn > 0.8f);

        /// <summary>Strom an oder aus. Alle Lampen gehen im selben Moment aus.</summary>
        public void Switch(bool on)
        {
            if (switched == on) return;
            switched = on;
            Apply(Time, Weather);
        }

        void OnDestroy()
        {
            RenderSettings.skybox = null;
            if (sky != null) DestroyImmediate(sky);
        }

        /// <summary>Zurück zum gebauten Zustand, für den Editor nach dem Fotografieren.</summary>
        public void Undo()
        {
            switched = true;
            Apply(Daytime.Abend, Weather.Klar);
            RenderSettings.skybox = null;
            DestroyImmediate(sky);
            mood.profile = null;
            if (shafts != null) shafts.Clear();
            foreach (var system in rain) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void Learn()
        {
            if (known) return;
            known = true;
            built = new Air
            {
                Above = RenderSettings.ambientSkyColor, Around = RenderSettings.ambientEquatorColor, Below = RenderSettings.ambientGroundColor,
                Haze = RenderSettings.fogColor, Sun = sun.color, Power = sun.intensity, Angle = sun.transform.eulerAngles, Lamps = 1f,
                Top = Hex(0x8FA9C8), Horizon = Color.Lerp(RenderSettings.fogColor, Hex(0xFFDCA6), 0.6f)
            };
            foreach (var lamp in GetComponentsInChildren<Light>(true))
                if (lamp != sun && lamp.name != "Feuerschein") lamps.Add((lamp, lamp.intensity));
            foreach (var visual in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                if (visual.sharedMaterials.Any(m => System.Array.IndexOf(glowing, m) >= 0)) shades.Add((visual, visual.sharedMaterials));
        }

        public void Apply(Daytime time, Weather weather)
        {
            Learn();
            Time = time;
            Weather = weather;
            var air = At(time);
            var clouds = 0.36f;
            nearOut = 14f;
            farOut = 120f;
            nearIn = 14f;
            farIn = 120f;
            if (weather == Weather.Regen)
            {
                Overcast(ref air, 0.65f, 0.9f, Hex(0xB9C6D2));
                air.Power *= AtNight(time) ? 0.6f : 0.3f;
                clouds = 0.9f;
                nearOut = 8f;
                farOut = 80f;
            }
            else if (weather == Weather.Nebel)
            {
                Overcast(ref air, 0.55f, 1.02f, Hex(0xD6D9D6));
                air.Power *= 0.4f;
                air.Top = Color.Lerp(air.Top, air.Haze, 0.8f);
                air.Horizon = air.Haze;
                clouds = 0.05f;
                nearOut = 2f;
                farOut = 30f;
                nearIn = 7f;
                farIn = 75f;
            }
            darkOut = AtNight(time) ? 1f : time == Daytime.Abend && weather != Weather.Klar ? 0.25f : time == Daytime.Abend ? 0.1f : 0f;
            darkIn = switched || AtNight(time) ? darkOut : time == Daytime.Abend ? 0.78f : 0.4f;
            shade = switched || time == Daytime.Nacht ? Color.white : time == Daytime.Tag ? new Color(0.5f, 0.54f, 0.62f) : time == Daytime.Abend ? new Color(0.17f, 0.21f, 0.32f) : new Color(0.32f, 0.36f, 0.45f);
            gleamOut = time == Daytime.Mitternacht ? 0.12f : time == Daytime.Nacht ? 0.4f : 1f;
            gleamIn = switched || time == Daytime.Nacht ? gleamOut : gleamOut * 0.3f;
            if (!Power) air.Lamps = 0f;

            sun.transform.rotation = Quaternion.Euler(air.Angle);
            sun.color = air.Sun;
            sun.intensity = air.Power;
            above = air.Above;
            around = air.Around;
            below = air.Below;
            RenderSettings.fogColor = air.Haze;
            bool midnight = time == Daytime.Mitternacht;
            if (midnight && islands.Count == 0) FindIslands();
            foreach (var (light, power) in lamps)
            {
                light.intensity = power * air.Lamps;
                light.enabled = air.Lamps > 0f && (!midnight || islands.Contains(light));
            }
            ShowBulbs(midnight && Power);
            Lit = 0f;
            litAt = 0f;
            foreach (var (visual, lit) in shades)
                if (visual != null) visual.sharedMaterials = air.Lamps > 0f && !midnight ? lit : lit.Select(Dim).ToArray();
            if (mood.profile.TryGet<WhiteBalance>(out var balance)) balance.temperature.Override(AtNight(time) ? -4f : time == Daytime.Tag ? 2f : 6f);

            if (sky == null) sky = new Material(dome);
            bool night = AtNight(time), clear = weather == Weather.Klar;
            sky.SetColor("_Top", air.Top);
            sky.SetColor("_Horizon", air.Horizon);
            sky.SetColor("_DiscColor", night ? Hex(0xE8EEFF) : air.Sun * 1.6f);
            sky.SetVector("_DiscDir", -sun.transform.forward);
            sky.SetFloat("_DiscSize", clear && !midnight ? night ? 1.9f : 2.3f : 0f);
            sky.SetFloat("_Halo", midnight ? 0f : clear ? night ? 0.22f : 0.4f : 0.05f);
            sky.SetFloat("_Stars", night && clear ? 1f : 0f);
            sky.SetFloat("_Clouds", clouds);
            sky.SetColor("_CloudColor", Color.Lerp(air.Horizon, clear ? night ? Hex(0x2B3B60) : Color.white : air.Top, 0.6f));
            RenderSettings.skybox = sky;
            var cam = Camera.main;
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;

            var drop = Color.Lerp(air.Haze, Color.white, night ? 0.12f : 0.45f);
            foreach (var system in rain)
            {
                var main = system.main;
                main.startColor = drop;
                if (weather == Weather.Regen) system.Play();
                else system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (shafts != null) shafts.Show(sun, weather);
            if (mood.profile.TryGet<LightHaze>(out var haze)) haze.density.Override(weather == Weather.Nebel ? 0.022f : weather == Weather.Regen ? 0.01f : night ? 0.009f : time == Daytime.Tag ? 0.004f : 0.007f);
            indoors = -1f;
            Update();
            if (TryGetComponent<Radiance>(out var radiance)) radiance.Capture();
        }

        Material Dim(Material lit)
        {
            int index = System.Array.IndexOf(glowing, lit);
            return index < 0 ? lit : dimmed[index];
        }

        Air At(Daytime time)
        {
            var air = built;
            if (time == Daytime.Tag)
            {
                air.Angle = new Vector3(52f, built.Angle.y + 22f, 0f);
                air.Sun = Hex(0xFFF4E2);
                air.Power = 1.75f;
                air.Above = Hex(0xC6D6EA);
                air.Around = Hex(0xCFC7B6);
                air.Below = Hex(0x8A7A66);
                air.Haze = Hex(0xD3E3EA);
                air.Top = Hex(0x4F93D6);
                air.Horizon = Hex(0xD9EAF0);
                air.Lamps = 0.45f;
            }
            else if (time == Daytime.Nacht)
            {
                air.Angle = new Vector3(38f, built.Angle.y - 58f, 0f);
                air.Sun = Hex(0xA8C2F4);
                air.Power = 0.75f;
                air.Above = Hex(0x33436B);
                air.Around = Hex(0x27324F);
                air.Below = Hex(0x1A2032);
                air.Haze = Hex(0x1C2843);
                air.Top = Hex(0x0B1328);
                air.Horizon = Hex(0x2A3A5E);
                air.Lamps = 0f;
            }
            else if (time == Daytime.Mitternacht)
            {
                // Neumond: Nur die Sterne geben noch einen Hauch Licht.
                air.Angle = new Vector3(62f, built.Angle.y - 58f, 0f);
                air.Sun = Hex(0x8FA6DC);
                air.Power = 0.07f;
                air.Above = Hex(0x090D19);
                air.Around = Hex(0x070A13);
                air.Below = Hex(0x04060B);
                air.Haze = Hex(0x070A13);
                air.Top = Hex(0x04060D);
                air.Horizon = Hex(0x0B101D);
                air.Lamps = 0.55f;
            }
            return air;
        }

        // --- Notlicht -------------------------------------------------------------

        const float IslandGap = 7.5f;

        /// <summary>Wenige Lampen, weit genug auseinander, dass dazwischen Dunkelheit bleibt. Immer dieselben.</summary>
        void FindIslands()
        {
            float Dice(Vector3 p) => Mathf.Repeat(Mathf.Sin(p.x * 12.99f + p.z * 78.23f + p.y * 3.7f) * 437.58f, 1f);
            // Deckenlampen zuerst: Unter ihnen steht das Notlicht an der Decke, wo es hingehört.
            bool Low(Vector3 p) => Physics.Raycast(p, Vector3.down, 1.75f, WallMask, QueryTriggerInteraction.Ignore);
            foreach (var (light, _) in lamps.OrderBy(l => (Low(l.light.transform.position) ? 1f : 0f) + Dice(l.light.transform.position)))
            {
                var at = light.transform.position;
                if (!light.gameObject.activeInHierarchy || !inside.Contains(at)) continue;
                if (islands.All(i => Mathf.Abs(i.transform.position.y - at.y) > 2f || Vector3.Distance(i.transform.position, at) > IslandGap)) islands.Add(light);
            }
        }

        void ShowBulbs(bool on)
        {
            foreach (var old in bulbs) DestroyImmediate(old);
            bulbs.Clear();
            if (!on || emergencyShape == null) return;
            foreach (var light in islands)
            {
                var at = light.transform.position;
                var bulb = new GameObject("Notlicht");
                bulb.transform.position = Physics.Raycast(at + Vector3.right * 0.45f, Vector3.up, out var ceiling, 1.4f, WallMask, QueryTriggerInteraction.Ignore) ? ceiling.point + Vector3.down * 0.02f : at;
                bulb.AddComponent<MeshFilter>().sharedMesh = emergencyShape;
                bulb.AddComponent<MeshRenderer>().sharedMaterial = emergency;
                bulbs.Add(bulb);
            }
        }

        /// <summary>Steht der Spieler im Schein eines Notlichts?</summary>
        void Measure(Vector3 at)
        {
            float most = 0f;
            foreach (var light in islands)
            {
                var way = light.transform.position - at;
                float here = Mathf.Clamp01(1.25f - way.magnitude / Mathf.Min(5.5f, light.range * 0.7f));
                if (here > most && !Physics.Linecast(at, light.transform.position, WallMask, QueryTriggerInteraction.Ignore)) most = here;
            }
            Lit = Mathf.Min(1f, most * 1.4f);
        }

        const int WallMask = Layers.ShotMask & ~(1 << Layers.Target);

        static void Overcast(ref Air air, float gray, float bright, Color tint)
        {
            Color Dull(Color c) => Color.Lerp(c, tint * c.grayscale, gray) * bright;
            air.Above = Dull(air.Above);
            air.Around = Dull(air.Around);
            air.Below = Dull(air.Below);
            air.Haze = Dull(air.Haze);
            air.Sun = Color.Lerp(air.Sun, tint, gray * 0.6f);
            air.Top = Dull(Color.Lerp(air.Top, air.Horizon, 0.35f));
            air.Horizon = Dull(air.Horizon);
        }

        void Update()
        {
            var cam = DoorCamera.Showing ? DoorCamera.Eye : Camera.main;
            if (bulbs.Count > 0 && cam != null && UnityEngine.Time.time >= litAt)
            {
                litAt = UnityEngine.Time.time + 0.12f;
                Measure(cam.transform.position);
            }
            // Der Lichtnebel zeigt die Bahnen echter, das gemalte Netz ist nur noch für schwache Grafikkarten da.
            if (shafts != null) shafts.Painted = Screenwork.Detail == Quality.Niedrig;
            float target = cam != null && inside.Contains(cam.transform.position) ? 1f : 0f;
            float next = indoors < 0f ? target : Mathf.MoveTowards(indoors, target, UnityEngine.Time.unscaledDeltaTime * 1.4f);
            if (next == indoors) return;
            indoors = next;
            var tint = Color.Lerp(Color.white, shade, indoors);
            RenderSettings.ambientSkyColor = above * tint;
            RenderSettings.ambientEquatorColor = around * tint;
            RenderSettings.ambientGroundColor = below * tint;
            RenderSettings.reflectionIntensity = Mathf.Lerp(gleamOut, gleamIn, indoors);
            RenderSettings.fogStartDistance = Mathf.Lerp(nearOut, nearIn, indoors);
            RenderSettings.fogEndDistance = Mathf.Lerp(farOut, farIn, indoors);
        }

        /// <summary>Faktor auf die Zeit bis zum Bemerken. Dunkelheit verbirgt, die eigene Lampe verrät.</summary>
        public float Concealment(float distance, bool lampOn)
        {
            float dark = lampOn ? 1f : Mathf.Lerp(1f, 1f + 1.8f * Mathf.Clamp01((distance - 1.5f) / 6f), Gloom);
            return dark * (Weather == Weather.Nebel ? Mathf.Lerp(1f, 1.7f, (distance - 4f) / 8f) : 1f);
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
