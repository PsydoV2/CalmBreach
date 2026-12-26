using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>
    /// Waffenwerkbank im Schießstand, F öffnet die Ausrüstung. An der Lochwand hängen alle freigeschalteten Waffen so,
    /// wie sie gerade umgebaut und lackiert sind. Die beiden, die der Spieler trägt, fehlen dort.
    /// </summary>
    public sealed class Workbench : Station
    {
        [Tooltip("Haken für die Primärwaffen, danach die für die Zweitwaffen. Vorne zeigt der Lauf hin, rechts liegt die Wand.")] public Transform[] hooks;
        [Tooltip("Längere Waffen werden auf diese Länge verkleinert")] public float room = 1.3f;

        readonly Dictionary<Transform, (string look, GameObject model)> hung = new Dictionary<Transform, (string, GameObject)>();
        Arsenal arsenal;

        public override string UseHint => "Ausrüstung anpassen";
        public override void Open() => Game.I.hud.LoadoutOpen = true;

        /// <summary>Namen der Waffen, die gerade an der Wand hängen.</summary>
        public IEnumerable<string> Hanging => hung.Values.Where(h => h.model != null).Select(h => h.model.name);

        void OnEnable()
        {
            Arsenal.Changed += Refresh;
            Career.Changed += Refresh;
        }

        void OnDisable()
        {
            Arsenal.Changed -= Refresh;
            Career.Changed -= Refresh;
        }

        void OnDestroy()
        {
            foreach (var hook in hung.Keys.ToArray()) Take(hook);
        }

        void Refresh(Arsenal changed)
        {
            arsenal = changed;
            Refresh();
        }

        void Refresh()
        {
            if (arsenal == null) return;
            var guns = arsenal.primaries.Concat(arsenal.secondaries).ToArray();
            for (int i = 0; i < guns.Length && i < hooks.Length; i++)
            {
                var gun = guns[i];
                bool here = gun != arsenal.primary && gun != arsenal.secondary && Career.Owns(gun.data.name);
                var parts = Loadout.Resolve(gun.data, arsenal.Loadout.PartsOf(gun.data));
                string look = here ? string.Join("|", parts.Select(p => p.name)) : "";
                if (hung.TryGetValue(hooks[i], out var now) && now.look == look) continue;
                Take(hooks[i]);
                if (here) gun.Configure(parts);
                hung[hooks[i]] = (look, here ? Hang(gun, hooks[i]) : null);
            }
        }

        void Take(Transform hook)
        {
            if (!hung.TryGetValue(hook, out var old) || old.model == null) return;
            foreach (var filter in old.model.GetComponentsInChildren<MeshFilter>()) Destroy(filter.sharedMesh);
            Destroy(old.model);
        }

        /// <summary>Unbewegtes Abbild ohne Hände, je Material ein Mesh.</summary>
        GameObject Hang(Weapon gun, Transform hook)
        {
            var toGun = gun.transform.worldToLocalMatrix;
            var pieces = gun.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled && Visible(r.transform, gun)).ToArray();
            var model = new GameObject(gun.data.name);
            model.transform.SetParent(hook, false);
            var bounds = new Bounds();
            bool first = true;
            foreach (var group in pieces.GroupBy(r => r.sharedMaterial))
            {
                var mesh = new Mesh { name = gun.data.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(group.Select(r => new CombineInstance { mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = toGun * r.transform.localToWorldMatrix }).ToArray());
                var piece = new GameObject(group.Key.name);
                piece.transform.SetParent(model.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
                if (first) bounds = mesh.bounds;
                else bounds.Encapsulate(mesh.bounds);
                first = false;
            }
            float scale = Mathf.Min(1f, room / Mathf.Max(0.01f, bounds.size.z));
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = -scale * new Vector3(bounds.max.x, 0f, bounds.center.z); // der Lauf liegt auf den Haken, nicht die Mitte samt Magazin
            return model;
        }

        /// <summary>Gehört sichtbar zur Waffe. Sie selbst darf dabei weggesteckt sein.</summary>
        static bool Visible(Transform part, Weapon gun)
        {
            for (var at = part; at != gun.transform; at = at.parent)
                if (!at.gameObject.activeSelf || at.gameObject == gun.view.flash || gun.hands.Contains(at.gameObject)) return false;
            return true;
        }
    }
}
