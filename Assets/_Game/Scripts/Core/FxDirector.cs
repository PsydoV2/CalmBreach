using UnityEngine;

namespace CalmBreach
{
    /// <summary>Alle Effekte aus festen Pools: Staub, Splitter, Funken, Einschusslöcher, Leuchtspuren, Hülsen.</summary>
    public sealed class FxDirector : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const int HoleCount = 80;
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
        public GameObject tracerPrefab;
        public Casing casingPrefab;
        [Header("Farben")]
        public Color dustColor = Color.white;
        public Color smokeColor = Color.gray;
        [ColorUsage(false, true)] public Color sparkColor = Color.yellow;

        ParticleSystem puffs, shards, sparks;
        Transform[] holes;
        Tracing[] tracers;
        Casing[] casings;
        int nextHole, nextTracer, nextCasing;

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

            holes = new Transform[HoleCount];
            for (int i = 0; i < HoleCount; i++)
            {
                holes[i] = Instantiate(holePrefab, transform).transform;
                holes[i].gameObject.SetActive(false);
            }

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

        public void Impact(in RaycastHit hit, Vector3 direction, bool target)
        {
            var color = SurfaceColor(hit.collider);
            var away = Vector3.Reflect(direction, hit.normal);
            bool metal = hit.collider.TryGetComponent<Surface>(out var surface) && surface.metal;

            if (metal)
            {
                Sparks(hit.point, away, 14);
                Game.I.sound.Play(Game.I.sounds.impactMetal, Game.I.feel.volumeMechanics, 0.1f, hit.point);
            }
            else
            {
                Dust(hit.point, hit.normal, target ? 5 : 7);
                Sparks(hit.point, away, target ? 5 : 3);
                Shards(hit.point, -direction + hit.normal, color, target ? 9 : 6);
                if (!target) Game.I.sound.Play(Game.I.sounds.impact, Game.I.feel.volumeMechanics, 0.12f, hit.point);
            }

            if (!target && hit.rigidbody == null) PlaceHole(hit);
        }

        static Color SurfaceColor(Collider collider)
        {
            var visual = collider.GetComponentInChildren<Renderer>();
            return visual != null && visual.sharedMaterial.HasProperty(BaseColor) ? visual.sharedMaterial.GetColor(BaseColor) : Color.white;
        }

        void PlaceHole(in RaycastHit hit)
        {
            var hole = holes[nextHole];
            nextHole = (nextHole + 1) % HoleCount;
            hole.gameObject.SetActive(true);
            hole.SetPositionAndRotation(hit.point + hit.normal * 0.003f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            hole.localScale = Vector3.one * Random.Range(0.85f, 1.2f);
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
