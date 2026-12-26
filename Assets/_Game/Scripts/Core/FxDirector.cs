using UnityEngine;

namespace CalmBreach
{
    /// <summary>Alle Effekte aus festen Pools: Staub, Splitter, Funken, Blut, Einschusslöcher, Leuchtspuren, Hülsen.</summary>
    public sealed partial class FxDirector : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smoothness = Shader.PropertyToID("_Smoothness");
        const int HoleCount = 100;
        const int TracerCount = 16;
        const int CasingCount = 48;
        const float TracerSpeed = 260f;

        [Header("Formen und Materialien")]
        public Mesh puffMesh;
        public Mesh shardMesh;
        public Mesh sparkMesh;
        public Material litParticle;
        public Material glowParticle;
        public GameObject holePrefab;
        public GameObject splatPrefab;
        [Tooltip("Rußfleck unter Splittergranaten")] public GameObject scorchPrefab;
        public float scorchSize = 0.6f;
        public Mesh[] splatMeshes;
        public Mesh dropMesh;
        public GameObject tracerPrefab;
        public Casing casingPrefab;
        [Tooltip("Helle Bruchstellen in Holz")] public Material rawWood;
        [Header("Farben")]
        public Color dustColor = Color.white;
        public Color smokeColor = Color.gray;
        public Color bloodColor = Color.red;
        [ColorUsage(false, true)] public Color sparkColor = Color.yellow;

        ParticleSystem puffs, shards, sparks, drops, fire;
        Light burst;
        float burstPeak, burstTime, burstClock;
        int soundFrame, soundsThisFrame;
        Transform[] holes;
        Tracing[] tracers;
        Casing[] casings;
        Transform[] scorches;
        int nextScorch;
        int nextHole, nextTracer, nextCasing;

        struct Tracing
        {
            public Transform Body;
            public Vector3 From, Direction;
            public float Length, Travelled;
        }

        /// <summary>Bruchstücke, die fallen und liegen bleiben.</summary>
        public Rubble Rubble { get; private set; }

        void Awake()
        {
            Rubble = new GameObject("Trümmer").AddComponent<Rubble>();
            Rubble.transform.SetParent(transform, false);
            puffs = MakeSystem("Staub", puffMesh, litParticle, -0.02f, 3.5f, false, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            shards = MakeSystem("Splitter", shardMesh, litParticle, 1.6f, 0f, true, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            sparks = MakeSystem("Funken", sparkMesh, glowParticle, 1.1f, 0.5f, false, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var stretch = sparks.GetComponent<ParticleSystemRenderer>();
            stretch.alignment = ParticleSystemRenderSpace.Velocity;

            drops = MakeSystem("Blut", dropMesh, litParticle, 1.3f, 0.3f, false, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0f)));

            fire = MakeSystem("Feuer", puffMesh, glowParticle, -0.15f, 5f, false, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));

            burst = new GameObject("Blitz").AddComponent<Light>();
            burst.transform.SetParent(transform, false);
            burst.type = LightType.Point;
            burst.shadows = LightShadows.None;
            burst.enabled = false;

            holes = MakeDecals(holePrefab, HoleCount);
            scorches = MakeDecals(scorchPrefab, 12);
            PrepareAnchors();
            MakeBlood();

            tracers = new Tracing[TracerCount];
            for (int i = 0; i < TracerCount; i++)
            {
                tracers[i].Body = Instantiate(tracerPrefab, transform).transform;
                tracers[i].Body.gameObject.SetActive(false);
            }

            casings = new Casing[CasingCount];
            for (int i = 0; i < CasingCount; i++)
            {
                casings[i] = Instantiate(casingPrefab, transform);
                casings[i].gameObject.SetActive(false);
            }
        }

