using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CalmBreach
{
    public enum Daytime { Tag, Abend, Nacht }
    public enum Weather { Klar, Regen, Nebel }

    /// <summary>
    /// Tageszeit und Wetter eines Einsatzes. Gebaut ist die Karte für einen klaren Abend, alles andere leitet diese Klasse davon ab:
    /// Sonne, Umgebungslicht, Dunst, Himmel, Lampen und Regen. Nachts ist im Haus der Strom abgestellt.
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
        /// <summary>0 = hell, 1 = stockdunkel.</summary>
        public float Darkness { get; private set; }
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
                _ => "Warmes Lampenlicht, tiefe Sonne."
            };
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
            Apply(loadout.time, loadout.weather);
            foreach (var enemy in game.mission.enemies) Equip(enemy);
        }

        /// <summary>Nachts tragen sie Licht.</summary>
        public void Equip(Enemy enemy) => enemy.gun.Carry(Darkness > 0.8f);

        void OnDestroy()
        {
            RenderSettings.skybox = null;
            if (sky != null) DestroyImmediate(sky);
        }

        /// <summary>Zurück zum gebauten Zustand, für den Editor nach dem Fotografieren.</summary>
        public void Undo()
        {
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
                air.Power *= time == Daytime.Nacht ? 0.6f : 0.3f;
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
            Darkness = time == Daytime.Nacht ? 1f : time == Daytime.Abend && weather != Weather.Klar ? 0.25f : time == Daytime.Abend ? 0.1f : 0f;

            sun.transform.rotation = Quaternion.Euler(air.Angle);
            sun.color = air.Sun;
            sun.intensity = air.Power;
            RenderSettings.ambientSkyColor = air.Above;
            RenderSettings.ambientEquatorColor = air.Around;
            RenderSettings.ambientGroundColor = air.Below;
            RenderSettings.fogColor = air.Haze;
            foreach (var (light, power) in lamps)
            {
                light.intensity = power * air.Lamps;
                light.enabled = air.Lamps > 0f;
            }
            foreach (var (visual, lit) in shades)
                if (visual != null) visual.sharedMaterials = air.Lamps > 0f ? lit : lit.Select(Dim).ToArray();
            if (mood.profile.TryGet<WhiteBalance>(out var balance)) balance.temperature.Override(time == Daytime.Nacht ? -4f : time == Daytime.Tag ? 2f : 6f);

            if (sky == null) sky = new Material(dome);
            bool night = time == Daytime.Nacht, clear = weather == Weather.Klar;
            sky.SetColor("_Top", air.Top);
            sky.SetColor("_Horizon", air.Horizon);
            sky.SetColor("_DiscColor", night ? Hex(0xE8EEFF) : air.Sun * 1.6f);
            sky.SetVector("_DiscDir", -sun.transform.forward);
            sky.SetFloat("_DiscSize", clear ? night ? 1.9f : 2.3f : 0f);
            sky.SetFloat("_Halo", clear ? night ? 0.22f : 0.4f : 0.05f);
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
            indoors = -1f;
            Update();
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
            return air;
        }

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
            float target = cam != null && inside.Contains(cam.transform.position) ? 1f : 0f;
            float next = indoors < 0f ? target : Mathf.MoveTowards(indoors, target, UnityEngine.Time.unscaledDeltaTime * 1.4f);
            if (next == indoors) return;
            indoors = next;
            RenderSettings.fogStartDistance = Mathf.Lerp(nearOut, nearIn, indoors);
            RenderSettings.fogEndDistance = Mathf.Lerp(farOut, farIn, indoors);
        }

        /// <summary>Faktor auf die Zeit bis zum Bemerken. Dunkelheit verbirgt, die eigene Lampe verrät.</summary>
        public float Concealment(float distance, bool lampOn)
        {
            float dark = lampOn ? 1f : Mathf.Lerp(1f, 1f + 1.8f * Mathf.Clamp01((distance - 1.5f) / 6f), Darkness);
            return dark * (Weather == Weather.Nebel ? Mathf.Lerp(1f, 1.7f, (distance - 4f) / 8f) : 1f);
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
