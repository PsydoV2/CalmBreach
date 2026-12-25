#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CalmBreach.Tests
{
    /// <summary>
    /// Nimmt für die Shop-Seite echte Szenen aus dem laufenden Spiel auf: Bild für Bild mit Oberfläche und Ton. Blick und Beine führt ein Drehbuch statt Maus und Tastatur.
    /// Der Ordner kommt aus der Umgebungsvariablen CALM_FILM, geschnitten wird mit FilmCut.
    /// </summary>
    public abstract class FilmFixture : MenuFixture
    {
        protected const int Wide = 1920, High = 1080, Fps = 60;
        const string Blend = "Shader \"Hidden/Film\" { Properties { _MainTex(\"\", 2D) = \"black\" {} } SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha CGPROGRAM\n#pragma vertex vert_img\n#pragma fragment frag\n#include \"UnityCG.cginc\"\nsampler2D _MainTex; fixed4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv); } ENDCG } } }";

        public static string Folder => Environment.GetEnvironmentVariable("CALM_FILM") is { Length: > 0 } given ? given : "TestResults/Film";

        static readonly FieldInfo Pitch = typeof(PlayerLook).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance), Yaw = typeof(PlayerLook).GetField("yaw", BindingFlags.NonPublic | BindingFlags.Instance);

        RenderTexture world, ui, mixed;
        Material blend;
        PanelSettings panel;
        string clip;
        int frame;
        bool filming;
        readonly List<float> sound = new List<float>();
        readonly SortedDictionary<int, Color32[]> sheet = new SortedDictionary<int, Color32[]>();
        readonly List<Task> writing = new List<Task>();
        float begun, late;

        /// <summary>Wohin der Blick will, und wie träge er folgt.</summary>
        protected Func<Vector3> Gaze;
        protected float Ease = 0.2f;
        /// <summary>Weg in x und z. Die Füße laufen ihn ab, egal wohin der Blick geht.</summary>
        protected readonly Queue<Vector2> Way = new Queue<Vector2>();
        protected float Pace = 1f;
        protected bool Sprint, Sneak, Fire, Hands;
        bool fired;
        float yawSpeed, pitchSpeed;

        protected static Vector3 At(float x, float y, float z) => new Vector3(x, y, z);
        protected void Watch(float x, float y, float z, float ease = 0.2f) => Watch(() => new Vector3(x, y, z), ease);
        protected void Watch(TargetDummy dummy, float ease = 0.12f) => Watch(() => dummy.chest.position + Vector3.up * 0.16f, ease);
        protected void Watch(Func<Vector3> at, float ease) { Gaze = at; Ease = ease; }
        protected void Go(params float[] xz) { Way.Clear(); for (int i = 0; i < xz.Length; i += 2) Way.Enqueue(new Vector2(xz[i], xz[i + 1])); }

        protected void Place(float x, float z, Vector3 look, float floor = 0f)
        {
            Player.motor.Held = true;
            Player.transform.position = new Vector3(x, floor + 0.05f, z);
            Physics.SyncTransforms();
            Player.motor.Held = false;
            Look.LookAt(look);
            Gaze = () => look;
        }

        protected void Equip(string primary, SpecialKind special = SpecialKind.Türschrotflinte, params string[] parts)
        {
            Arsenal.Loadout.primary = primary;
            Arsenal.Loadout.special = special;
            var data = Arsenal.primaries.First(p => p.data.name == primary).data;
            foreach (var part in data.attachments.Where(a => parts.Contains(a.name))) Loadout.Choose(data, Arsenal.Loadout.PartsOf(data), part);
            Arsenal.Apply(Arsenal.Loadout);
            Weapon = Arsenal.primary;
        }

        /// <summary>Lässt nur die Genannten im Haus und stellt sie auf.</summary>
        protected Enemy[] Cast(params (float x, float z, float yaw)[] spots)
        {
            var cast = Mission.enemies.Where(e => e.body.shield == null).Take(spots.Length).ToArray();
            foreach (var other in Mission.enemies) other.gameObject.SetActive(cast.Contains(other));
            for (int i = 0; i < cast.Length; i++)
            {
                cast[i].patrol = new Transform[0];
                cast[i].Post(new Vector3(spots[i].x, 0f, spots[i].z), spots[i].yaw);
            }
            return cast;
        }

        protected IEnumerator Open(Daytime time = Daytime.Abend, Weather weather = Weather.Klar, bool arrive = false, string scene = null)
        {
            if (arrive || scene != null)
            {
                LoadoutStore.Save(new Loadout { time = time, weather = weather });
                Mission.Arrive = arrive;
                SceneManager.LoadScene(scene ?? Scene);
                yield return null;
                yield return null;
                Find();
            }
            else if (Mission != null) Mission.sky.Apply(time, weather);
            Settings.Speak(Environment.GetEnvironmentVariable("CALM_SPRACHE") == "de" ? Tongue.Deutsch : Tongue.English);
            Feel.lookSmoothing = 0f;
        }

        protected void Roll(string name)
        {
            clip = name;
            frame = 0;
            string to = Path.Combine(Folder, clip);
            if (Directory.Exists(to)) foreach (string old in Directory.GetFiles(to, "f*.jpg")) File.Delete(old);
            Directory.CreateDirectory(to);
            world = Target(Wide * 2, High * 2, 24);
            ui = Target(Wide, High, 24);
            mixed = Target(Wide, High, 0);
            blend = new Material(ShaderUtil.CreateShaderAsset(Blend, true));
            panel = Hud.GetComponent<UIDocument>().panelSettings;
            panel.targetTexture = ui;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            sound.Clear();
            Time.captureFramerate = Fps;
            AudioRenderer.Start();
            filming = true;
            begun = Time.realtimeSinceStartup;
            late = 0f;
        }

        static RenderTexture Target(int width, int height, int depth)
        {
            var target = new RenderTexture(width, height, depth, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Bilinear };
            target.Create();
            return target;
        }

        protected IEnumerator Take(float seconds) { for (int i = Mathf.RoundToInt(seconds * Fps); i > 0; i--) yield return Step(); }

        protected IEnumerator TakeUntil(Func<bool> done, float most) { for (int i = Mathf.RoundToInt(most * Fps); i > 0 && !done(); i--) yield return Step(); }

        /// <summary>Kurze Feuerstöße auf einen Gegner, bis er liegt.</summary>
        protected IEnumerator Drop(TargetDummy dummy, int burst = 2, float gap = 0.16f, int most = 5)
        {
            for (int round = 0; round < most && dummy.Alive; round++)
            {
                int from = Weapon.Ammo;
                Fire = true;
                yield return TakeUntil(() => Weapon.Ammo <= from - burst || !dummy.Alive, 0.5f);
                Fire = false;
                yield return Take(gap);
            }
        }

        protected IEnumerator Step()
        {
            Drive();
            yield return null;
            if (DoorCamera.Eye.targetTexture != world) DoorCamera.Eye.targetTexture = world;
            if (!filming) yield break;
            Graphics.Blit(world, mixed);
            Graphics.Blit(ui, mixed, blend);
            int number = ++frame;
            string path = Path.Combine(Folder, clip, $"f{number:0000}.jpg");
            AsyncGPUReadback.Request(mixed, 0, TextureFormat.RGBA32, done =>
            {
                var data = done.GetData<byte>().ToArray();
                if (number % 24 == 2) Keep(number, data);
                writing.Add(Task.Run(() => File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(data, GraphicsFormat.R8G8B8A8_SRGB, Wide, High, 0, 96))));
            });
            writing.RemoveAll(w => w.IsCompletedSuccessfully);
            while (writing.Count > 48) Task.WaitAny(writing.ToArray());
            using var part = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * 2, Allocator.Temp);
            AudioRenderer.Render(part);
            sound.AddRange(part);
            // Oberfläche und Fokus richten sich nach der echten Zeit, deshalb dauert jedes Bild auch wirklich so lange.
            float due = begun + frame / (float)Fps;
            late = Mathf.Max(late, Time.realtimeSinceStartup - due);
            while (Time.realtimeSinceStartup < due) Thread.SpinWait(200);
        }

        void Drive()
        {
            float dt = Game.I.clock.PlayerDelta;
            if (Gaze != null && dt > 0f)
            {
                var way = Gaze() - Look.cam.transform.position;
                float yaw = (float)Yaw.GetValue(Look), pitch = (float)Pitch.GetValue(Look), t = Time.time * 0.55f;
                float toYaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + (Mathf.PerlinNoise(t, 3f) - 0.5f) * 0.5f, toPitch = Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg + (Mathf.PerlinNoise(9f, t) - 0.5f) * 0.4f;
                var turn = new Vector2(Mathf.SmoothDampAngle(yaw, toYaw, ref yawSpeed, Ease, 1000f, dt) - yaw, Mathf.SmoothDamp(pitch, toPitch, ref pitchSpeed, Ease, 1000f, dt) - pitch);
                Look.AddTurn(turn / Mathf.Lerp(1f, Feel.aimSensitivity * Arsenal.Zoom, Arsenal.AimBlend));
            }
            var move = Vector2.zero;
            if (Way.Count > 0)
            {
                var here = Player.transform.position;
                var left = Way.Peek() - new Vector2(here.x, here.z);
                if (left.magnitude < 0.14f) Way.Dequeue();
                else
                {
                    var local = Player.transform.InverseTransformDirection(new Vector3(left.x, 0f, left.y).normalized);
                    move = new Vector2(local.x, local.z) * (Way.Count == 1 ? Mathf.Clamp01(left.magnitude * 2.4f + 0.15f) : 1f) * Pace;
                }
            }
            if (Mission == null || !Mission.Arriving) Player.motor.SetInput(move, Sprint, Sneak, false);
            Arsenal.Current.SetTrigger(Fire, Fire && !fired);
            fired = Fire;
            Player.interaction.SetInput(Hands);
        }

        /// <summary>Merkt sich ein kleines Bild für den Übersichtsbogen.</summary>
        void Keep(int number, byte[] all)
        {
            var small = new Color32[Wide / 4 * High / 4];
            for (int y = 0; y < High / 4; y++)
                for (int x = 0; x < Wide / 4; x++)
                {
                    int at = (y * 4 * Wide + x * 4) * 4;
                    small[y * Wide / 4 + x] = new Color32(all[at], all[at + 1], all[at + 2], 255);
                }
            sheet[number] = small;
        }

        protected IEnumerator Cut()
        {
            AsyncGPUReadback.WaitAllRequests();
            Task.WaitAll(writing.ToArray());
            Stop();
            using (var writer = new BinaryWriter(File.Create(Path.Combine(Folder, clip, "ton.raw")))) foreach (float sample in sound) writer.Write(sample);
            const int w = Wide / 4, h = High / 4;
            int rows = (sheet.Count + 3) / 4;
            var page = new Texture2D(Wide, rows * h, TextureFormat.RGB24, false);
            int at = 0;
            foreach (var small in sheet.Values) { page.SetPixels32(at % 4 * w, (rows - 1 - at / 4) * h, w, h, small); at++; }
            File.WriteAllBytes($"TestResults/film_{clip}.png", page.EncodeToPNG());
            Debug.Log($"Film {clip}: {frame} Bilder, Ton {sound.Count / 2f / AudioSettings.outputSampleRate:0.00}s bei {AudioSettings.outputSampleRate}, Rückstand {late:0.00}s");
            sheet.Clear();
            yield return null;
        }

        [TearDown]
        public void Stop()
        {
            if (!filming) return;
            filming = false;
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            panel.targetTexture = null;
            panel.clearColor = false;
            if (DoorCamera.Eye != null) DoorCamera.Eye.targetTexture = null;
        }
    }
}
#endif
