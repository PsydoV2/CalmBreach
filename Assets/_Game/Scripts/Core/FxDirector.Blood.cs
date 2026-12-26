using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Blut: Beim Austritt sprüht ein Kegel mit der Kugel, am Einschuss spritzt es nur wenig zurück. Tropfen fliegen ihre Bahn und
    /// hinterlassen dort einen Fleck, wo sie landen. Schräg getroffene Flächen zeigen gezogene Spritzer, an Wänden läuft es herunter,
    /// alles dunkelt mit der Zeit nach.
    /// </summary>
    public sealed partial class FxDirector
    {
        const int SplatCount = 260;
        const int WoundCount = 72;
        const int PoolCount = 30;
        const int RunCount = 48;
        const int Shades = 7;
        const float DryTime = 45f;         // bis ein Fleck ganz nachgedunkelt ist
        const float PoolGrowTime = 14f;
        const float PoolLifetime = 75f, PoolFade = 3f;
        const float SprayReach = 4f, SpraySpeed = 13f;
        const float ArcStep = 0.04f, ArcTime = 1.2f;
        const float MaxStretch = 3.4f;
        const float BodyDepth = 0.24f;
        const int BloodMask = Layers.ShotMask & ~(1 << Layers.Target);

        [Header("Blut")]
        [Tooltip("Gezogene Spritzer, Spitze zeigt nach +Z")] public Mesh[] splashMeshes;
        [Tooltip("Glatte, unregelmäßige Lachen")] public Mesh[] puddleMeshes;
        [Tooltip("Rinnsal, läuft von 0 nach -Z")] public Mesh runMesh;

        Stain[] splats, pools, runs;
        Transform[] wounds;
        Material[] wetness;
        ParticleSystem beads;
        int nextSplat, nextWound, nextPool, nextRun;

        struct Stain
        {
            public Transform Body;
            public MeshFilter Shape;
            public Renderer Look;
            public Vector3 Size;
            public float Age;        // negativ: Der Tropfen fliegt noch
            public float Grow;       // Sekunden bis zur vollen Größe
            public float Life;
            public int Shade;
            public bool Busy;
            public Anchor On;
        }

        void MakeBlood()
        {
            // Wenige gemeinsame Abstufungen statt eigener Farbe je Fleck, so zeichnet die Grafikkarte sie gebündelt.
            var fresh = splatPrefab.GetComponent<Renderer>().sharedMaterial;
            wetness = new Material[Shades];
            for (int i = 0; i < Shades; i++)
            {
                float dry = i / (Shades - 1f);
                wetness[i] = new Material(fresh) { name = $"Blut {i}" };
                var color = fresh.GetColor(BaseColor);
                wetness[i].SetColor(BaseColor, Color.Lerp(color, new Color(color.r * 0.42f, color.g * 0.75f + 0.012f, color.b * 0.4f), dry));
                wetness[i].SetFloat(Smoothness, Mathf.Lerp(fresh.GetFloat(Smoothness), 0.08f, dry));
            }

            beads = MakeSystem("Blutstropfen", dropMesh, litParticle, 1f, 0f, false, AnimationCurve.Constant(0f, 1f, 1f));
            beads.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Velocity;

            splats = MakeStains(SplatCount);
            pools = MakeStains(PoolCount);
            runs = MakeStains(RunCount);
            wounds = MakeDecals(splatPrefab, WoundCount);
        }

        void OnDestroy()
        {
            if (wetness == null) return;
            foreach (var shade in wetness) Destroy(shade);
        }

        Stain[] MakeStains(int count)
        {
            var stains = new Stain[count];
            var bodies = MakeDecals(splatPrefab, count);
            for (int i = 0; i < count; i++)
                stains[i] = new Stain { Body = bodies[i], Shape = bodies[i].GetComponent<MeshFilter>(), Look = bodies[i].GetComponent<Renderer>() };
            return stains;
        }

        // --- Treffer -----------------------------------------------------------

        /// <summary>Durchschuss: Wo die Kugel austritt, sprüht das meiste. body ist das getroffene Körperteil.</summary>
        public void Blood(Vector3 point, Vector3 direction, float strength, Collider body = null)
        {
            float amount = Game.I.feel.bloodAmount * strength;
            if (amount <= 0f) return;
            var exit = ExitPoint(point, direction, body);

            // Feiner Nebel steht einen Augenblick in der Luft.
            for (int i = Mathf.CeilToInt(5f * amount); i > 0; i--)
                Emit(puffs, exit, direction * Random.Range(1f, 4.5f) + Random.insideUnitSphere * 0.6f, Random.Range(0.02f, 0.07f), Random.Range(0.14f, 0.34f), bloodColor * Random.Range(0.8f, 1.15f));
            for (int i = Mathf.RoundToInt(26f * amount); i > 0; i--)
                Emit(drops, exit + Random.insideUnitSphere * 0.03f, Cone(direction, 0.32f) * Random.Range(2.5f, 9f), Random.Range(0.004f, 0.013f), Random.Range(0.18f, 0.5f), bloodColor * Random.Range(0.75f, 1.15f));
            for (int i = Mathf.RoundToInt(7f * amount); i > 0; i--)
                Emit(drops, point, Cone(-direction, 0.6f) * Random.Range(0.6f, 2.4f), Random.Range(0.004f, 0.011f), Random.Range(0.15f, 0.35f), bloodColor * Random.Range(0.75f, 1.1f));

            // Der Kern des Kegels trifft die Wand dahinter: ein großer Fleck in der Mitte, viele kleine rundherum.
            Spray(exit, direction, 0.03f, Random.Range(0.26f, 0.42f) * Mathf.Sqrt(amount));
            for (int i = Mathf.CeilToInt(9f * amount); i > 0; i--)
                Spray(exit, direction, 0.3f, Random.Range(0.05f, 0.17f));

            // Schwere Tropfen fallen in Bögen zu Boden.
            for (int i = Mathf.CeilToInt(9f * amount); i > 0; i--)
                Throw(exit, Cone(direction, 0.45f) * Random.Range(0.8f, 5f) + Vector3.up * Random.Range(0f, 1.2f), Random.Range(0.006f, 0.014f));
            for (int i = Mathf.CeilToInt(3f * amount); i > 0; i--)
                Throw(point, Cone(-direction, 0.7f) * Random.Range(0.3f, 1.6f), Random.Range(0.005f, 0.01f));
        }

        static Vector3 Cone(Vector3 direction, float spread) => (direction + Random.insideUnitSphere * spread).normalized;

        static Vector3 ExitPoint(Vector3 point, Vector3 direction, Collider body)
        {
            if (body != null && body.Raycast(new Ray(point + direction * 1.2f, -direction), out var hit, 1.2f)) return hit.point;
            return point + direction * BodyDepth;
        }

        /// <summary>Schneller Spritzer: fliegt gerade und zeichnet die Fläche dahinter.</summary>
        void Spray(Vector3 from, Vector3 direction, float spread, float size)
        {
            var way = Cone(direction, spread);
            if (!Physics.Raycast(from, way, out var hit, SprayReach, BloodMask, QueryTriggerInteraction.Ignore)) return;
            // Auf dem Weg verteilt es sich: weiter weg kleiner.
            Splash(hit, way, size * Mathf.Lerp(1f, 0.5f, hit.distance / SprayReach), hit.distance / SpraySpeed);
        }

        /// <summary>Ein sichtbarer Tropfen auf seiner Flugbahn. Die Bahn steht beim Abflug fest, der Fleck erscheint bei der Landung.</summary>
        void Throw(Vector3 from, Vector3 velocity, float size)
        {
            Vector3 at = from, speed = velocity;
            for (float t = 0f; t < ArcTime; t += ArcStep)
            {
                var next = at + speed * ArcStep + Physics.gravity * (0.5f * ArcStep * ArcStep);
                if (Physics.Linecast(at, next, out var hit, BloodMask, QueryTriggerInteraction.Ignore))
                {
                    float flight = t + ArcStep * hit.distance / Mathf.Max(1e-4f, Vector3.Distance(at, next));
                    Emit(beads, from, velocity, size, Mathf.Max(0.02f, flight), bloodColor * Random.Range(0.85f, 1.1f));
                    Splash(hit, speed.normalized, size * Random.Range(4.5f, 10f), flight);
                    return;
                }
                at = next;
                speed += Physics.gravity * ArcStep;
            }
            Emit(beads, from, velocity, size, ArcTime, bloodColor);
        }

        /// <summary>Fleck, wo Blut auftrifft. Je flacher der Winkel, desto länger zieht er sich.</summary>
        void Splash(RaycastHit hit, Vector3 way, float size, float delay)
        {
            if (!Skin.Find(ref hit, way)) return;
            if (hit.rigidbody != null && !hit.rigidbody.isKinematic) return;
            if (hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point)) return;

            float steep = Mathf.Abs(Vector3.Dot(way, hit.normal));
            var along = Vector3.ProjectOnPlane(way, hit.normal);
            bool pulled = steep < 0.88f && splashMeshes.Length > 0;
            float stretch = pulled ? Mathf.Min(MaxStretch, 1f / Mathf.Max(0.1f, steep)) : 1f;
            // Die Menge bleibt gleich: länger heißt schmaler.
            float narrow = 1f / Mathf.Sqrt(stretch);
            float room = Room(hit, pulled ? along : Vector3.zero, size * narrow, size * narrow * stretch);
            if (room <= 0f) return;
            size *= room;
            var meshes = pulled ? splashMeshes : splatMeshes;
            Put(splats, ref nextSplat, meshes[Random.Range(0, meshes.Length)], hit, pulled ? along : Vector3.zero, new Vector3(size * narrow, 1f, size * narrow * stretch), 0.05f, float.PositiveInfinity, delay);

            if (size > 0.2f && Mathf.Abs(hit.normal.y) < 0.35f)
                for (int i = Random.Range(1, 4); i > 0; i--) Run(hit, size, delay);
        }

        static bool Backed(in RaycastHit hit, Vector3 offset) =>
            hit.collider.TryGetComponent<Skin>(out var skin) ? skin.Under(hit.point + offset, hit.normal) : Physics.Raycast(hit.point + offset + hit.normal * 0.05f, -hit.normal, out var behind, 0.07f, BloodMask, QueryTriggerInteraction.Ignore)
            && Vector3.Dot(behind.normal, hit.normal) > 0.95f
            && !(behind.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(behind.point));

        /// <summary>An der Wand läuft es langsam herunter, höchstens bis zur nächsten Kante.</summary>
        void Run(in RaycastHit hit, float size, float delay)
        {
            var down = Vector3.ProjectOnPlane(Vector3.down, hit.normal).normalized;
            var side = Vector3.Cross(hit.normal, down) * (Random.Range(-0.3f, 0.3f) * size);
            float length = 0f, wanted = Random.Range(0.5f, 1.7f) * size;
            while (length < wanted && Backed(hit, side + down * (length + 0.06f))) length += 0.06f;
            if (length < 0.06f || runMesh == null) return;
            Put(runs, ref nextRun, runMesh, At(hit, side), -down, new Vector3(Random.Range(0.6f, 1.2f), 1f, length), Random.Range(2.5f, 6f), float.PositiveInfinity, delay + Random.Range(0.1f, 0.6f));
        }

        static RaycastHit At(RaycastHit hit, Vector3 aside)
        {
            hit.point += aside;
            return hit;
        }

        void Put(Stain[] stains, ref int next, Mesh mesh, in RaycastHit hit, Vector3 along, Vector3 size, float grow, float life, float delay)
        {
            ref var stain = ref stains[next];
            Vector3 point = hit.point, normal = hit.normal;
            stain.On = Anchor.To(hit.collider);
            // Leicht gestaffelter Abstand, damit übereinanderliegende Flecken nicht flimmern.
            float lift = (stains == runs ? 0.0022f : stains == pools ? 0.0135f : 0.002f) + 0.00004f * next;
            next = (next + 1) % stains.Length;
            var turn = along.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(along, normal) : Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            stain.Shape.sharedMesh = mesh;
            stain.Look.sharedMaterial = wetness[0];
            stain.Shade = 0;
            stain.Size = size;
            stain.Grow = grow;
            stain.Life = life;
            stain.Age = -delay;
            stain.Busy = true;
            stain.Body.SetPositionAndRotation(point + normal * lift, turn);
            stain.Body.gameObject.SetActive(false);
        }

        void UpdateBlood(float dt)
        {
            Tend(splats, dt);
            Tend(runs, dt);
            Tend(pools, dt);
        }

        void Tend(Stain[] stains, float dt)
        {
            for (int i = 0; i < stains.Length; i++)
            {
                ref var stain = ref stains[i];
                if (!stain.Busy) continue;
                stain.Age += dt;
                if (stain.Age < 0f) continue;

                float grown = Mathf.Clamp01(stain.Age / stain.Grow);
                float fade = Mathf.Clamp01((stain.Life - stain.Age) / PoolFade);
                if (stain.Age - dt < stain.Grow || fade < 1f || !stain.Body.gameObject.activeSelf)
                {
                    float spread = 1f - (1f - grown) * (1f - grown) * (1f - grown);
                    var size = stain.Size;
                    // Ein Rinnsal wird nur länger, alles andere breitet sich aus.
                    if (stains != runs) size.x *= Mathf.Max(0.01f, spread * fade);
                    size.z *= Mathf.Max(0.01f, spread * fade);
                    stain.Body.localScale = size;
                    stain.Body.gameObject.SetActive(fade > 0f);
                }
                if (fade <= 0f)
                {
                    stain.Busy = false;
                    continue;
                }

                // Lachen bleiben länger feucht.
                int shade = Mathf.Min(Shades - 1, (int)(stain.Age / (stains == pools ? DryTime * 2f : DryTime) * Shades));
                if (shade != stain.Shade) stain.Look.sharedMaterial = wetness[stain.Shade = shade];
                if (shade == Shades - 1 && float.IsPositiveInfinity(stain.Life)) stain.Busy = false;
            }
        }

        // --- Am Körper und am Boden ----------------------------------------------

        /// <summary>Einschuss und Austritt, haften am Körperteil. Der Austritt ist deutlich größer.</summary>
        public void Wound(Vector3 point, Vector3 normal, Transform bone, Vector3 direction, Collider body = null)
        {
            if (Game.I.feel.bloodAmount <= 0f) return;
            // Die Trefferfläche ist etwas größer als der Körper, die Wunde gehört auf das, was man sieht.
            var part = bone.GetComponent<Hitbox>();
            if (part == null) return;
            bool there = Skin.CastBody(part, point - direction * 0.1f, direction, 0.6f, out var entry, out var facing);
            if (!there && body != null)
            {
                var inward = (body.bounds.center - point).normalized;
                there = Skin.CastBody(part, point - inward * 0.1f, inward, 0.6f, out entry, out facing);
            }
            if (there) Mark(entry, facing, bone, Random.Range(0.045f, 0.07f));
            if (Skin.CastBody(part, point + direction * 0.7f, -direction, 0.7f, out var exit, out var behind)) Mark(exit, behind, bone, Random.Range(0.11f, 0.17f));
        }

        void Mark(Vector3 point, Vector3 normal, Transform bone, float size)
        {
            int slot = nextWound;
            Place(wounds, ref nextWound, point, normal, size);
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

        /// <summary>Ein Tropfen von einem Verwundeten.</summary>
        public void Drip(Vector3 from, Vector3 moving)
        {
            if (Game.I.feel.bloodAmount <= 0f) return;
            Throw(from, moving * 0.8f + Random.insideUnitSphere * 0.25f, Random.Range(0.007f, 0.012f));
        }

        /// <summary>Schleifspur eines Körpers, der über den Boden rutscht.</summary>
        public void Smear(Vector3 above, Vector3 along, float width)
        {
            if (Game.I.feel.bloodAmount <= 0f || splashMeshes.Length == 0 || !Ground(above, out var hit)) return;
            var drag = Vector3.ProjectOnPlane(along, hit.normal);
            float length = along.magnitude * 1.8f + width;
            if (Room(hit, drag, width, length) < 1f) return;
            Put(splats, ref nextSplat, splashMeshes[Random.Range(0, splashMeshes.Length)], hit, drag, new Vector3(width, 1f, length), 0.1f, float.PositiveInfinity, 0f);
        }

        /// <summary>Langsam wachsende Lache unter der Wunde. Mehrere Teile laufen nacheinander aus, deshalb ist sie nie rund.</summary>
        public void Pool(Vector3 above)
        {
            if (Game.I.feel.bloodAmount <= 0f || !Ground(above + Vector3.up * 0.2f, out var hit)) return;
            float size = Random.Range(0.9f, 1.25f) * Mathf.Sqrt(Mathf.Min(2f, Game.I.feel.bloodAmount));
            float turn = Random.Range(0f, 360f);
            Puddle(hit, size, 0f);
            for (int i = 0; i < 2; i++)
            {
                turn += Random.Range(70f, 170f);
                var aside = Quaternion.AngleAxis(turn, hit.normal) * Vector3.ProjectOnPlane(Vector3.forward, hit.normal).normalized * (size * Random.Range(0.3f, 0.46f));
                if (Physics.Linecast(hit.point + hit.normal * 0.05f, hit.point + hit.normal * 0.05f + aside, BloodMask, QueryTriggerInteraction.Ignore)) continue;
                if (Ground(hit.point + aside + Vector3.up * 0.1f, out var beside) && Mathf.Abs(beside.point.y - hit.point.y) < 0.01f) Puddle(beside, size * Random.Range(0.45f, 0.7f), 1.5f + i * 1.6f);
            }
        }

        void Puddle(in RaycastHit hit, float size, float delay)
        {
            // Auf einem Tisch, einer Stufe oder an einer Kante bleibt die Lache kleiner.
            size *= Room(hit, Vector3.zero, size * 1.15f, size * 1.15f);
            if (size <= 0f) return;
            var meshes = puddleMeshes.Length > 0 ? puddleMeshes : splatMeshes;
            Put(pools, ref nextPool, meshes[Random.Range(0, meshes.Length)], hit, Vector3.zero, new Vector3(size * Random.Range(0.8f, 1.15f), 1f, size), PoolGrowTime, PoolLifetime, delay);
        }

        static bool Ground(Vector3 above, out RaycastHit hit) =>
            Physics.Raycast(above, Vector3.down, out hit, 2f, BloodMask, QueryTriggerInteraction.Ignore) && (hit.rigidbody == null || hit.rigidbody.isKinematic) && Skin.Find(ref hit, Vector3.down);

        // --- Aufräumen -------------------------------------------------------------

        static void Wipe(ref Stain stain)
        {
            stain.Busy = false;
            stain.Body.gameObject.SetActive(false);
        }

        void WipeAll()
        {
            foreach (var stains in new[] { splats, runs, pools })
                for (int i = 0; i < stains.Length; i++) Wipe(ref stains[i]);
            foreach (var wound in wounds) wound.gameObject.SetActive(false);
        }

        void WipeOn(Bounds area)
        {
            foreach (var stains in new[] { splats, runs })
                for (int i = 0; i < stains.Length; i++)
                    if (area.Contains(stains[i].Body.position)) Wipe(ref stains[i]);
        }

        void WipeNear(PerforatedPanel panel, Vector3 entry, Vector3 exit)
        {
            foreach (var stains in new[] { splats, runs })
                for (int i = 0; i < stains.Length; i++)
                {
                    if (!stains[i].Busy && !stains[i].Body.gameObject.activeSelf) continue;
                    // Bei einem Rinnsal zählt auch das untere Ende.
                    Vector3 at = stains[i].Body.position, end = stains == runs ? at - stains[i].Body.forward * stains[i].Size.z : at;
                    if (Hangs(panel, at, entry, exit) || Hangs(panel, end, entry, exit) || Hangs(panel, (at + end) * 0.5f, entry, exit)) Wipe(ref stains[i]);
                }
        }

        static bool Hangs(PerforatedPanel panel, Vector3 at, Vector3 entry, Vector3 exit) =>
            Mathf.Min((at - entry).sqrMagnitude, (at - exit).sqrMagnitude) < 0.25f && panel.IsOpen(at);

        static int Count(Stain[] stains)
        {
            int count = 0;
            foreach (var stain in stains) if (stain.Body.gameObject.activeSelf) count++;
            return count;
        }

        /// <summary>Sichtbare Flecken auf Wänden und Böden, ohne Lachen und Rinnsale.</summary>
        public int ActiveSplats => Count(splats);
        public int ActiveRuns => Count(runs);
        public int ActivePools => Count(pools);
        public int ActiveWounds
        {
            get
            {
                int count = 0;
                foreach (var wound in wounds) if (wound.gameObject.activeSelf) count++;
                return count;
            }
        }
        /// <summary>Länge zu Breite des längsten Flecks.</summary>
        public float LongestStretch
        {
            get
            {
                float most = 0f;
                foreach (var stain in splats) if (stain.Body.gameObject.activeSelf) most = Mathf.Max(most, stain.Size.z / stain.Size.x);
                return most;
            }
        }
    }
}
