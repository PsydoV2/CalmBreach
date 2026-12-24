using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace CalmBreach
{
    /// <summary>Woraus ein Möbelteil ist. Bestimmt, wie es bricht und klingt.</summary>
    public enum Stuff { Holz, Metall, Stoff, Papier, Keramik }

    /// <summary>
    /// Möbel, Bild oder Lampe aus einzelnen Teilen. Bis zum ersten Treffer ist es zusammengefasst und kostet nichts. Danach zählt jedes Teil für sich:
    /// Bretter splittern, Bücher fliegen heraus, und was seinen Halt verliert, fällt. Druckwellen reißen alles auf, was ihnen offen liegt.
    /// Die Teile trägt der Aufbau im Editor ein.
    /// </summary>
    public sealed class Smashable : MonoBehaviour
    {
        [Serializable]
        public struct Piece
        {
            public Mesh mesh;
            public Material material;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
            [Tooltip("Leer bei reiner Zierde")] public Collider shape;
            public Renderer view;
            public Stuff stuff;
            [Tooltip("Quader: zerfällt in Bretter")] public bool box;
            [Tooltip("Leuchtet: Geht es kaputt, erlischt das Licht daneben")] public bool glows;
            public bool shadows;
        }

        const float Near = 0.012f; // so dicht beieinander hält ein Teil das andere
        const float Contact = 0.05f;
        const float DecorHealth = 12f, MaxHealth = 520f;
        const float LampReach = 0.75f;
        const int WorldMask = Layers.ShotMask & ~(1 << Layers.Target);

        public Piece[] pieces = new Piece[0];
        [Tooltip("Zusammengefasste Ansicht, solange alles heil ist")] public Renderer[] whole = new Renderer[0];
        [Tooltip("Körper, die mehrere Teile zugleich umhüllen")] public Collider[] shells = new Collider[0];
        [Min(0.1f)] public float toughness = 1f;

        static readonly List<Smashable> all = new List<Smashable>();
        static readonly Collider[] touched = new Collider[24];
        static readonly RaycastHit[] crossed = new RaycastHit[24];
        static Light[] lamps;
        static Game lit; // zu welcher Karte die Lampen gehören

        /// <summary>Alles, was sich über ein Teil erst beim ersten Treffer zu wissen lohnt.</summary>
        sealed class State
        {
            public Matrix4x4 ToWorld, ToPiece;
            public Bounds Local, World; // im Koordinatensystem des Möbels und der Welt
            public float Volume, Health;
            public bool Gone;
            public int Owner = -1, Group = -1;
            public readonly List<int> Links = new List<int>();
            public readonly List<Collider> Under = new List<Collider>(), Beside = new List<Collider>();
            public Renderer View;
        }

        sealed class Group
        {
            public bool Grounded, Pinned, Lopsided;
        }

        State[] states;
        readonly List<Group> groups = new List<Group>();
        readonly List<Light> dark = new List<Light>();
        readonly List<Bounds> lost = new List<Bounds>();
        readonly List<GameObject> loose = new List<GameObject>();
        Bounds area;
        int left;

        public static IReadOnlyList<Smashable> All => all;
        /// <summary>Teile, die noch an ihrem Platz sind.</summary>
        public int Left => states == null ? pieces.Length : left;
        public bool Damaged => states != null && left < pieces.Length;
        public Bounds Area => area;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            all.Clear();
            lamps = null;
        }

        void Awake()
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                var bounds = Moved(pieces[i].mesh.bounds, transform.localToWorldMatrix * Pose(pieces[i]));
                if (i == 0) area = bounds;
                else area.Encapsulate(bounds);
            }
            left = pieces.Length;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        static Matrix4x4 Pose(in Piece piece) => Matrix4x4.TRS(piece.position, piece.rotation, piece.scale);

        static Bounds Moved(Bounds bounds, in Matrix4x4 matrix)
        {
            var extents = bounds.extents;
            var reach = new Vector3();
            for (int row = 0; row < 3; row++) reach[row] = Mathf.Abs(matrix[row, 0]) * extents.x + Mathf.Abs(matrix[row, 1]) * extents.y + Mathf.Abs(matrix[row, 2]) * extents.z;
            return new Bounds(matrix.MultiplyPoint3x4(bounds.center), reach * 2f);
        }

        // --- Treffer -------------------------------------------------------------------

        /// <summary>Eine Kugel flog von from nach to. Jedes Teil auf dem Weg bekommt sie ab, auch Zierde ohne eigenen Körper.</summary>
        public static void Shoot(Vector3 from, Vector3 to, Vector3 direction, float damage, float impact)
        {
            float length = Vector3.Distance(from, to) + 0.05f;
            for (int i = all.Count - 1; i >= 0; i--)
                if (i < all.Count && all[i].left > 0 && Crosses(all[i].area, from, direction, length, out _)) all[i].Pierce(from, direction, length, damage, impact);
        }

        void Pierce(Vector3 from, Vector3 direction, float length, float damage, float impact)
        {
            Prepare();
            bool broken = false;
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];
                if (state.Gone || !Crosses(state.World, from, direction, length, out _)) continue;
                if (!Crosses(pieces[i].mesh.bounds, state.ToPiece.MultiplyPoint3x4(from), state.ToPiece.MultiplyVector(direction), length, out float at)) continue;
                var point = from + direction * at;
                float push = Mathf.Max(0.5f, impact);
                // Bücher und Kleinkram springen dem Schützen entgegen, wenn dahinter kein Platz ist.
                bool small = pieces[i].shape == null && state.Volume < 0.03f;
                var velocity = small ? direction * (Random.Range(-1.9f, 0.4f) * push) + Vector3.up * Random.Range(0.8f, 2f) + Random.insideUnitSphere * 0.8f : direction * (1.7f * push) + Vector3.up * 0.5f;
                if (Hurt(i, damage, point, velocity, point - direction * 0.15f, 2f * push)) broken = true;
                else if (pieces[i].stuff == Stuff.Holz) Splinter(i, point, direction);
            }
            if (broken) Settle();
        }

        static int splinterFrame, splinters;

        /// <summary>Das Brett hält noch, aber die Kugel reißt Späne heraus.</summary>
        void Splinter(int index, Vector3 point, Vector3 direction)
        {
            if (splinterFrame != Time.frameCount) splinters = 0;
            splinterFrame = Time.frameCount;
            if (splinters++ >= 3) return;
            var fx = Game.I.fx;
            for (int side = -1; side <= 1; side += 2)
                fx.Rubble.Split(point + direction * (side * 0.03f), Random.rotation, new Vector3(Random.Range(0.08f, 0.19f), Random.Range(0.012f, 0.03f), 0.01f), pieces[index].material, fx.rawWood, direction * (side * Random.Range(0.8f, 2.2f)) + Vector3.up * Random.Range(0.3f, 1.4f) + Random.insideUnitSphere * 0.6f, 500f, Stuff.Holz, point, 1f);
            fx.Shards(point, -direction, fx.rawWood != null ? fx.ColorOf(fx.rawWood) : Color.white, 5);
        }

        /// <summary>Strahl gegen Kasten. direction darf jede Länge haben, at zählt in deren Einheiten.</summary>
        static bool Crosses(in Bounds bounds, Vector3 from, Vector3 direction, float length, out float at)
        {
            Vector3 min = bounds.min, max = bounds.max;
            float enter = 0f, leave = length;
            at = 0f;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(direction[axis]) < 1e-7f)
                {
                    if (from[axis] < min[axis] || from[axis] > max[axis]) return false;
                    continue;
                }
                float a = (min[axis] - from[axis]) / direction[axis], b = (max[axis] - from[axis]) / direction[axis];
                enter = Mathf.Max(enter, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
                if (enter > leave) return false;
            }
            at = enter;
            return true;
        }

        /// <summary>Druckwelle. Wände schützen, andere Möbel nicht.</summary>
        public static void Blast(Vector3 point, float radius, float power)
        {
            radius *= Mathf.Sqrt(Mathf.Max(0.01f, Game.I.feel.blastForce));
            power *= Game.I.feel.blastForce;
            if (power <= 0f) return;
            foreach (var one in all.ToArray())
                if (one.left > 0 && one.area.SqrDistance(point) < radius * radius) one.Suffer(point, radius, power);
        }

        void Suffer(Vector3 point, float radius, float power)
        {
            Prepare();
            bool broken = false;
            for (int i = 0; i < states.Length; i++)
            {
                var state = states[i];
                if (state.Gone) continue;
                var nearest = state.World.ClosestPoint(point);
                float distance = Vector3.Distance(nearest, point);
                if (distance >= radius) continue;
                float strength = Mathf.Pow(1f - distance / radius, 1.2f);
                if (power * strength < DecorHealth || !Exposed(point, state.World.center) && !Exposed(point, nearest)) continue;
                var way = (state.World.center - point).normalized;
                broken |= Hurt(i, power * strength, nearest, (way + Vector3.up * 0.25f) * Mathf.Lerp(1.4f, 6.5f, strength), point, Mathf.Lerp(1.5f, 6f, strength));
            }
            if (broken) Settle();
        }

        /// <summary>Liegt dazwischen nichts, was die Druckwelle aufhält?</summary>
        public static bool Exposed(Vector3 from, Vector3 to)
        {
            var way = to - from;
            float length = way.magnitude;
            if (length < 0.05f) return true;
            int count = Physics.RaycastNonAlloc(from, way / length, crossed, length - 0.02f, WorldMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = crossed[i].collider;
                if (hit.TryGetComponent<PerforatedPanel>(out var panel) && (panel.IsOpen(crossed[i].point) || panel.GetComponentInParent<Door>() is Door door && door.Breached)) continue;
                if (hit.GetComponentInParent<Smashable>() != null || hit.GetComponentInParent<Breakable>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>Gibt zurück, ob das Teil dabei zerbricht oder abfällt.</summary>
        bool Hurt(int index, float damage, Vector3 point, Vector3 velocity, Vector3 origin, float force)
        {
            var state = states[index];
            state.Health -= damage / (toughness * Mathf.Max(0.05f, Game.I.feel.furnitureStrength));
            if (state.Health > 0f) return false;
            // Zierde fliegt am Stück davon, tragende Teile zerbrechen.
            bool shatter = pieces[index].shape != null || state.Volume > 0.006f || pieces[index].stuff == Stuff.Keramik && force > 1.4f;
            Remove(index, velocity, origin, force, shatter, point);
            return true;
        }

        // --- Zerlegen --------------------------------------------------------------------

        void Remove(int index, Vector3 velocity, Vector3 origin, float force, bool shatter, Vector3 point)
        {
            if (left == pieces.Length) Unpack();
            var state = states[index];
            var piece = pieces[index];
            var game = Game.I;
            state.Gone = true;
            left--;
            lost.Add(state.World);
            if (state.View != null) state.View.enabled = false;
            if (piece.shape != null)
            {
                piece.shape.enabled = false;
                game.fx.ClearOn(state.World);
            }

            var rotation = state.ToWorld.rotation;
            var scale = state.ToWorld.lossyScale;
            var bounds = piece.mesh.bounds;
            var center = state.World.center;
            var size = Vector3.Scale(bounds.size, scale);
            float density = piece.stuff switch { Stuff.Metall => 1500f, Stuff.Stoff => 130f, Stuff.Papier => 400f, Stuff.Keramik => 1100f, _ => 520f };
            var rubble = game.fx.Rubble;
            var color = game.fx.ColorOf(piece.material);
            if (!shatter)
            {
                rubble.Throw(piece.mesh, piece.material, null, state.ToWorld.MultiplyPoint3x4(Vector3.zero), rotation, scale, velocity + Random.insideUnitSphere * 0.4f, density, piece.stuff, 2f + force * 2f);
                if (force > 0.5f) game.fx.Shards(point, velocity, color, 2);
            }
            else
            {
                float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), volume = state.Volume;
                if (piece.stuff == Stuff.Stoff)
                {
                    // Polster reißen in Fetzen
                    int lumps = Mathf.Clamp(Mathf.RoundToInt(volume * 60f), 2, 6);
                    for (int i = 0; i < lumps; i++)
                    {
                        var at = state.ToWorld.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, Random.insideUnitSphere) * 0.8f);
                        rubble.Throw(piece.mesh, piece.material, null, at, rotation * Random.rotation, scale * Random.Range(0.22f, 0.42f), velocity * Random.Range(0.4f, 1f) + (at - origin).normalized * force * 0.5f, density, piece.stuff);
                    }
                    game.fx.Dust(center, Vector3.up, 10);
                }
                else if (piece.stuff == Stuff.Keramik)
                {
                    for (int i = Mathf.Clamp(Mathf.RoundToInt(volume * 120f), 3, 9); i > 0; i--)
                    {
                        var at = state.ToWorld.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, Random.insideUnitSphere));
                        rubble.Chunk(at, Random.onUnitSphere, Random.Range(0.05f, 0.09f) + 0.25f * Mathf.Min(0.5f, Mathf.Pow(volume, 0.34f)), 0.02f, piece.material, piece.material, velocity * Random.Range(0.4f, 1f) + Random.insideUnitSphere * force);
                    }
                    game.fx.Shards(center, velocity, color, 14);
                }
                else if (!piece.box) rubble.Throw(piece.mesh, piece.material, null, state.ToWorld.MultiplyPoint3x4(Vector3.zero), rotation, scale, velocity, density, piece.stuff);
                else
                {
                    var middle = state.ToWorld.MultiplyPoint3x4(bounds.center);
                    var edge = piece.stuff == Stuff.Holz ? game.fx.rawWood : null;
                    if (thin > 0.11f) rubble.Burst(middle, rotation, size, piece.material, edge, velocity * 0.6f, density, piece.stuff, origin, force);
                    else
                    {
                        var (axes, sorted) = Sorted(rotation, size);
                        rubble.Split(middle, axes, sorted, piece.material, edge, velocity * 0.6f, density, piece.stuff, origin, force);
                    }
                }
                if (piece.stuff == Stuff.Holz)
                {
                    game.fx.Shards(point, velocity, color, 8);
                    if (game.fx.rawWood != null) game.fx.Shards(point, velocity, game.fx.ColorOf(game.fx.rawWood), 8);
                    game.fx.Dust(point, velocity.normalized, 4);
                }
                Crack(piece.stuff, volume, center);
            }
            if (piece.stuff == Stuff.Metall && force > 1f) game.fx.Sparks(point, velocity, 6);
            if (piece.glows) Extinguish(center);
        }

        static float crackAt;
        static int cracks;

        static void Crack(Stuff stuff, float volume, Vector3 at)
        {
            if (Time.time > crackAt + 0.05f || Time.time < crackAt) cracks = 0;
            crackAt = Time.time;
            if (++cracks > 3) return;
            var sounds = Game.I.sounds;
            var clips = stuff switch { Stuff.Holz => sounds.woodBreak, Stuff.Metall => sounds.impactMetal, Stuff.Keramik => sounds.shatter, _ => sounds.impactBody };
            if (clips == null || clips.Length == 0) return;
            Game.I.sound.Play(clips, Game.I.feel.volumeMechanics * Mathf.Lerp(0.55f, 1.1f, volume * 30f), 0.09f, at);
            Game.I.Noise(at, 9f);
        }

        /// <summary>Achsen so gedreht, dass X die längste und Z die dünnste Seite ist.</summary>
        static (Quaternion axes, Vector3 size) Sorted(Quaternion rotation, Vector3 size)
        {
            int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            int a = (thin + 1) % 3, b = (thin + 2) % 3;
            if (size[a] < size[b]) (a, b) = (b, a);
            Vector3 forward = Vector3.zero, up = Vector3.zero;
            forward[thin] = 1f;
            up[b] = 1f;
            return (rotation * Quaternion.LookRotation(forward, up), new Vector3(size[a], size[b], size[thin]));
        }

        /// <summary>Ersetzt die zusammengefasste Ansicht durch einzelne Teile.</summary>
        void Unpack()
        {
            foreach (var view in whole) if (view != null) view.enabled = false;
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].view != null)
                {
                    states[i].View = pieces[i].view;
                    continue;
                }
                var part = new GameObject("Teil") { layer = gameObject.layer };
                part.transform.SetParent(transform, false);
                part.transform.SetLocalPositionAndRotation(pieces[i].position, pieces[i].rotation);
                part.transform.localScale = pieces[i].scale;
                part.AddComponent<MeshFilter>().sharedMesh = pieces[i].mesh;
                var view = part.AddComponent<MeshRenderer>();
                view.sharedMaterial = pieces[i].material;
                view.shadowCastingMode = pieces[i].shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                states[i].View = view;
                loose.Add(part);
            }
        }

        void Extinguish(Vector3 at)
        {
            if (lamps == null || lit != Game.I) lamps = Array.FindAll(FindObjectsByType<Light>(), l => l.type != LightType.Directional && l.GetComponentInParent<FxDirector>() == null && l.GetComponentInParent<Enemy>() == null && l.GetComponentInParent<PlayerController>() == null);
            lit = Game.I;
            Light nearest = null;
            float reach = LampReach;
            foreach (var lamp in lamps)
            {
                if (lamp == null || !lamp.enabled) continue;
                float distance = Vector3.Distance(lamp.transform.position, at);
                if (distance > reach) continue;
                reach = distance;
                nearest = lamp;
            }
            if (nearest == null) return;
            nearest.enabled = false;
            dark.Add(nearest);
            Game.I.fx.Sparks(at, Vector3.down, 16);
        }

        // --- Halt --------------------------------------------------------------------------

        void Prepare()
        {
            if (states != null) return;
            states = new State[pieces.Length];
            left = pieces.Length;
            Physics.SyncTransforms();
            for (int i = 0; i < pieces.Length; i++)
            {
                var pose = Pose(pieces[i]);
                var state = states[i] = new State { ToWorld = transform.localToWorldMatrix * pose };
                state.ToPiece = state.ToWorld.inverse;
                state.Local = Moved(pieces[i].mesh.bounds, pose);
                state.World = Moved(pieces[i].mesh.bounds, state.ToWorld);
                var size = Vector3.Scale(pieces[i].mesh.bounds.size, state.ToWorld.lossyScale);
                state.Volume = Mathf.Abs(size.x * size.y * size.z);
            }
            for (int i = 0; i < states.Length; i++)
            {
                var reach = states[i].Local;
                reach.Expand(Near * 2f);
                for (int j = i + 1; j < states.Length; j++)
                {
                    if (!reach.Intersects(states[j].Local)) continue;
                    states[i].Links.Add(j);
                    states[j].Links.Add(i);
                }
            }
            for (int i = 0; i < states.Length; i++)
            {
                if (pieces[i].shape == null) states[i].Owner = OwnerOf(i);
                float hard = pieces[i].stuff switch { Stuff.Metall => 4f, Stuff.Stoff => 1.6f, Stuff.Keramik => 0.6f, _ => 1f };
                float strong = pieces[i].shape == null ? DecorHealth + 320f * states[i].Volume : 45f + 3200f * states[i].Volume;
                states[i].Health = pieces[i].glows ? DecorHealth : Mathf.Min(MaxHealth, strong) * hard;
            }
            // Zwei Teile dürfen sich nicht gegenseitig halten.
            for (int i = 0; i < states.Length; i++)
            {
                int at = states[i].Owner;
                for (int guard = 0; at >= 0 && guard < states.Length; guard++)
                {
                    if (at == i) { states[i].Owner = -1; break; }
                    at = states[at].Owner;
                }
            }
            for (int i = 0; i < states.Length; i++) FindContacts(i);
            foreach (var part in Clusters())
            {
                var group = new Group();
                foreach (int i in part)
                {
                    states[i].Group = groups.Count;
                    group.Grounded |= states[i].Under.Count > 0;
                }
                groups.Add(group);
                if (group.Grounded) group.Lopsided = !Balanced(part);
                // Hängt es scheinbar frei, fehlt nur die Berührung im Modell. Dann hält es, bis darunter etwas wegbricht.
                else group.Pinned = !part.Exists(i => states[i].Beside.Count > 0);
            }
        }

        /// <summary>Worauf ein Zierteil steht. Sonst das größte Teil, an dem es sitzt.</summary>
        int OwnerOf(int index)
        {
            var self = states[index].Local;
            int best = -1;
            float top = 0f;
            foreach (int other in states[index].Links)
            {
                var below = states[other].Local;
                if (below.max.y < self.min.y - 0.025f || below.max.y > self.min.y + 0.02f) continue;
                float over = Mathf.Min(self.max.x, below.max.x) - Mathf.Max(self.min.x, below.min.x), across = Mathf.Min(self.max.z, below.max.z) - Mathf.Max(self.min.z, below.min.z);
                if (over <= 0f || across <= 0f || over * across <= top) continue;
                top = over * across;
                best = other;
            }
            if (best >= 0) return best;
            top = states[index].Volume * 2f;
            foreach (int other in states[index].Links)
            {
                if (states[other].Volume < top) continue;
                top = states[other].Volume;
                best = other;
            }
            return best;
        }

        void FindContacts(int index)
        {
            var state = states[index];
            var world = state.World;
            var half = new Vector3(Mathf.Max(0.004f, world.extents.x - 0.01f), Contact * 0.6f, Mathf.Max(0.004f, world.extents.z - 0.01f));
            Collect(new Vector3(world.center.x, world.min.y - Contact * 0.4f, world.center.z), half, state.Under);
            if (state.Under.Count == 0) Collect(world.center, world.extents + Vector3.one * Contact, state.Beside);
        }

        void Collect(Vector3 center, Vector3 half, List<Collider> into)
        {
            int count = Physics.OverlapBoxNonAlloc(center, half, touched, Quaternion.identity, WorldMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!touched[i].transform.IsChildOf(transform) && touched[i].GetComponentInParent<Door>() == null) into.Add(touched[i]);
        }

        static bool Holds(Collider support, Vector3 at)
        {
            if (support == null || !support.gameObject.activeInHierarchy) return false;
            return support.TryGetComponent<PerforatedPanel>(out var panel) ? !panel.IsOpen(at) : support.enabled;
        }

        bool Stands(State state) => state.Under.Exists(c => Holds(c, state.World.center));

        /// <summary>Für Prüfungen: Hängt etwas ohne Berührung in der Luft oder stünde es schon heil schief?</summary>
        public (int groups, int pinned, int lopsided) Inspect()
        {
            Prepare();
            return (groups.Count, groups.FindAll(g => g.Pinned).Count, groups.FindAll(g => g.Lopsided).Count);
        }

        /// <summary>Zusammenhängende Teile.</summary>
        List<List<int>> Clusters()
        {
            var seen = new bool[states.Length];
            var clusters = new List<List<int>>();
            for (int i = 0; i < states.Length; i++)
            {
                if (seen[i] || states[i].Gone) continue;
                var part = new List<int> { i };
                seen[i] = true;
                for (int at = 0; at < part.Count; at++)
                    foreach (int other in states[part[at]].Links)
                        if (!seen[other] && !states[other].Gone) { seen[other] = true; part.Add(other); }
                clusters.Add(part);
            }
            return clusters;
        }

        /// <summary>Liegt der Schwerpunkt über dem, was noch auf dem Boden steht?</summary>
        bool Balanced(List<int> part)
        {
            var feet = new Bounds();
            bool any = false;
            var middle = Vector3.zero;
            float weight = 0f;
            foreach (int i in part)
            {
                middle += states[i].World.center * states[i].Volume;
                weight += states[i].Volume;
                if (!Stands(states[i])) continue;
                if (any) feet.Encapsulate(states[i].World);
                else feet = states[i].World;
                any = true;
            }
            if (!any) return false;
            middle /= Mathf.Max(1e-6f, weight);
            return middle.x > feet.min.x - 0.03f && middle.x < feet.max.x + 0.03f && middle.z > feet.min.z - 0.03f && middle.z < feet.max.z + 0.03f;
        }

        bool Held(List<int> part)
        {
            var group = groups[states[part[0]].Group];
            if (group.Grounded) return group.Lopsided ? part.Exists(i => Stands(states[i])) : Balanced(part);
            return group.Pinned || part.Exists(i => states[i].Beside.Exists(c => Holds(c, states[i].World.center)));
        }

        /// <summary>Lässt alles fallen, was keinen Halt mehr hat, und sagt den Nachbarn Bescheid.</summary>
        void Settle()
        {
            for (bool changed = true; changed;)
            {
                changed = false;
                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i].Gone || states[i].Owner < 0 || !states[states[i].Owner].Gone) continue;
                    Drop(i);
                    changed = true;
                }
                if (changed) continue;
                foreach (var part in Clusters())
                {
                    if (Held(part)) continue;
                    foreach (int i in part) Drop(i);
                    changed = true;
                }
            }
            foreach (var shell in shells)
            {
                if (shell == null || !shell.enabled) continue;
                var space = shell.bounds;
                space.Expand(0.04f);
                float before = 0f, now = 0f;
                foreach (var state in states)
                {
                    if (!space.Contains(state.World.center)) continue;
                    before += state.Volume;
                    if (!state.Gone) now += state.Volume;
                }
                if (now < before * 0.45f) shell.enabled = false;
            }

            var fallen = lost.ToArray();
            lost.Clear();
            Physics.SyncTransforms();
            foreach (var gone in fallen) Undermine(gone);
        }

        void Drop(int index)
        {
            // Aus der Höhe stürzt es, am Boden sackt es nur zusammen.
            var way = Random.insideUnitSphere * 0.35f;
            Remove(index, way, states[index].World.center - way, 0.4f, false, states[index].World.center);
        }

        /// <summary>Hier war eben noch etwas. Was darauf stand, fällt.</summary>
        void Undermine(Bounds gone)
        {
            var game = Game.I;
            var above = new Bounds(new Vector3(gone.center.x, gone.max.y + 0.06f, gone.center.z), new Vector3(gone.size.x, 0.2f, gone.size.z));
            int count = Physics.OverlapBoxNonAlloc(new Vector3(gone.center.x, gone.max.y + 0.03f, gone.center.z), new Vector3(gone.extents.x, 0.03f, gone.extents.z), touched, Quaternion.identity, 1 << Layers.Target, QueryTriggerInteraction.Ignore);
            var standing = new List<Breakable>();
            for (int i = 0; i < count; i++)
                if (touched[i].TryGetComponent<Breakable>(out var deco)) standing.Add(deco);
            foreach (var deco in standing) deco.Topple();
            game.fx.Rubble.Wake(above);
            Tumbling.Release(above);
            foreach (var other in all.ToArray())
                if (other != this && other.left > 0 && other.area.Intersects(above)) other.Loosen(gone);
        }

        void Loosen(Bounds gone)
        {
            Prepare();
            bool changed = false;
            for (int i = 0; i < states.Length; i++)
            {
                var world = states[i].World;
                if (states[i].Gone || world.min.y < gone.max.y - 0.03f || world.min.y > gone.max.y + 0.08f) continue;
                if (world.min.x > gone.max.x || world.max.x < gone.min.x || world.min.z > gone.max.z || world.max.z < gone.min.z) continue;
                changed = true;
                var group = groups[states[i].Group];
                // Stand es nur darauf, hatte es beim Nachsehen schon keinen Boden mehr.
                if (!group.Grounded) group.Pinned = false;
            }
            if (changed) Settle();
        }

        // --- Schießstand ----------------------------------------------------------------------

        /// <summary>Alles wieder heil, für den Schießstand.</summary>
        public static void RestoreAll()
        {
            foreach (var one in all) one.Restore();
        }

        void Restore()
        {
            if (states == null) return;
            foreach (var part in loose) Destroy(part);
            loose.Clear();
            for (int i = 0; i < pieces.Length; i++)
            {
                if (pieces[i].view != null) pieces[i].view.enabled = true;
                if (pieces[i].shape != null) pieces[i].shape.enabled = true;
            }
            foreach (var shell in shells) if (shell != null) shell.enabled = true;
            foreach (var view in whole) if (view != null) view.enabled = true;
            foreach (var lamp in dark) if (lamp != null) lamp.enabled = true;
            dark.Clear();
            groups.Clear();
            states = null;
            left = pieces.Length;
        }
    }
}
