using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Anflug und Abseilen zu Beginn eines Einsatzes. Umsehen geht dabei frei, Leertaste oder Klick setzt sofort am Boden ab.
    /// Läuft nur beim Start aus der Einsatzauswahl, nicht beim Neustart.
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public sealed class Insertion : MonoBehaviour
    {
        const float FlyTime = 3.2f, StepTime = 0.7f, SlideTime = 1.9f, LeaveTime = 7f;
        const float Hover = 11.5f;
        const float SeatHeight = 1.12f;

        static readonly Vector3 Approach = new Vector3(-52f, 11f, -15f);
        static readonly Vector3 Departure = new Vector3(60f, 24f, -22f);

        [Tooltip("Nase entlang +Z, die Tür des Spielers liegt links")] public Transform heli;
        public Transform rotor, tailRotor;
        [Tooltip("Hängt am Ausleger, wird in Y gestreckt")] public Transform rope;
        [Tooltip("Handschuhe am Seil")] public Transform grip;
        public ParticleSystem dust;
        [Tooltip("Dorthin schaut der Spieler zu Beginn")] public Vector3 target;

        PlayerController player;
        Vector3 ground, hover;
        AudioSource sound;
        AudioLowPassFilter tone;
        float clock;
        float left = -1f;
        Vector3 leaveFrom;
        Quaternion leaveTurn;
        bool sliding;
        Vector2 guide;

        /// <summary>Der Spieler ist noch nicht am Boden.</summary>
        public bool Active { get; private set; }
        /// <summary>Vergangene Zeit seit Beginn des Anflugs.</summary>
        public float Clock => clock;
        /// <summary>Der Heli ist noch zu sehen.</summary>
        public bool Flying => heli.gameObject.activeSelf;

        void Start()
        {
            player = Game.I.mission.player;
            Active = Mission.Arrive && !Game.I.mission.OnFoot;
            Mission.Arrive = false;
            heli.gameObject.SetActive(Active);
            rope.gameObject.SetActive(false);
            grip.gameObject.SetActive(false);
            if (!Active) return;

            ground = player.transform.position;
            // Der Ausleger der linken Tür steht über dem Seil, das Seil hängt eine Armlänge vor dem Spieler.
            hover = ground + new Vector3(0f, Hover, -1.55f);
            dust.transform.position = ground + Vector3.up * 0.12f;
            player.motor.Held = true;
            player.arsenal.Stowed = true;
            sound = Game.I.sound.Loop(Game.I.sounds.rotor, out tone);
            sound.spatialBlend = 0.75f;
            sound.minDistance = 500f;
            sound.maxDistance = 1000f;
            sound.Play();
            Fly(0f);
            player.look.LookAt(target);
            guide = Toward(target);
        }

        /// <summary>Sofort absetzen.</summary>
        public void Skip()
        {
            if (Active) Land(0.5f);
        }

        void Update()
        {
            if (!Flying) return;
            // Ein Hänger direkt nach dem Laden soll nichts vom Anflug verschlucken.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            rotor.Rotate(0f, 2300f * dt, 0f, Space.Self);
            tailRotor.Rotate(2900f * dt, 0f, 0f, Space.Self);
            if (Active && !Game.I.hud.MenuOpen)
            {
                clock += dt;
                if (clock < FlyTime) Fly(clock / FlyTime);
                else if (clock < FlyTime + StepTime) StepOut((clock - FlyTime) / StepTime);
                else if (clock < FlyTime + StepTime + SlideTime) Slide((clock - FlyTime - StepTime) / SlideTime);
                else Land(1f);
            }
            if (left >= 0f) Leave(dt);
            Listen();
        }

        void Fly(float t)
        {
            float rest = Mathf.Pow(1f - t, 2.1f);
            heli.position = hover + Vector3.Scale(Approach, new Vector3(rest, Mathf.SmoothStep(0f, 1f, rest), rest)) + Drift(Time.time) * t;
            // Zum Bremsen hebt sich die Nase.
            heli.rotation = Quaternion.Euler(Mathf.Lerp(7f, 0f, t) - 11f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.6f - 0.6f)), 90f, -5f * rest);
            Eye(heli.TransformPoint(new Vector3(-0.95f, SeatHeight, 0f)));
        }

        void StepOut(float t)
        {
            Float();
            rope.gameObject.SetActive(true);
            Stretch(Mathf.Clamp01(t * 1.5f));
            float s = Mathf.SmoothStep(0f, 1f, t);
            Eye(Vector3.Lerp(heli.TransformPoint(new Vector3(-0.95f, SeatHeight, 0f)), Hanging, s));
            Hold(t > 0.45f);
        }

        void Slide(float t)
        {
            if (!sliding)
            {
                sliding = true;
                Game.I.sound.Play(Game.I.sounds.ropeSlide, Game.I.feel.volumeMechanics, 0.03f, null, 0.3f);
            }
            Float();
            Stretch(1f);
            // Erst fallen lassen, dann mit den Handschuhen bremsen
            float s = t < 0.6f ? 0.74f * Mathf.Pow(t / 0.6f, 1.7f) : Mathf.Lerp(0.74f, 1f, 1f - Mathf.Pow(1f - (t - 0.6f) / 0.4f, 1.7f));
            Eye(Vector3.Lerp(Hanging, ground + Vector3.up * player.motor.EyeHeight, s));
            Hold(true);
            if (t > 0.35f && !dust.isPlaying) dust.Play();
        }

        void Land(float weight)
        {
            Active = false;
            player.transform.position = ground;
            Steer();
            Physics.SyncTransforms();
            player.motor.Held = false;
            player.arsenal.Stowed = false;
            grip.gameObject.SetActive(false);
            Game.I.sound.Play(Game.I.sounds.land, Game.I.feel.volumeMechanics * weight, 0.04f, null, 0.8f);
            player.look.Shake(0.22f * weight);
            left = 0f;
            leaveFrom = heli.position;
            leaveTurn = heli.rotation;
        }

        void Leave(float dt)
        {
            left += dt;
            float t = left / LeaveTime;
            if (rope.gameObject.activeSelf)
            {
                Stretch(1f - Mathf.Clamp01(left / 1.1f));
                if (left > 1.1f) rope.gameObject.SetActive(false);
            }
            if (left > 1.4f) dust.Stop();
            float away = Mathf.Pow(Mathf.Clamp01((t - 0.08f) / 0.92f), 1.9f);
            heli.position = leaveFrom + Departure * away + Vector3.up * (2.5f * Mathf.SmoothStep(0f, 1f, t * 3f));
            heli.rotation = Quaternion.Slerp(leaveTurn, Quaternion.Euler(13f, 112f, -9f), Mathf.SmoothStep(0f, 1f, t * 2.2f));
            if (t < 1f) return;
            sound.Stop();
            heli.gameObject.SetActive(false);
        }

        void Float()
        {
            heli.position = hover + Drift(Time.time);
            heli.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 0.8f, 90f, Mathf.Sin(Time.time * 0.9f) * 0.9f);
        }

        /// <summary>Leichtes Schwanken in der Luft.</summary>
        static Vector3 Drift(float time) => new Vector3(Mathf.Sin(time * 0.8f) * 0.06f, Mathf.Sin(time * 1.4f) * 0.05f, Mathf.Sin(time * 0.6f) * 0.04f);

        Vector3 Hanging => ground + Vector3.up * (Hover + 0.55f);
        Vector3 RopeFoot => ground + Vector3.forward * 0.42f;

        void Eye(Vector3 at)
        {
            player.transform.position = at - Vector3.up * player.motor.EyeHeight;
            Steer();
        }

        /// <summary>Hält das Gebäude im Blick. Eigenes Umsehen kommt obendrauf.</summary>
        void Steer()
        {
            var now = Toward(target);
            player.look.Turn(Mathf.DeltaAngle(guide.x, now.x), now.y - guide.y);
            guide = now;
        }

        Vector2 Toward(Vector3 point)
        {
            var dir = point - player.transform.position - Vector3.up * player.motor.EyeHeight;
            return new Vector2(Mathf.Atan2(dir.x, dir.z), Mathf.Asin(dir.normalized.y)) * Mathf.Rad2Deg;
        }

        /// <summary>Wirft das Seil aus oder holt es ein. 1 = reicht bis zum Boden.</summary>
        void Stretch(float amount)
        {
            float top = heli.position.y + 1.72f;
            // Solange der Spieler daran hängt, bleibt es genau zwischen den Handschuhen.
            var drag = left < 0f ? Vector3.zero : heli.position - leaveFrom;
            rope.position = new Vector3(RopeFoot.x + drag.x, top, RopeFoot.z + drag.z);
            rope.localScale = new Vector3(1f, Mathf.Max(0.01f, (top - ground.y) * amount), 1f);
        }

        void Hold(bool on)
        {
            grip.gameObject.SetActive(on);
            grip.position = new Vector3(RopeFoot.x, player.transform.position.y + player.motor.EyeHeight - 0.08f, RopeFoot.z);
        }

        /// <summary>Im Helm und in der Kabine klingt der Rotor dumpf, mit der Entfernung wird er leiser.</summary>
        void Listen()
        {
            float distance = Vector3.Distance(heli.position, player.look.cam.transform.position);
            float fade = left < 0f ? Mathf.Clamp01(clock / 0.5f) : 1f - Mathf.SmoothStep(0f, 1f, (left / LeaveTime - 0.55f) / 0.45f);
            sound.transform.position = heli.position + Vector3.up * 2f;
            sound.volume = Game.I.feel.volumeMechanics * 1.2f * fade / (1f + distance / 13f);
            sound.pitch = AudioDirector.Slowdown;
            tone.cutoffFrequency = Mathf.Lerp(2600f, 600f, distance / 60f);
        }
    }
}
