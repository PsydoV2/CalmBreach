using System.Collections.Generic;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Kein Toter bleibt in einer Wand oder Tür stecken: Liegt etwas Festes zwischen zwei verbundenen Körperteilen, rutscht das Glied zurück zum Körper.
    /// Wer schon ruht, fällt weiter, sobald ihm der Boden, der Tisch oder die Tür genommen wird.
    /// </summary>
    public sealed partial class TargetDummy
    {
        const int WorldMask = Layers.ShotMask & ~(1 << Layers.Target);
        const float PullSpeed = 2.6f, LookEvery = 0.1f, PullAtMost = 4f, SupportEvery = 0.4f, SupportSlack = 0.05f, Hanging = 0.25f;
        const int SlidesAtMost = 8;

        static readonly Collider[] near = new Collider[48];

        struct Caught
        {
            public int Bone;
            public Collider By;
        }

        readonly List<Caught> caught = new List<Caught>();
        Collider[] shapes;
        Collider chestShape;
        float[] support;
        float lookAt, supportAt, pulling;
        int slides;

        /// <summary>Steckt noch etwas fest.</summary>
        public bool Pinched => caught.Count > 0;

        void PrepareUnstick()
        {
            shapes = System.Array.ConvertAll(bones, b => b.GetComponent<Collider>());
            support = new float[bones.Length];
            chestShape = chestBone.GetComponent<Collider>();
        }

        /// <summary>Weckt die Toten in der Nähe, weil sich dort etwas bewegt hat.</summary>
        public static void StirNear(Vector3 point, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(point, radius, near, 1 << Layers.Target, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (near[i].TryGetComponent<Hitbox>(out var bone) && !bone.owner.Alive) bone.owner.Stir();
        }

        public void Stir()
        {
            if (Alive) return;
            limp = Mathf.Min(limp, SettleTime);
            pulling = 0f;
            slides = 0;
            Wake();
            foreach (var part in bones) part.body.WakeUp();
        }

        /// <summary>Jeden Physikschritt, solange er noch nicht ruht.</summary>
        void Untangle(float dt)
        {
            if (Time.fixedTime >= lookAt)
            {
                lookAt = Time.fixedTime + LookEvery;
                Release(false);
                if (pulling < PullAtMost)
                    for (int i = 0; i < bones.Length; i++)
                        if (Cut(i, out var wall)) LetPass(i, wall);
            }
            if (caught.Count == 0)
            {
                pulling = 0f;
                return;
            }
            pulling += dt;
            if (pulling > PullAtMost)
            {
                Release(true);
                return;
            }
            for (int i = 0; i < bones.Length; i++)
            {
                if (parents[i] < 0 || !Cut(i, out _)) continue;
                // Das ganze Glied kommt mit, sonst zöge der Arm die Hand nur in die Länge.
                var way = (shapes[parents[i]].bounds.center - shapes[i].bounds.center).normalized * PullSpeed;
                for (int part = i; part < bones.Length; part++)
                    if (part == i || Hangs(part, i)) bones[part].body.linearVelocity = Vector3.Lerp(bones[part].body.linearVelocity, way, 0.5f);
            }
        }

        bool Hangs(int part, int on)
        {
            for (int up = parents[part]; up >= 0; up = parents[up]) if (up == on) return true;
            return false;
        }

        /// <summary>Etwas Festes trennt dieses Körperteil von dem, an dem es hängt. Um eine Kante gebogen ist nicht getrennt, deshalb geht es über das Gelenk.</summary>
        bool Cut(int bone, out Collider wall)
        {
            wall = null;
            if (parents[bone] < 0) return false;
            var joint = bones[bone].transform.position;
            return Blocked(shapes[parents[bone]].bounds.center, joint, out wall) || Blocked(joint, shapes[bone].bounds.center, out wall);
        }

        static bool Blocked(Vector3 from, Vector3 to, out Collider wall)
        {
            wall = null;
            if (!Physics.Linecast(from, to, out var hit, WorldMask, QueryTriggerInteraction.Ignore) && !Physics.Linecast(to, from, out hit, WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.rigidbody != null || hit.collider.TryGetComponent<PerforatedPanel>(out var panel) && panel.IsOpen(hit.point)) return false;
            wall = hit.collider;
            return true;
        }

        void LetPass(int bone, Collider wall)
        {
            for (int part = bone; part < bones.Length; part++)
            {
                if (part != bone && !Hangs(part, bone) || caught.Exists(c => c.Bone == part && c.By == wall)) continue;
                Physics.IgnoreCollision(shapes[part], wall, true);
                caught.Add(new Caught { Bone = part, By = wall });
            }
        }

        void Release(bool all)
        {
            for (int i = caught.Count - 1; i >= 0; i--)
            {
                var one = caught[i];
                if (!all && one.By != null && one.By.enabled && StillThrough(one.Bone, one.By)) continue;
                if (one.By != null) Physics.IgnoreCollision(shapes[one.Bone], one.By, false);
                caught.RemoveAt(i);
            }
        }

        bool StillThrough(int bone, Collider wall)
        {
            for (int up = bone; up >= 0; up = parents[up]) if (Cut(up, out var by) && by == wall) return true;
            Transform own = shapes[bone].transform, other = wall.transform;
            return Physics.ComputePenetration(shapes[bone], own.position, own.rotation, wall, other.position, other.rotation, out _, out float deep) && deep > 0.02f;
        }

        // --- Ruhe --------------------------------------------------------------------

        void Rest()
        {
            resting = true;
            Release(true);
            for (int i = 0; i < bones.Length; i++)
            {
                support[i] = Below(i);
                bones[i].body.Sleep();
            }
            supportAt = Time.fixedTime + Random.value * SupportEvery;
        }

        /// <summary>Eingeklemmt zwischen Möbel und Wand oder an einer Lehne hängend: ein sanfter Schub dorthin, wo Platz ist. false, wenn er richtig liegt.</summary>
        bool SlideOff()
        {
            int chestIndex = System.Array.IndexOf(bones, chestBone);
            if (slides >= SlidesAtMost || Mathf.Min(Below(0) - shapes[0].bounds.extents.y, Below(chestIndex) - chestShape.bounds.extents.y) < Hanging) return false;
            slides++;
            var from = chestShape.bounds.center;
            var best = Vector3.zero;
            float far = 0f, turn = Random.Range(0f, 45f);
            for (int i = 0; i < 8; i++)
            {
                var way = Quaternion.Euler(0f, turn + 45f * i, 0f) * Vector3.forward;
                float free = Physics.Raycast(from, way, out var hit, 1.6f, WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 1.6f;
                if (free <= far) continue;
                far = free;
                best = way;
            }
            limp = SettleTime * 0.6f;
            Wake();
            foreach (var part in bones)
            {
                part.body.WakeUp();
                part.body.linearVelocity = best * (1.1f + 0.15f * slides) + Vector3.up * (0.12f * slides);
            }
            return true;
        }

        float Below(int bone) => Physics.Raycast(shapes[bone].bounds.center, Vector3.down, out var hit, 3f, WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : 3f;

        /// <summary>Schlafende Körper merken nicht, wenn unter ihnen etwas verschwindet.</summary>
        void WatchSupport()
        {
            if (Time.fixedTime < supportAt) return;
            supportAt = Time.fixedTime + SupportEvery;
            for (int i = 0; i < bones.Length; i++)
                if (Below(i) > support[i] + SupportSlack)
                {
                    Stir();
                    return;
                }
        }
    }
}
