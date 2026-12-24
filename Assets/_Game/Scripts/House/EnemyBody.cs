using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Körperhaltung eines Gegners: Gehen, Knien, Hocken, Zielen, eine Geisel festhalten, Aufgeben. Beine und Rumpf laufen über die Haltung der Zielpuppe,
    /// die Arme greifen danach an die Waffe. Die Puppe schaut entlang -Z, dieser Körper entlang +Z.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class EnemyBody : MonoBehaviour
    {
        // Je Haltung stehend, kniend, hockend: Oberschenkel und Knie rechts, dann links, Rumpfneigung, Beckenhöhe nach unten
        static readonly float[] Stand = { 3f, -5f, 3f, -5f, 0f, 0f };
        static readonly float[] Knee = { 6f, -96f, 84f, -84f, -6f, 0.36f };
        static readonly float[] Squat = { 74f, -148f, 82f, -150f, -30f, 0.62f };
        static readonly float[] Yield = { 4f, -93f, 4f, -93f, -5f, 0.42f }; // auf beiden Knien

        // Hände nach dem Aufgeben in Koordinaten der Brust, für die andere Seite gespiegelt
        static readonly Vector3 HandUp = new Vector3(0.37f, 0.7f, -0.13f), HandAside = new Vector3(0.52f, 0.12f, 0.02f), HandBack = new Vector3(0.045f, -0.03f, 0.2f);

        public const float ReloadTime = 1.25f;
        // Die vordere Hand zum Magazin, an den Gürtel, zurück und wieder an den Vorderschaft: Anteil am Magazin, dann am Gürtel
        static readonly Curve ReloadHand = new Curve((0f, default), (0.16f, new Vector3(1f, 0f, 0f)), (0.24f, new Vector3(1f, 0f, 0f)), (0.44f, new Vector3(1f, 1f, 0f)), (0.52f, new Vector3(1f, 1f, 0f)), (0.74f, new Vector3(1f, 0f, 0f)), (0.82f, new Vector3(1f, 0f, 0f)), (1f, default));

        public const float ThrowTime = 0.95f;
        const float ReleaseAt = 0.52f;
        // Die vordere Hand greift an den Gürtel, holt neben dem Kopf aus und wirft nach vorn. In Koordinaten der Brust, die nach -Z schaut
        static readonly Vector3 Belt = new Vector3(0.2f, -0.02f, -0.12f);
        static readonly Curve ThrowHand = new Curve((0f, Belt), (0.18f, Belt), (0.42f, new Vector3(0.36f, 0.62f, 0.2f)), (0.56f, new Vector3(0.2f, 0.66f, -0.5f)), (0.68f, new Vector3(0.12f, 0.2f, -0.5f)), (1f, new Vector3(0.12f, 0.2f, -0.45f)));

        public TargetDummy dummy;
        public Transform gun;
        [Tooltip("Magazin in der Waffe, verschwindet beim Nachladen kurz")] public GameObject magazine;
        [Tooltip("Vordere Hand, in Koordinaten der Waffe")] public Vector3 supportGrip = new Vector3(0f, 0f, 0.3f);
        [Tooltip("Waffenhand, in Koordinaten der Waffe")] public Vector3 grip = new Vector3(0f, -0.07f, 0f);
        [Tooltip("Platz der Waffe im Anschlag, in Koordinaten der Brust")] public Vector3 hold = new Vector3(-0.13f, 0.4f, -0.27f);
        [Tooltip("Oberschenkel rechts, links, Unterschenkel rechts, links")] public Transform[] legs;
        [Tooltip("Einhändige Waffe: kann damit eine Geisel festhalten")] public bool oneHanded;
        [Tooltip("Nur beim Schildträger")] public EnemyShield shield;
        [Tooltip("Kabelbinder an den Handgelenken")] public GameObject[] ties;

        readonly int[] legIndex = new int[4];
        readonly float[] joints = new float[6];
        int chestIndex;
        float phase, pace, kneel, squat, aim, kick;
        Vector3 lookAt;
        bool hasLook;
        Vector3 lastPosition;
        readonly Vector3[] hands = new Vector3[2], handSpeed = new Vector3[2];
        // Weich geführt: auf den Knien, Hände auf dem Rücken, Geisel im Griff
        readonly float[] ways = new float[3], waySpeed = new float[3];
        bool unarmed;
        TargetDummy hugged;
        Vector2 glance, glanceSpeed;
        // Laufrichtung, Tempo und dessen nachlaufender Mittelwert in eigenen Koordinaten (x rechts, z vorn)
        Vector3 heading = Vector3.forward, velocity, trailing;
        float shuffle, lastYaw, seed;
        float tilt, tiltSpeed;
        float reloadClock = ReloadTime, throwClock = ThrowTime;
        Action release;
        // Schmerz nach einem Treffer und ein verletztes Bein (rechts, links)
        float painClock = 1f, painTime = 1f;
        Transform soreLeg;
        readonly float[] limp = new float[2];

        /// <summary>Krümmt sich gerade unter einem Treffer, 0 bis 1.</summary>
        public float Pain => Curve.Window(0f, 0.14f, 0.45f, 1f, painClock / painTime);
        /// <summary>1 = gesund, mit verletztem Bein langsamer.</summary>
        public float Stride => 1f - 0.22f * Mathf.Max(limp[0], limp[1]);
        public bool Limping => Mathf.Max(limp[0], limp[1]) > 0f;

        /// <summary>Getroffen: krümmt sich, fasst an die Wunde und humpelt danach, wenn es ein Bein war.</summary>
        public void Suffer(float seconds)
        {
            painClock = 0f;
            painTime = Mathf.Max(0.3f, seconds);
            soreLeg = null;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] != dummy.WoundBone) continue;
                limp[i % 2] = 1f;
                soreLeg = legs[i % 2];
            }
        }

        /// <summary>0 = der Schild hängt an der Seite, 1 = er steht davor.</summary>
        public float ShieldUp { get; set; }
        /// <summary>0 = deckt ganz, 1 = weit zur Seite geklappt.</summary>
        public float ShieldAside { get; set; }
        float guard, guardSpeed, aside, asideSpeed, jolt;
        bool Bears => shield != null && !shield.Dropped;

        /// <summary>Ein Treffer lässt den Schild zucken.</summary>
        public void Struck(float force) => jolt = Mathf.Clamp01(jolt + 0.25f + force / 160f);

        /// <summary>Der Schild folgt dem Rumpf, in Ruhe hängt er links neben dem Körper. Gibt den Griff für die linke Hand zurück.</summary>
        Vector3 CarryShield(float stun)
        {
            float dt = Time.deltaTime;
            guard = Mathf.SmoothDamp(guard, ShieldUp, ref guardSpeed, 0.17f, Mathf.Infinity, dt);
            aside = Mathf.SmoothDamp(aside, ShieldAside, ref asideSpeed, 0.11f, Mathf.Infinity, dt);
            jolt = Mathf.MoveTowards(jolt, 0f, dt / 0.22f);
            float hit = jolt * jolt;
            var chest = dummy.chest.position;
            Vector3 right = transform.right, forward = transform.forward;
            float height = Mathf.Max(transform.position.y + 0.6f, chest.y + 0.23f);
            var front = new Vector3(chest.x, height, chest.z) + forward * (0.47f - 0.07f * hit) - right * (0.05f + 0.34f * aside) - Vector3.up * (0.16f * aside);
            var side = new Vector3(chest.x, Mathf.Max(transform.position.y + 0.6f, chest.y - 0.16f), chest.z) - right * 0.37f + forward * 0.06f;
            var faced = Quaternion.LookRotation(forward) * Quaternion.Euler(-3f - 7f * hit, -48f * aside - 5f * hit, 4f * aside);
            var hung = Quaternion.LookRotation(-right) * Quaternion.Euler(-5f, 8f, 0f);
            float blend = Mathf.SmoothStep(0f, 1f, guard);
            // Nicht quer durch den Körper, sondern in einem Bogen nach vorn
            var at = Vector3.Lerp(side, front, blend) + (forward * 0.16f - right * 0.12f) * Mathf.Sin(blend * Mathf.PI);
            shield.transform.SetPositionAndRotation(at, Quaternion.Slerp(hung, faced, blend));
            return shield.handle.position;
        }

        public bool Kneeling { get; set; }
        public bool Hiding { get; set; }
        /// <summary>Lehnt sich zur Seite: -1 links, 1 rechts.</summary>
        public float Tilt { get; set; }
        public float TiltNow => tilt;
        /// <summary>0 = Waffe gesenkt, 1 = im Anschlag.</summary>
        public float Aiming { get; set; }
        public Vector3 AimPoint { get; set; }
        /// <summary>Hat aufgegeben und kniet mit beiden Beinen.</summary>
        public bool OnKnees { get; set; }
        /// <summary>Hält die Hände auf den Rücken, um gefesselt zu werden.</summary>
        public bool Offering { get; set; }
        /// <summary>Kniet hinter dieser Geisel, ein Arm um sie, die Pistole an ihr.</summary>
        public TargetDummy Captive { get; set; }
        /// <summary>0 = steht, 1 = kniet nach dem Aufgeben.</summary>
        public float KneesBlend => ways[0];
        public float AimBlend => aim;
        /// <summary>Waagerechte Blickrichtung des Kopfes. Der Knochen selbst wird jedes Bild kurz auf seine Grundhaltung gesetzt.</summary>
        public Vector3 Gaze { get; private set; }
        /// <summary>Vordere Hand im letzten Bild. Wie der Kopf stehen auch die Arme zwischendurch kurz in Grundhaltung.</summary>
        public Vector3 FrontHand { get; private set; }

        void Start()
        {
            for (int i = 0; i < 4; i++) legIndex[i] = IndexOf(legs[i]);
            chestIndex = IndexOf(dummy.chest);
            lastPosition = transform.position;
            lastYaw = transform.eulerAngles.y;
            seed = UnityEngine.Random.value * 20f;
            foreach (var tie in ties) tie.SetActive(false);
        }

        int IndexOf(Transform bone) => Array.FindIndex(dummy.bones, b => b.transform == bone);

        public void Recoil() => kick = 1f;

        /// <summary>Wechselt das Magazin. Der Spieler hört und sieht, dass er jetzt Luft hat.</summary>
        public void Reload()
        {
            if (!unarmed && Captive == null) reloadClock = 0f;
        }
        public bool Reloading => reloadClock < ReloadTime;

        /// <summary>Wirft etwas mit der freien Hand. release wird aufgerufen, sobald es die Hand verlässt.</summary>
        public void Throw(Action release)
        {
            this.release = release;
            throwClock = 0f;
        }
        public bool Throwing => throwClock < ThrowTime;

        /// <summary>Lässt die Waffe los und hebt die Hände.</summary>
        public void GiveUp()
        {
            unarmed = true;
            reloadClock = ReloadTime;
            throwClock = ThrowTime;
            magazine.SetActive(true);
            Kneeling = Hiding = false;
            Tilt = 0f;
            Aiming = 0f;
            Captive = null;
        }

        /// <summary>Kniet mit gefesselten Händen.</summary>
        public void Bind()
        {
            OnKnees = Offering = true;
            foreach (var tie in ties) tie.SetActive(true);
        }

        void Glide(int way, bool on, float time) => ways[way] = Mathf.SmoothDamp(ways[way], on ? 1f : 0f, ref waySpeed[way], time, Mathf.Infinity, Time.deltaTime);

        void Update()
        {
            if (!dummy.Alive) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            kneel = Mathf.MoveTowards(kneel, Kneeling && !Hiding ? 1f : 0f, dt / 0.35f);
            squat = Mathf.MoveTowards(squat, Hiding ? 1f : 0f, dt / 0.3f);
            aim = Mathf.MoveTowards(aim, Aiming, dt / 0.3f);
            kick = Mathf.MoveTowards(kick, 0f, dt / 0.12f);
            Glide(0, OnKnees, 0.3f);
            Glide(1, Offering, 0.24f);
            Glide(2, Captive != null, 0.2f);
            StepReload(dt);
            painClock = Mathf.Min(painTime, painClock + dt);
            tilt = Mathf.SmoothDamp(tilt, Tilt, ref tiltSpeed, 0.11f, Mathf.Infinity, dt);

            var moved = transform.position - lastPosition;
            lastPosition = transform.position;
            moved.y = 0f;
            float speed = Mathf.Min(moved.magnitude / dt, 5f);
            pace = Mathf.Lerp(pace, Mathf.Clamp01(speed / 2.2f), 1f - Mathf.Exp(-9f * dt));
            float before = phase;
            phase += moved.magnitude * 4.1f;
            Lean(moved / dt, dt);
            // Dreht er sich auf der Stelle, setzt er dabei die Füße um.
            float turned = Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y);
            lastYaw = transform.eulerAngles.y;
            shuffle = Mathf.Lerp(shuffle, Mathf.Clamp01(Mathf.Abs(turned) / dt / 90f) * (1f - pace), 1f - Mathf.Exp(-8f * dt));
            phase += Mathf.Min(Mathf.Abs(turned) * 0.075f, dt * 9f) * (1f - pace);
            // Jeder Schritt ist zu hören, im Laufen lauter als auf Streife.
            if (pace > 0.05f && Mathf.FloorToInt(phase / Mathf.PI) != Mathf.FloorToInt(before / Mathf.PI))
                Game.I.sound.Play(PlayerMotor.StepSound(transform.position), Game.I.feel.volumeMechanics * Mathf.Lerp(0.35f, 0.8f, pace), 0.06f, transform.position, 0.7f);

            float k = Mathf.SmoothStep(0f, 1f, kneel), s = Mathf.SmoothStep(0f, 1f, squat);
            for (int i = 0; i < 6; i++) joints[i] = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(Stand[i], Knee[i], k), Squat[i], s), Yield[i], ways[0]);
            // Erst ein Knie, dann das andere
            float foot = Mathf.Sin(Mathf.Clamp01(ways[0]) * Mathf.PI);
            joints[0] += 54f * foot;
            joints[1] -= 26f * foot;
            joints[4] -= 7f * foot + 9f * ways[1];
            float pain = Pain, buckle = soreLeg != null ? pain : 0f, sink = 0.13f * buckle, favour = 0f;
            float free = 1f - Mathf.Max(k, s, ways[0]), walk = pace * free, step = shuffle * free;
            for (int side = 0; side < 2; side++)
            {
                float swing = phase + side * Mathf.PI;
                // Die Beine schwingen dorthin, wohin er wirklich geht: vor, zurück oder zur Seite.
                float reach = Mathf.Sin(swing), lift = Mathf.Max(0f, Mathf.Cos(swing));
                // Das verletzte Bein bleibt angewinkelt, macht kurze Schritte und knickt unter dem Gewicht ein.
                float sore = limp[side] * free, stance = Mathf.Max(0f, -Mathf.Cos(swing)) * sore * walk;
                reach *= 1f - 0.45f * sore;
                sink += 0.055f * stance;
                favour += (side == 0 ? 8f : -8f) * stance;
                float hip = joints[side * 2] + (13f * pain + 24f * buckle + 7f * sore) * free + reach * 30f * walk * heading.z + lift * (13f * walk * (1f - Mathf.Abs(heading.z)) + 17f * step);
                dummy.Pose[legIndex[side]] = Quaternion.Euler(0f, 0f, -reach * 17f * walk * heading.x) * Quaternion.Euler(hip, 0f, 0f);
                dummy.Pose[legIndex[side + 2]] = Quaternion.Euler(joints[side * 2 + 1] - (26f * pain + 48f * buckle + 14f * sore) * free - lift * (48f * walk + 34f * step), 0f, 0f);
            }
            // Stehend verlagert er langsam das Gewicht, beim Anlaufen und Bremsen geht der Oberkörper mit.
            float rest = (1f - pace) * free, time = Time.time * 0.55f + seed;
            var lag = Vector3.ClampMagnitude(velocity - trailing, 2f);
            dummy.Pose[chestIndex] = Quaternion.Euler(joints[4] - 17f * pain - 12f * buckle - 5f * aim - 4f * walk * heading.z - 5f * lag.z + Mathf.Sin(time * 1.7f) * 0.8f * rest,
                Mathf.Sin(phase) * 4f * walk * Mathf.Abs(heading.z) + Mathf.Sin(time) * 2.2f * rest * (1f - 0.7f * aim), 4.5f * lag.x + Mathf.Sin(time * 0.8f + 1f) * 1.4f * rest + 24f * tilt + favour);
            dummy.Drop = joints[5] + (sink + 0.05f * pain) * free + 0.022f * walk * (1f - Mathf.Cos(phase * 2f));
        }

        void Lean(Vector3 world, float dt)
        {
            velocity = Vector3.Lerp(velocity, transform.InverseTransformDirection(Vector3.ClampMagnitude(world, 5f)), 1f - Mathf.Exp(-14f * dt));
            trailing = Vector3.Lerp(trailing, velocity, 1f - Mathf.Exp(-4f * dt));
            if (velocity.sqrMagnitude < 0.02f) return;
            heading = Vector3.Lerp(heading, velocity.normalized, 1f - Mathf.Exp(-10f * dt));
        }

        void StepReload(float dt)
        {
            if (Throwing)
            {
                bool held = throwClock < ThrowTime * ReleaseAt;
                throwClock += dt;
                if (held && throwClock >= ThrowTime * ReleaseAt) release?.Invoke();
            }
            if (!Reloading) return;
            float before = reloadClock / ReloadTime;
            reloadClock += dt;
            float now = reloadClock / ReloadTime;
            magazine.SetActive(now < 0.2f || now > 0.76f);
            var sounds = Game.I.sounds;
            if (before < 0.2f && now >= 0.2f) Game.I.sound.Play(sounds.enemyMagOut, Game.I.feel.volumeMechanics * 1.2f, 0.05f, gun.position, 1f);
            if (before < 0.76f && now >= 0.76f) Game.I.sound.Play(sounds.enemyMagIn, Game.I.feel.volumeMechanics * 1.2f, 0.05f, gun.position, 1f);
        }

        void LateUpdate()
        {
            if (!dummy.Alive) return;
            float ease = 1f - Mathf.Exp(-10f * Time.deltaTime);
            var wanted = AimPoint == Vector3.zero ? dummy.head.position + transform.forward * 4f : AimPoint;
            lookAt = hasLook ? Vector3.Lerp(lookAt, wanted, ease) : wanted;
            hasLook = true;

            var chest = dummy.chest;
            float stun = dummy.StunWeight;
            var forward = transform.forward;
            var headWay = lookAt - (dummy.head.position + Vector3.up * 0.15f);
            var gaze = Vector3.RotateTowards(forward, headWay.normalized, 65f * Mathf.Deg2Rad, 0f);
            if (unarmed) gaze = Turned(headWay);
            Gaze = Vector3.ProjectOnPlane(gaze, Vector3.up).normalized;
            dummy.head.rotation = Quaternion.Slerp(Quaternion.LookRotation(-gaze, Vector3.up), dummy.head.rotation, stun);

            if (unarmed)
            {
                EmptyHands();
                return;
            }

            // Waffe: gesenkt schräg vor dem Bauch, im Anschlag an der Schulter
            float up = Mathf.SmoothStep(0f, 1f, aim) * (1f - stun);
            var shoulder = chest.TransformPoint(hold);
            var low = chest.TransformPoint(new Vector3(-0.12f, 0.13f, -0.25f));
            var aimed = Vector3.RotateTowards(forward, (lookAt - shoulder).normalized, 60f * Mathf.Deg2Rad, 0f);
            var lowered = transform.rotation * Quaternion.Euler(38f, -28f, 0f) * Vector3.forward;
            var direction = Vector3.Slerp(lowered, aimed, up);
            var position = Vector3.Lerp(low, shoulder, up) - direction * (0.05f * kick * kick);
            float hug = ways[2] * (1f - stun);
            if (Captive != null) hugged = Captive;
            bool hugs = hug > 0.01f && hugged != null;
            if (hugs)
            {
                // Pistole seitlich an der Geisel, der andere Arm liegt um sie
                var temple = hugged.head.position + Vector3.up * 0.14f;
                var beside = temple + transform.right * 0.26f - Vector3.up * 0.2f + forward * 0.06f; // unter seinem Gesicht, das bleibt frei
                position = Vector3.Lerp(position, beside, hug);
                direction = Vector3.Slerp(direction, (temple - beside).normalized, hug);
            }
            // Zum Nachladen kippt die Waffe zu ihm und sinkt etwas.
            float load = reloadClock / ReloadTime, swap = Curve.Window(0f, 0.18f, 0.78f, 1f, load) * (1f - stun);
            position += chest.TransformDirection(new Vector3(0.05f, -0.1f, 0.05f)) * swap;
            direction = Vector3.Slerp(direction, Quaternion.AngleAxis(18f, transform.up) * direction, swap);
            gun.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(-5f * kick * kick - 16f * swap, 0f, -34f * swap));

            var support = Bears ? CarryShield(stun) : gun.TransformPoint(supportGrip);
            if (hugs) support = Vector3.Lerp(support, hugged.chest.TransformPoint(new Vector3(0.1f, 0.3f, -0.17f)), hug);
            if (Reloading && !Bears)
            {
                var way = ReloadHand.At(load);
                support = Vector3.Lerp(Vector3.Lerp(support, magazine.transform.position - gun.up * 0.05f, way.x), chest.TransformPoint(new Vector3(0.2f, -0.02f, -0.12f)), way.y);
            }
            if (Throwing)
            {
                float swing = throwClock / ThrowTime;
                support = Vector3.Lerp(support, chest.TransformPoint(ThrowHand.At(swing)), Curve.Window(0f, 0.12f, 0.72f, 1f, swing));
            }
            // Die vordere Hand fasst an die Wunde, die andere hält die Waffe.
            if (!hugs && !Bears && !Reloading && !Throwing && painClock < painTime && dummy.WoundBone != null && dummy.WoundBone != dummy.arms[1] && dummy.WoundBone != dummy.arms[3])
                support = Vector3.Lerp(support, soreLeg != null ? soreLeg.TransformPoint(0f, -0.1f, -0.1f) : dummy.WoundPoint + forward * 0.03f, Pain);
            Reach(0, gun.TransformPoint(grip), 1f);
            Reach(1, support, Bears ? 1f : 1f - stun);
            FrontHand = dummy.arms[3].TransformPoint(0f, -0.3f, 0f);
            // Gibt er auf, gehen die Hände genau von hier aus nach oben.
            for (int side = 0; side < 2; side++) hands[side] = chest.InverseTransformPoint(dummy.arms[side + 2].TransformPoint(0f, -0.3f, 0f));
        }

        /// <summary>Kniend dreht sich nur der Kopf. Steht der Spieler im Rücken, schaut er über die Schulter statt schräg zu Boden.</summary>
        Vector3 Turned(Vector3 way)
        {
            float flat = Mathf.Max(0.3f, new Vector2(way.x, way.z).magnitude);
            float yaw = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), pitch = -Mathf.Atan2(way.y, flat) * Mathf.Rad2Deg;
            // Genau dahinter gibt es keine richtige Seite, dort blickt er wieder nach vorn.
            yaw = Mathf.Clamp(yaw, -62f, 62f) * Mathf.InverseLerp(175f, 140f, Mathf.Abs(yaw));
            glance.x = Mathf.SmoothDampAngle(glance.x, yaw, ref glanceSpeed.x, 0.2f);
            glance.y = Mathf.SmoothDampAngle(glance.y, Mathf.Clamp(pitch, -30f, 28f), ref glanceSpeed.y, 0.2f);
            return transform.rotation * Quaternion.Euler(glance.y, glance.x, 0f) * Vector3.forward;
        }

        /// <summary>Leere Hände: erst nach oben, beim Festnehmen in weitem Bogen auf den Rücken.</summary>
        void EmptyHands()
        {
            float back = Mathf.Clamp01(ways[1]);
            for (int side = 0; side < 2; side++)
            {
                var mirror = new Vector3(side == 0 ? -1f : 1f, 1f, 1f);
                var up = HandUp + Vector3.up * (0.012f * Mathf.Sin(Time.time * 1.7f + side) - 0.05f * ways[0]);
                var target = Vector3.Lerp(Vector3.Lerp(up, HandAside, back), Vector3.Lerp(HandAside, HandBack, back), back);
                hands[side] = Vector3.SmoothDamp(hands[side], Vector3.Scale(target, mirror), ref handSpeed[side], 0.13f);
                Reach(side, dummy.chest.TransformPoint(hands[side]), 1f);
            }
        }

        /// <summary>Führt eine Hand an einen Punkt. Der Ellbogen zeigt nach unten außen.</summary>
        void Reach(int side, Vector3 target, float weight)
        {
            if (weight <= 0f) return;
            Transform upper = dummy.arms[side], lower = dummy.arms[side + 2];
            Quaternion upperBefore = upper.rotation, lowerBefore = lower.rotation;
            float a = lower.localPosition.magnitude;
            const float b = 0.3f;
            var way = target - upper.position;
            float distance = Mathf.Clamp(way.magnitude, 0.12f, a + b - 0.005f);
            var direction = way.normalized;
            var outward = transform.right * (side == 0 ? 1f : -1f);
            var bend = Vector3.ProjectOnPlane(Vector3.down + outward * 0.45f, direction).normalized;
            float cos = Mathf.Clamp((a * a + distance * distance - b * b) / (2f * a * distance), -1f, 1f);
            var elbow = direction * cos + bend * Mathf.Sqrt(1f - cos * cos);

            upper.rotation = Quaternion.Slerp(upperBefore, Along(elbow, direction), weight);
            lower.rotation = Quaternion.Slerp(lowerBefore, Along((target - lower.position).normalized, transform.forward + Vector3.up * 0.3f), weight);
        }

        /// <summary>Drehung eines Knochens, der entlang -Y liegt und dessen Vorderseite -Z ist.</summary>
        static Quaternion Along(Vector3 bone, Vector3 front)
        {
            var back = Vector3.ProjectOnPlane(-front, bone);
            if (back.sqrMagnitude < 0.0001f) back = Vector3.ProjectOnPlane(Vector3.up, bone);
            return Quaternion.LookRotation(back, -bone);
        }
    }
}
