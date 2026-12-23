using UnityEngine;

namespace CalmBreach
{
    /// <summary>Alle Effekte aus festen Pools: Staub, Splitter, Funken, Blut, Einschusslöcher, Leuchtspuren, Hülsen.</summary>
    public sealed class FxDirector : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const int HoleCount = 100;
        const int SplatCount = 140;
        const int WoundCount = 48;
        const int PoolCount = 14;
        const float PoolGrowTime = 4f;
        const float PoolLifetime = 22f;
        const float SplatReach = 4f;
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
        public Mesh[] splatMeshes;
        public Mesh dropMesh;
        public GameObject tracerPrefab;
        public Casing casingPrefab;
        [Header("Farben")]
        public Color dustColor = Color.white;
        public Color smokeColor = Color.gray;
        public Color bloodColor = Color.red;
        [ColorUsage(false, true)] public Color sparkColor = Color.yellow;

        ParticleSystem puffs, shards, sparks, drops;
        Transform[] holes, splats, wounds;
        BloodPool[] pools;
        Tracing[] tracers;
        Casing[] casings;
        int nextHole, nextSplat, nextWound, nextPool, nextTracer, nextCasing;

        struct BloodPool
        {
            public Transform Body;
            public float Size, Age;
        }

        struct Tracing
        {
            public Transform Body;
            public Vector3 From, Direction;
            public float Length, Travelled;
        }

        void Awake()
        {
            puffs = MakeSystem("Staub", puffMesh, litParticle, -0.02f, 3.5f, false, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            shards = MakeSystem("Splitter", shardMesh, litParticle, 1.6f, 0f, true, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            sparks = MakeSystem("Funken", sparkMesh, glowParticle, 1.1f, 0.5f, false, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var stretch = sparks.GetComponent<ParticleSystemRenderer>();
            stretch.alignment = ParticleSystemRenderSpace.Velocity;

            drops = MakeSystem("Blut", dropMesh, litParticle, 1.3f, 0.3f, false, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.9f), new Keyframe(1f, 0f)));

            holes = MakeDecals(holePrefab, HoleCount);
            splats = MakeDecals(splatPrefab, SplatCount);
            wounds = MakeDecals(splatPrefab, WoundCount);
            pools = new BloodPool[PoolCount];
            var poolBodies = MakeDecals(splatPrefab, PoolCount);
            for (int i = 0; i < PoolCount; i++) pools[i].Body = poolBodies[i];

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
                if (prefab == splatPrefab) decals[i].GetComponent<MeshFilter>().sharedMesh = splatMeshes[i % splatMeshes.Length];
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
        public void Impact(in RaycastHit hit, Vector3 direction)
        {
            var away = Vector3.Reflect(direction, hit.normal);
            bool metal = hit.collider.TryGetComponent<Surface>(out var surface) && surface.metal;
            if (metal)
            {
                Sparks(hit.point, away, 14);
                Game.I.sound.Play(Game.I.sounds.impactMetal, Game.I.feel.volumeMechanics, 0.1f, hit.point);
            }
            else
            {
                Dust(hit.point, hit.normal, 7);
                Sparks(hit.point, away, 3);
                Shards(hit.point, -direction + hit.normal, SurfaceColor(hit.collider), 6);
                Game.I.sound.Play(Game.I.sounds.impact, Game.I.feel.volumeMechanics, 0.12f, hit.point);
            }

            if (hit.rigidbody == null) Place(holes, ref nextHole, hit.point, hit.normal, Random.Range(0.85f, 1.2f));
        }

        /// <summary>Durchschuss: vorne etwas Staub, hinten fliegen Brocken mit der Kugel heraus.</summary>
        public void PanelPunch(PerforatedPanel panel, Vector3 entry, Vector3 exit, Vector3 direction)
        {
            // Flecken und Einschüsse, die über dem neuen Loch hängen würden, verschwinden mit dem Material.
            ClearNear(splats, panel, entry, exit);
            ClearNear(holes, panel, entry, exit);

            Dust(entry, -direction, panel.wood ? 3 : 6);
            Dust(exit, direction, panel.wood ? 4 : 9);
            Shards(entry, -direction, panel.SurfaceColor, 5);
            Shards(exit, direction, panel.CoreColor, panel.wood ? 12 : 9);
            Shards(exit, direction, panel.SurfaceColor, 5);
            var sounds = Game.I.sounds;
            Game.I.sound.Play(panel.wood ? sounds.impactWood : sounds.impactDrywall, Game.I.feel.volumeMechanics, 0.1f, entry);
        }

        static void ClearNear(Transform[] decals, PerforatedPanel panel, Vector3 entry, Vector3 exit)
        {
            foreach (var decal in decals)
            {
                if (!decal.gameObject.activeSelf) continue;
                var at = decal.position;
                if (Mathf.Min((at - entry).sqrMagnitude, (at - exit).sqrMagnitude) < 0.25f && panel.IsOpen(at)) decal.gameObject.SetActive(false);
            }
        }

        // --- Blut ------------------------------------------------------------

        /// <summary>Tropfen in Schussrichtung, Spritzer auf Wand und Boden dahinter.</summary>
        public void Blood(Vector3 point, Vector3 direction, float strength)
        {
            float amount = Game.I.feel.bloodAmount * strength;
            if (amount <= 0f) return;

            int droplets = Mathf.RoundToInt(20f * amount);
            for (int i = 0; i < droplets; i++)
            {
                bool backwards = i % 4 == 0;
                var velocity = direction * (backwards ? -Random.Range(0.4f, 1.5f) : Random.Range(1.5f, 6f)) + Random.insideUnitSphere * 1.5f + Vector3.up * 0.6f;
                Emit(drops, point + Random.insideUnitSphere * 0.03f, velocity, Random.Range(0.008f, 0.03f), Random.Range(0.35f, 0.8f), bloodColor * Random.Range(0.75f, 1.15f));
            }
            for (int i = 0; i < Mathf.CeilToInt(3f * amount); i++)
                Emit(puffs, point, direction * Random.Range(0.8f, 2.4f) + Random.insideUnitSphere * 0.5f, Random.Range(0.03f, 0.075f), Random.Range(0.16f, 0.32f), bloodColor);

            for (int i = 0; i < Mathf.CeilToInt(4f * amount); i++)
                Splatter(point, direction + Random.insideUnitSphere * 0.28f, SplatReach, Random.Range(0.22f, 0.55f));
            for (int i = 0; i < Mathf.CeilToInt(5f * amount); i++)
            {
                var above = point + direction * Random.Range(-0.3f, 1.4f) + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
                Splatter(above, Vector3.down, 3f, Random.Range(0.07f, 0.24f));
            }
        }

        void Splatter(Vector3 from, Vector3 direction, float reach, float size)
        {
            const int mask = Layers.ShotMask & ~(1 << Layers.Target);
            if (!Physics.Raycast(from, direction, out var hit, reach, mask, QueryTriggerInteraction.Ignore)) return;
            if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point)) return;
            Place(splats, ref nextSplat, hit.point, hit.normal, size * Mathf.Lerp(1f, 0.55f, hit.distance / reach));
        }