        Transform[] MakeDecals(GameObject prefab, int count)
        {
            var decals = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                decals[i] = Instantiate(prefab, transform).transform;
                if (prefab == splatPrefab || prefab == scorchPrefab) decals[i].GetComponent<MeshFilter>().sharedMesh = splatMeshes[i % splatMeshes.Length];
                decals[i].gameObject.SetActive(false);
            }
            return decals;
        }

        ParticleSystem MakeSystem(string label, Mesh mesh, Material material, float gravity, float drag, bool collide, AnimationCurve size)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            child.layer = Layers.Debris;
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = 600;
            main.playOnAwake = false;
            main.startRotation3D = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var sizing = system.sizeOverLifetime;
            sizing.enabled = true;
            sizing.size = new ParticleSystem.MinMaxCurve(1f, size);
            if (drag > 0f)
            {
                var limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = 100f;
                limit.drag = drag;
            }
            if (collide)
            {
                var collision = system.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.bounce = 0.35f;
                collision.dampen = 0.35f;
                collision.radiusScale = 0.4f;
                collision.collidesWith = ~((1 << Layers.Player) | (1 << Layers.Debris) | (1 << Layers.Target));
            }

            var view = system.GetComponent<ParticleSystemRenderer>();
            view.renderMode = ParticleSystemRenderMode.Mesh;
            view.mesh = mesh;
            view.sharedMaterial = material;
            view.alignment = ParticleSystemRenderSpace.World;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        /// <summary>Einschlag in etwas Festes.</summary>
        public void Impact(RaycastHit hit, Vector3 direction)
        {
            if (!Skin.Find(ref hit, direction)) return;
            var away = Vector3.Reflect(direction, hit.normal);
            var sounds = Game.I.sounds;
            var kind = Surface.Of(hit.collider);
            if (kind == SurfaceKind.Metall)
            {
                Sparks(hit.point, away, 14);
                ImpactSound(sounds.impactMetal, hit.point);
            }
            else
            {
                Dust(hit.point, hit.normal, 7);
                if (kind == SurfaceKind.Stein) Sparks(hit.point, away, 3);
                Shards(hit.point, -direction + hit.normal, SurfaceColor(hit.collider), kind == SurfaceKind.Holz ? 12 : 8);
                ImpactSound(kind switch { SurfaceKind.Holz => sounds.impactWood, SurfaceKind.Trockenbau => sounds.impactDrywall, _ => sounds.impact }, hit.point);
            }

            if (hit.rigidbody != null) return;
            holeOn[nextHole] = Anchor.To(hit.collider);
            Place(holes, ref nextHole, hit.point, hit.normal, Random.Range(0.85f, 1.2f));
        }

        /// <summary>Durchschuss: vorne etwas Staub, hinten fliegen Brocken mit der Kugel heraus.</summary>
        public void PanelPunch(PerforatedPanel panel, Vector3 entry, Vector3 exit, Vector3 direction)
        {
            // Flecken und Einschüsse, die über dem neuen Loch hängen würden, verschwinden mit dem Material.
            WipeNear(panel, entry, exit);
            ClearNear(holes, panel, entry, exit);

            Dust(entry, -direction, panel.wood ? 3 : 6);
            Dust(exit, direction, panel.wood ? 4 : 9);
            Shards(entry, -direction, panel.SurfaceColor, 5);
            Shards(exit, direction, panel.CoreColor, panel.wood ? 12 : 9);
            Shards(exit, direction, panel.SurfaceColor, 5);
            Crumble(panel, exit, direction);
            var sounds = Game.I.sounds;
            ImpactSound(panel.wood ? sounds.impactWood : sounds.impactDrywall, entry);
        }

        int crumbFrame, crumbs;

        /// <summary>Hinten brechen größere Stücke aus: Gipsbrocken oder Holzsplitter, die liegen bleiben.</summary>
        void Crumble(PerforatedPanel panel, Vector3 exit, Vector3 direction)
        {
            if (crumbFrame != Time.frameCount) crumbs = 0;
            crumbFrame = Time.frameCount;
            if (crumbs++ >= 3) return;
            var normal = panel.transform.forward * Mathf.Sign(Vector3.Dot(panel.transform.forward, direction));
            for (int i = Random.Range(1, 3); i > 0; i--)
            {
                var at = exit + normal * 0.03f + Vector3.ProjectOnPlane(Random.insideUnitSphere, normal) * 0.06f;
                var speed = direction * Random.Range(0.8f, 2.6f) + Random.insideUnitSphere * 0.7f + Vector3.up * 0.4f;
                if (panel.wood) Rubble.Split(at, Quaternion.LookRotation(normal, panel.transform.right), new Vector3(Random.Range(0.09f, 0.2f), Random.Range(0.015f, 0.035f), 0.012f), panel.surface, rawWood != null ? rawWood : panel.core, speed, 500f, Stuff.Holz, at - direction * 0.1f, 1f);
                else Rubble.Chunk(at, normal, Random.Range(0.05f, 0.13f), 0.014f, panel.surface, panel.core, speed);
            }
        }

        /// <summary>Eine Schrotladung soll nicht acht Einschläge gleichzeitig abspielen.</summary>
        void ImpactSound(AudioClip[] clips, Vector3 at)
        {
            if (soundFrame != Time.frameCount) soundsThisFrame = 0;
            soundFrame = Time.frameCount;
            if (soundsThisFrame++ < 2) Game.I.sound.Play(clips, Game.I.feel.volumeMechanics, 0.07f, at);
        }

        /// <summary>Entfernt Flecken auf einem Türblatt, bevor es sich bewegt.</summary>
        public void ClearOn(PerforatedPanel panel)
        {
            ClearOn(panel.GetComponent<Collider>().bounds);
        }

        public void ClearOn(Bounds area)
        {
            area.Expand(0.06f);
            foreach (var decal in holes)
                if (area.Contains(decal.position)) decal.gameObject.SetActive(false);
            WipeOn(area);
        }

        // --- Granaten ----------------------------------------------------------

        public void Explosion(Vector3 point)
        {
            Burst(point, new Color(1f, 0.68f, 0.35f), 60f, 14f, 0.32f);
            for (int i = 0; i < 22; i++)
                Emit(fire, point + Random.insideUnitSphere * 0.25f, Random.insideUnitSphere * 5f + Vector3.up * 1.5f, Random.Range(0.18f, 0.5f), Random.Range(0.14f, 0.34f), Color.Lerp(new Color(1f, 0.42f, 0.12f), new Color(1f, 0.8f, 0.4f), Random.value));
            for (int i = 0; i < 30; i++)
                Emit(puffs, point + Random.insideUnitSphere * 0.4f, Random.insideUnitSphere * 5.5f + Vector3.up * 1.8f, Random.Range(0.07f, 0.24f), Random.Range(0.7f, 1.5f), Color.Lerp(smokeColor, dustColor, Random.value) * Random.Range(0.55f, 0.95f));
            Instantiate(dustCloud, point, Quaternion.identity).Billow(Vector3.up, Color.Lerp(smokeColor, dustColor, 0.5f) * 0.8f, 12);
            Sparks(point, Vector3.up, 40);
            Shards(point, Vector3.up, new Color(0.35f, 0.31f, 0.27f), 24);

            const int mask = Layers.ShotMask & ~(1 << Layers.Target);
            if (!Physics.Raycast(point, Vector3.down, out var ground, 0.8f, mask, QueryTriggerInteraction.Ignore)) return;
            if (!Skin.Find(ref ground, Vector3.down)) return;
            float room = Room(ground, Vector3.zero, scorchSize, scorchSize);
            for (int i = 0; i < 2 && room > 0f; i++)
            {
                scorchOn[nextScorch] = Anchor.To(ground.collider);
                Place(scorches, ref nextScorch, ground.point, ground.normal, scorchSize * room * (1f - 0.35f * i));
            }
        }

        [Tooltip("Weicher Staub nach einer Sprengung")] public SmokeCloud dustCloud;

        /// <summary>Türsprengung: kurzer Blitz, viel Staub nach beiden Seiten, Brocken fliegen in den Raum.</summary>
        public void Breach(Vector3 point, Vector3 way, Color surface, Color core)
        {
            Burst(point, new Color(1f, 0.78f, 0.5f), 15f, 9f, 0.16f);
            for (int i = 0; i < 6; i++)
                Emit(fire, point + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 2.5f + way * 2f, Random.Range(0.16f, 0.36f), Random.Range(0.08f, 0.16f), Color.Lerp(new Color(1f, 0.5f, 0.18f), new Color(1f, 0.85f, 0.5f), Random.value));
            for (int i = 0; i < 26; i++)
                Emit(puffs, point + Vector3.Scale(Random.insideUnitSphere, new Vector3(0.35f, 0.8f, 0.35f)), way * ((i % 3 == 0 ? -0.6f : 1f) * Random.Range(0.6f, 4.2f)) + Random.insideUnitSphere * 1.3f + Vector3.up * 0.3f,
                    Random.Range(0.05f, 0.13f), Random.Range(0.5f, 1.1f), Color.Lerp(core, dustColor, Random.value) * Random.Range(0.8f, 1f));
            Instantiate(dustCloud, point, Quaternion.identity).Billow(way, Color.Lerp(core, dustColor, 0.6f), 16);
            Shards(point, way, core, 46);
            Shards(point + Vector3.down * 0.5f, way, surface, 40);
            Shards(point, -way, surface, 14);
        }

        public void FlashBurst(Vector3 point)
        {
            Burst(point, Color.white, 130f, 18f, 0.28f);
            for (int i = 0; i < 6; i++)
                Emit(fire, point, Random.insideUnitSphere * 1.5f, Random.Range(0.2f, 0.45f), Random.Range(0.07f, 0.13f), Color.white * 2.5f);
            for (int i = 0; i < 14; i++)
                Emit(puffs, point, Random.insideUnitSphere * 2.4f + Vector3.up * 0.8f, Random.Range(0.12f, 0.34f), Random.Range(0.7f, 1.5f), Color.white * 0.92f);
            Sparks(point, Vector3.up, 30);
        }

        void Burst(Vector3 point, Color color, float intensity, float range, float seconds)
        {
            burst.transform.position = point + Vector3.up * 0.3f;
            burst.color = color;
            burst.range = range;
            burst.intensity = burstPeak = intensity;
            burstTime = seconds;
            burstClock = 0f;
            burst.enabled = true;
        }

        static void ClearNear(Transform[] decals, PerforatedPanel panel, Vector3 entry, Vector3 exit)
        {
            foreach (var decal in decals)
            {
                if (!decal.gameObject.activeSelf) continue;
                var at = decal.position;
                if (Hangs(panel, at, entry, exit)) decal.gameObject.SetActive(false);
            }
        }

        public void ClearDecals()
        {
            foreach (var group in new[] { holes, scorches })
                foreach (var decal in group) decal.gameObject.SetActive(false);
            WipeAll();
        }

        public Color ColorOf(Material material) => material.HasProperty(BaseColor) ? material.GetColor(BaseColor) : Color.white;

        static Color SurfaceColor(Collider collider)
        {
            var visual = collider.GetComponentInChildren<Renderer>();
            return visual != null && visual.sharedMaterial.HasProperty(BaseColor) ? visual.sharedMaterial.GetColor(BaseColor) : Color.white;
        }

        static void Place(Transform[] decals, ref int next, Vector3 point, Vector3 normal, float size)
        {
            var decal = decals[next];
            // Leicht gestaffelter Abstand, damit übereinanderliegende Flecken nicht flimmern.
            float lift = 0.002f + 0.00004f * next;
            next = (next + 1) % decals.Length;
            decal.gameObject.SetActive(true);
            decal.SetPositionAndRotation(point + normal * lift, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            decal.localScale = Vector3.one * size;
        }

        public void Dust(Vector3 point, Vector3 normal, int count)
        {
            for (int i = 0; i < count; i++)
                Emit(puffs, point + Random.insideUnitSphere * 0.03f, normal * Random.Range(0.5f, 2.4f) + Random.insideUnitSphere * 0.8f, Random.Range(0.06f, 0.15f), Random.Range(0.35f, 0.75f), dustColor);
        }

        public void MuzzleSmoke(Vector3 point, Vector3 forward)
        {
            for (int i = 0; i < 2; i++)
                Emit(puffs, point, forward * Random.Range(1f, 3f) + Vector3.up * 0.3f + Random.insideUnitSphere * 0.3f, Random.Range(0.02f, 0.045f), Random.Range(0.2f, 0.4f), smokeColor);
        }

        public void Shards(Vector3 point, Vector3 direction, Color color, int count)
        {
            direction.Normalize();
            for (int i = 0; i < count; i++)
                Emit(shards, point + Random.insideUnitSphere * 0.05f, direction * Random.Range(0.8f, 3.5f) + Random.insideUnitSphere * 2f + Vector3.up * 0.8f, Random.Range(0.018f, 0.06f), Random.Range(0.6f, 1.3f), color * Random.Range(0.8f, 1.1f));
        }

        public void Sparks(Vector3 point, Vector3 direction, int count)
        {
            for (int i = 0; i < count; i++)
                Emit(sparks, point, direction.normalized * Random.Range(2f, 7f) + Random.insideUnitSphere * 3f, Random.Range(0.5f, 1.1f), Random.Range(0.12f, 0.35f), sparkColor);
        }

        static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            color.a = 1f;
            system.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = lifetime,
                startColor = color,
                rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f))
            }, 1);
        }

        public void Tracer(Vector3 from, Vector3 to)
        {
            ref var tracer = ref tracers[nextTracer];
            nextTracer = (nextTracer + 1) % TracerCount;
            tracer.From = from;
            tracer.Length = Vector3.Distance(from, to);
            tracer.Direction = (to - from) / Mathf.Max(0.01f, tracer.Length);
            tracer.Travelled = 0f;
            tracer.Body.gameObject.SetActive(false);
        }

        void Update()
        {
            UpdateBlood(Time.deltaTime);
            CheckAnchors();
            if (burst.enabled)
            {
                burstClock += Time.deltaTime / burstTime;
                burst.intensity = burstPeak * Mathf.Pow(Mathf.Clamp01(1f - burstClock), 2f);
                burst.enabled = burstClock < 1f;
            }
            for (int i = 0; i < TracerCount; i++)
            {
                ref var tracer = ref tracers[i];
                if (tracer.Travelled >= tracer.Length) continue;
                tracer.Travelled += TracerSpeed * Time.deltaTime;
                float head = Mathf.Min(tracer.Travelled, tracer.Length);
                float tail = Mathf.Max(0.6f, head - 3.5f);
                bool visible = tracer.Travelled < tracer.Length && head > tail;
                tracer.Body.gameObject.SetActive(visible);
                if (!visible) continue;
                tracer.Body.SetPositionAndRotation(tracer.From + tracer.Direction * ((head + tail) * 0.5f), Quaternion.LookRotation(tracer.Direction));
                tracer.Body.localScale = new Vector3(1f, 1f, head - tail);
            }
        }

        public void EjectCasing(Vector3 position, Quaternion rotation, Vector3 inherited, WeaponData weapon)
        {
            var casing = casings[nextCasing];
            nextCasing = (nextCasing + 1) % CasingCount;
            var velocity = rotation * new Vector3(Random.Range(1.7f, 2.5f), Random.Range(1.3f, 2f), Random.Range(-0.5f, 0.3f));
            casing.transform.localScale = Vector3.one * weapon.casingScale;
            casing.Launch(weapon, position, rotation, velocity + inherited);
        }
    }
}
