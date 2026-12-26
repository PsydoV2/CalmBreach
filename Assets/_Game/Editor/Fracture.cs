using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Trägt in jedes zerbrechliche Möbel ein, aus welchen Teilen es besteht. Das geschieht vor dem Zusammenfassen der Meshes,
    /// denn danach gibt es die Teile einzeln nicht mehr.
    /// </summary>
    public static class Fracture
    {
        /// <summary>Zu schwer, fest verbaut oder flach auf dem Boden.</summary>
        static readonly HashSet<string> Firm = new HashSet<string>
        {
            "Teppich", "Puttmatte", "Kamin", "Tresor", "Gabelstapler", "Hubwagen", "Förderband", "Zugangssperre", "Hofleuchte", "Kabeltrasse",
            "Ständerbohrmaschine", "Motorständer", "Gasflasche", "Telefonzelle", "Kabeltrommel", "Notausgang"
        };

        static readonly string[] Metals = { "Waffe", "Metall", "Stahl", "Messing", "Chrom", "Blech", "Lack" };
        static readonly string[] ClothNames = { "Kissen", "Polster", "Decke", "Überschlag", "Matratze", "Mantel", "Kragen", "Handtuch", "Läufer", "Schuh", "Vorhang", "Sitzfläche" };
        static readonly string[] PaperNames = { "Buch", "Akte", "Ordner", "Papier", "Zettel", "Magazin", "Blätter", "Blatt", "Mappe", "Karte", "Notiz", "Karton", "Pappe", "Foto" };
        static readonly string[] ClayNames = { "Topf", "Teller", "Becher", "Tasse", "Schale", "Becken", "Wanne", "Kasten", "Scheibe", "Spiegel", "Anzeige", "Leuchtmittel", "Glas", "Kugel" };

        public static void Mark(Transform root)
        {
            if (!Firm.Contains(root.name)) root.gameObject.AddComponent<Smashable>();
        }

        /// <summary>Skripte, die nur etwas beschreiben, machen ein Teil nicht eigenständig.</summary>
        static bool Own(Component component) => component is MonoBehaviour && !(component is Surface) && !(component is Penetrable) && !(component is Skin);

        static bool Belongs(Transform part, Smashable to)
        {
            for (var at = part; at != null; at = at.parent)
            {
                if (at == to.transform) return true;
                if (at.GetComponents<Component>().Any(Own)) return false;
            }
            return false;
        }

        public static void Prepare(GameObject root)
        {
            foreach (var one in root.GetComponentsInChildren<Smashable>(true))
            {
                var pieces = new List<Smashable.Piece>();
                foreach (var view in one.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!Belongs(view.transform, one)) continue;
                    var mesh = view.GetComponent<MeshFilter>().sharedMesh;
                    var shape = view.GetComponent<Collider>();
                    var pose = one.transform.worldToLocalMatrix * view.transform.localToWorldMatrix;
                    pieces.Add(new Smashable.Piece
                    {
                        mesh = mesh, material = view.sharedMaterial, position = pose.GetPosition(), rotation = pose.rotation, scale = pose.lossyScale,
                        shape = shape, view = shape != null ? view : null, stuff = StuffOf(view), box = mesh.name.StartsWith("Box_"),
                        glows = view.sharedMaterial.shader.name.EndsWith("Unlit") && !view.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),
                        shadows = view.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off
                    });
                }
                if (pieces.Count == 0)
                {
                    Object.DestroyImmediate(one);
                    continue;
                }
                one.pieces = pieces.ToArray();
                one.shells = one.GetComponentsInChildren<Collider>(true).Where(c => c.GetComponent<MeshRenderer>() == null && Belongs(c.transform, one)).ToArray();
            }
        }

        /// <summary>Nach dem Zusammenfassen: Was zeigt das heile Möbel?</summary>
        public static void Finish(GameObject root)
        {
            foreach (var one in root.GetComponentsInChildren<Smashable>(true))
            {
                var single = new HashSet<Renderer>(one.pieces.Select(p => p.view).Where(v => v != null));
                one.whole = one.GetComponentsInChildren<MeshRenderer>(true).Where(v => !single.Contains(v) && Belongs(v.transform, one)).ToArray<Renderer>();
                EditorUtility.SetDirty(one);
            }
        }

        static Stuff StuffOf(MeshRenderer view)
        {
            string name = view.name, material = view.sharedMaterial.name;
            bool Any(string[] words, string text) => words.Any(w => text.Contains(w)) && !text.StartsWith("Deckel");
            if (Any(ClothNames, name)) return Stuff.Stoff;
            if (Any(PaperNames, name)) return Stuff.Papier;
            if (view.TryGetComponent<Surface>(out var surface))
                switch (surface.kind)
                {
                    case SurfaceKind.Metall: return Stuff.Metall;
                    case SurfaceKind.Teppich: return Stuff.Stoff;
                    case SurfaceKind.Stein: return Stuff.Keramik;
                    default: return Stuff.Holz;
                }
            if (Any(ClayNames, name) || view.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) return Stuff.Keramik;
            return Any(Metals, material) ? Stuff.Metall : Stuff.Holz;
        }
    }
}