        /// <summary>Wunde, die am Körperteil haftet.</summary>
        public void Wound(Vector3 point, Vector3 normal, Transform bone)
        {
            if (Game.I.feel.bloodAmount <= 0f) return;
            int slot = nextWound;
            Place(wounds, ref nextWound, point, normal, Random.Range(0.07f, 0.11f));
            wounds[slot].SetParent(bone, true);
        }

        /// <summary>Entfernt alle Wunden an einem Körper, bevor er wieder aufsteht.</summary>
        public void ReleaseWounds(Transform body)
        {
            foreach (var wound in wounds)
            {
                if (!wound.IsChildOf(body)) continue;
                wound.SetParent(transform, false);
                wound.gameObject.SetActive(false);
            }
        }

        /// <summary>Langsam wachsende Lache unter einem liegenden Körper.</summary>
        public void Pool(Vector3 above)
        {
            const int mask = Layers.ShotMask & ~(1 << Layers.Target);
            if (Game.I.feel.bloodAmount <= 0f || !Physics.Raycast(above + Vector3.up * 0.2f, Vector3.down, out var hit, 2f, mask, QueryTriggerInteraction.Ignore)) return;
            ref var pool = ref pools[nextPool];
            nextPool = (nextPool + 1) % PoolCount;
            pool.Age = 0f;
            pool.Size = Random.Range(0.85f, 1.2f) * Mathf.Sqrt(Mathf.Min(2f, Game.I.feel.bloodAmount));
            pool.Body.SetPositionAndRotation(hit.point + hit.normal * 0.004f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            pool.Body.localScale = Vector3.one * 0.01f;
            pool.Body.gameObject.SetActive(true);
        }

        void UpdatePools()
        {
            for (int i = 0; i < PoolCount; i++)
            {
                ref var pool = ref pools[i];
                if (!pool.Body.gameObject.activeSelf) continue;
                pool.Age += Time.deltaTime;
                float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(pool.Age / PoolGrowTime), 3f);
                float fade = Mathf.Clamp01(PoolLifetime - pool.Age);
                pool.Body.localScale = Vector3.one * Mathf.Max(0.01f, pool.Size * grow * fade);
                if (fade <= 0f) pool.Body.gameObject.SetActive(false);
            }
        }

        public void ClearDecals()
        {
            foreach (var group in new[] { holes, splats, wounds })
                foreach (var decal in group) decal.gameObject.SetActive(false);
            foreach (var pool in pools) pool.Body.gameObject.SetActive(false);
        }

        public int ActiveSplats
        {
            get
            {
                int count = 0;
                foreach (var splat in splats) if (splat.gameObject.activeSelf) count++;
                return count;
            }
        }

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
            UpdatePools();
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

        public void EjectCasing(Vector3 position, Quaternion rotation, Vector3 inherited)
        {
            var casing = casings[nextCasing];
            nextCasing = (nextCasing + 1) % CasingCount;
            var velocity = rotation * new Vector3(Random.Range(1.7f, 2.5f), Random.Range(1.3f, 2f), Random.Range(-0.5f, 0.3f));
            casing.Launch(position, rotation, velocity + inherited);
        }
    }
}
