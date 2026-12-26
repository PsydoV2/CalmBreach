using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Geisel. Kniet gefesselt, bis der Spieler sie losbindet, steht dann auf und kommt mit (Escort).</summary>
    [DefaultExecutionOrder(5)]
    public sealed class Hostage : Usable
    {
        public const float UntieTime = 1.1f;
        const float RiseTime = 0.9f;

        public TargetDummy dummy;
        public Escort escort;
        [Tooltip("Oberschenkel links, rechts, Unterschenkel links, rechts")] public Transform[] legs;
        public GameObject ropes;

        int[] legIndex, armIndex;
        int chestIndex, headIndex;
        float standing;
        float untied;
        float lastTouch = -10f;
        float nextRustle, nextCough, nextCall;
        int calls;
        static float lastCall;
        float turnSpeed;
        float held, heldSpeed;
        float duck, duckSpeed;
        float headYaw, headYawSpeed;
        Spring shove;

        public bool Free { get; private set; }
        /// <summary>Steht auf eigenen Beinen.</summary>
        public bool Up => Free && standing >= 1f;
        /// <summary>Wird gerade von diesem Gegner bedroht.</summary>
        public Enemy Captor { get; set; }
        public override bool Ready => dummy.Alive && Captor == null && (!Free || Up && escort.Listens);
        public override string UseHint => !Free ? "Halten: Geisel befreien" : escort.Waiting ? "Komm mit" : "Warte hier";
        public override Vector3 UsePoint => dummy.head.position + Vector3.up * 0.1f;
        // Wer mitläuft, soll nicht die Tür verdecken, die man gerade öffnen will.
        public override float Facing => Free ? 0.94f : 0.55f;
        public override float Progress => Free ? 0f : untied / UntieTime;
        public event Action<Hostage> Freed;
        /// <summary>So oft hat sie um Hilfe gerufen.</summary>
        public int Calls => calls;

        const float CallReach = 24f, CallApart = 6f, Found = 5f;

        void Start()
        {
            legIndex = Array.ConvertAll(legs, IndexOf);
            armIndex = Array.ConvertAll(dummy.arms, IndexOf);
            chestIndex = IndexOf(dummy.chest);
            headIndex = IndexOf(dummy.head);
            nextCall = Time.time + UnityEngine.Random.Range(0.4f, 1.1f) * Game.I.feel.hostageCallPause;
            lastCall = -CallApart;
        }

        /// <summary>Ab und zu ein gedämpfter Ruf, solange der Spieler in der Nähe ist und sie noch nicht gefunden hat. Gegner stört das nicht.</summary>
        void CallForHelp()
        {
            var game = Game.I;
            float pause = game.feel.hostageCallPause;
            var lines = game.sounds.voiceHelp;
            if (Free || Captor != null || pause <= 0f || Time.time < nextCall || lines == null || lines.Length < 2 || game.mission == null || game.mission.Training || game.mission.Quiet) return;
            nextCall = Time.time + 1f;
            float away = Vector3.Distance(game.mission.Eye, dummy.head.position);
            if (away > CallReach || Time.time < lastCall + CallApart || away < Found && Sight.Clear(game.mission.Eye, dummy.head.position)) return;
            lastCall = Time.time;
            nextCall = Time.time + pause * UnityEngine.Random.Range(0.75f, 1.5f);
            int person = Mathf.Max(0, Array.IndexOf(game.mission.hostages, this)), voices = lines.Length / 2;
            game.sound.Say(lines[person % voices * 2 + calls++ % 2], game.feel.volumeVoices, person < voices ? 1f : 0.92f, dummy.head.position);
            Shove(transform.forward * 0.12f);
        }

        int IndexOf(Transform bone) => Array.FindIndex(dummy.bones, b => b.transform == bone);

        public override void Use(float seconds)
        {
            if (!Free)
            {
                Untie(seconds);
                return;
            }
            // Nur beim Druck auf die Taste, nicht solange sie gehalten wird
            bool pressed = Time.unscaledTime > lastTouch + 0.15f;
            lastTouch = Time.unscaledTime;
            if (pressed) escort.Toggle();
        }

        public void Untie(float seconds)
        {
            if (Free || !dummy.Alive) return;
            lastTouch = Time.unscaledTime;
            untied += seconds;
            if (Time.time > nextRustle)
            {
                nextRustle = Time.time + 1f;
                Game.I.sound.Play(Game.I.sounds.untie, Game.I.feel.volumeMechanics, 0.05f, dummy.chest.position);
            }
            if (untied < UntieTime) return;
            Free = true;
            ropes.SetActive(false);
            Game.I.sound.Play(Game.I.sounds.freed, Game.I.feel.volumeFeedback, 0f);
            Freed?.Invoke(this);
        }

        /// <summary>Wird auf den Knien langsam in diese Richtung gedreht.</summary>
        public void Turn(float yaw)
        {
            if (Time.deltaTime <= 0f) return;
            transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(transform.eulerAngles.y, yaw, ref turnSpeed, 0.35f, 160f), 0f);
        }

        /// <summary>Bekommt einen Stoß und fängt sich wieder.</summary>
        public void Shove(Vector3 direction) => shove.Push(transform.InverseTransformDirection(Vector3.Cross(direction, Vector3.up)) * 34f, 0.9f);

        void Update()
        {
            if (!dummy.Alive) return;
            float dt = Time.deltaTime;
            if (!Free && Time.unscaledTime > lastTouch + 0.15f) untied = Mathf.MoveTowards(untied, 0f, dt * 2f);
            if (dt <= 0f) return;
            standing = Mathf.MoveTowards(standing, Free ? 1f : 0f, dt / RiseTime);
            held = Mathf.SmoothDamp(held, Captor != null && Captor.Gripping ? 1f : 0f, ref heldSpeed, 0.25f);
            duck = Mathf.SmoothDamp(duck, escort.Ducking ? 1f : 0f, ref duckSpeed, 0.16f);
            shove.Step(0.9f, 0.7f, dt);
            CallForHelp();
            if (Time.time > nextCough)
            {
                nextCough = Time.time + UnityEngine.Random.Range(1.6f, 3f);
                if (SmokeCloud.GasAt(dummy.head.position) > 0.12f)
                {
                    Game.I.sound.Play(Game.I.sounds.cough, Game.I.feel.volumeVoices, 0.08f, dummy.head.position);
                    Shove(-transform.forward * 0.25f);
                }
            }

            // Aufstehen in zwei Schritten: erst ein Fuß vor, dann hoch
            float s = Mathf.SmoothStep(0f, 1f, standing), foot = Mathf.Sin(s * Mathf.PI);
            float shiver = Free ? 0f : Mathf.Sin(Time.time * 2.1f + transform.position.x) * 1.5f;
            float walk = escort.Pace, cover = duck * (1f - 0.75f * walk);
            for (int i = 0; i < 2; i++)
            {
                float swing = escort.Phase + i * Mathf.PI;
                float thigh = Mathf.Lerp(4f, 1f, s) + (i == 0 ? 74f * foot : 6f * foot) + 64f * duck + (Mathf.Sin(swing) * 27f * escort.Heading.z + Mathf.Max(0f, Mathf.Cos(swing)) * 12f * (1f - Mathf.Abs(escort.Heading.z))) * walk;
                float knee = Mathf.Lerp(-93f, -3f, s) - (i == 0 ? 26f * foot : 0f) - 112f * duck - Mathf.Max(0f, Mathf.Cos(swing)) * 42f * walk;
                dummy.Pose[legIndex[i]] = Quaternion.Euler(0f, 0f, -Mathf.Sin(swing) * 15f * walk * escort.Heading.x) * Quaternion.Euler(thigh, 0f, 0f);
                dummy.Pose[legIndex[i + 2]] = Quaternion.Euler(knee, 0f, 0f);
                float inward = i == 0 ? 1f : -1f;
                // Im Gehen schwingen die Arme gegen die Beine, geduckt schützen die Hände den Kopf.
                dummy.Pose[armIndex[i]] = Quaternion.Euler(Mathf.Lerp(-34f, 4f, s) - Mathf.Sin(swing) * 20f * walk + 92f * cover, 0f, inward * (Mathf.Lerp(4f, -5f, s) + 14f * cover));
                dummy.Pose[armIndex[i + 2]] = Quaternion.Euler(Mathf.Lerp(8f, 14f, s) + 10f * walk + 122f * cover, 0f, inward * (Mathf.Lerp(46f, 0f, s) + 22f * cover));
            }
            var push = shove.Value;
            dummy.Pose[chestIndex] = Quaternion.AngleAxis(push.magnitude, push) * Quaternion.Euler(Mathf.Lerp(-9f, 0f, s) - 16f * foot + shiver + 9f * held - 34f * duck - 3f * walk, Mathf.Sin(escort.Phase) * 3.5f * walk, 0f);
            float look = Free && escort.LookAt != Vector3.zero ? Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(Vector3.ProjectOnPlane(escort.LookAt - transform.position, Vector3.up) + transform.forward * 0.01f).eulerAngles.y), -62f, 62f) : 0f;
            headYaw = Mathf.SmoothDamp(headYaw, look, ref headYawSpeed, 0.28f);
            dummy.Pose[headIndex] = Quaternion.Euler(Mathf.Lerp(-16f, 0f, s) + shiver + 12f * held - 8f * duck, headYaw * s, 0f);
            dummy.Drop = Mathf.Lerp(0.42f, 0f, s) + 0.35f * duck + 0.02f * walk * (1f - Mathf.Cos(escort.Phase * 2f));
        }
    }
}
