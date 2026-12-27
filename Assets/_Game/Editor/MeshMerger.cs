using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CalmBreach.EditorTools
{
    /// <summary>
    /// Fasst Zierteile je beweglicher Einheit und Material zu einem Mesh zusammen. So kostet Detail kaum Zeichenaufrufe.
    /// Eigenständig bleibt alles, was Komponenten trägt oder von einem Skript angesprochen wird (Knochen, Magazin, Verschluss).
    /// </summary>
    public static class MeshMerger
    {
        const string Folder = "Assets/_Game/Art/Meshes";

        static Mesh container; // sammelt die vielen kleinen Meshes der Möbel in einer Datei

        public static void Merge(GameObject root, string key)
        {
            SkinBuilder.Mark(root);
            Fracture.Prepare(root);
            container = null;
            string furniture = $"{Folder}/Moebel_{key}.asset";
            AssetDatabase.DeleteAsset(furniture);
            var anchors = FindAnchors(root);
            var groups = root.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => !anchors.Contains(r.transform))
                .GroupBy(r => (anchor: AnchorOf(r.transform, anchors), material: r.sharedMaterial, shadows: r.shadowCastingMode))
                .Where(g => g.Count() > 1)
                .ToList();

            int index = 0;
            foreach (var group in groups)
            {
                var toAnchor = group.Key.anchor.worldToLocalMatrix;
                var parts = group.Select(r => new CombineInstance
                {
                    mesh = r.GetComponent<MeshFilter>().sharedMesh,
                    transform = toAnchor * r.transform.localToWorldMatrix
                }).ToArray();

                var merged = new GameObject("Verbund " + group.Key.material.name);
                merged.transform.SetParent(group.Key.anchor, false);
                merged.AddComponent<MeshFilter>().sharedMesh = group.Key.anchor.GetComponentInParent<Smashable>(true) != null ? Collect(parts, furniture) : Save(parts, $"Verbund_{key}_{index++}");
                var renderer = merged.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = group.Key.material;
                renderer.shadowCastingMode = group.Key.shadows;
                foreach (var part in group.ToArray())
                {
                    Object.DestroyImmediate(part.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(part);
                }
            }
            RemoveEmpty(root.transform, root.transform, anchors);
            Fracture.Finish(root);
            // Was ein früherer Aufbau mehr hatte, braucht niemand mehr.
            for (int i = index; AssetDatabase.DeleteAsset($"{Folder}/Verbund_{key}_{i}.asset"); i++) { }
        }

        static Mesh Collect(CombineInstance[] parts, string path)
        {
            var mesh = new Mesh { name = "Verbund", indexFormat = parts.Sum(p => p.mesh.vertexCount) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(parts, true, true);
            Vary(mesh, parts);
            if (container == null) AssetDatabase.CreateAsset(container = mesh, path);
            else AssetDatabase.AddObjectToAsset(mesh, container);
            return mesh;
        }

        /// <summary>Jedes Teil bekommt einen eigenen Zufallswert: So liegt auf jeder Diele ein anderes Stück Maserung und ein etwas anderer Ton.</summary>
        static void Vary(Mesh mesh, CombineInstance[] parts)
        {
            if (parts.Any(p => p.mesh.HasVertexAttribute(VertexAttribute.TexCoord0))) return;
            var values = new List<Vector2>(mesh.vertexCount);
            foreach (var part in parts)
            {
                var at = part.transform.GetPosition();
                float Dice(float a, float b, float c) => Mathf.Repeat(Mathf.Sin(at.x * a + at.y * b + at.z * c) * 4375.85f, 1f) * 0.98f + 0.01f;
                var value = new Vector2(Dice(12.99f, 37.72f, 78.23f), Dice(63.73f, 10.87f, 25.19f));
                for (int i = 0; i < part.mesh.vertexCount; i++) values.Add(value);
            }
            mesh.SetUVs(0, values);
        }

        static HashSet<Transform> FindAnchors(GameObject root)
        {
            var anchors = new HashSet<Transform> { root.transform };
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component is Transform || component is MeshFilter || component is MeshRenderer) continue;
                anchors.Add(component.transform);

                var property = new SerializedObject(component).GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var value = property.objectReferenceValue;
                    var target = value is GameObject go ? go.transform : value is Component c ? c.transform : null;
                    if (target != null && target.IsChildOf(root.transform)) anchors.Add(target);
                }
            }
            return anchors;
        }

        static Transform AnchorOf(Transform part, HashSet<Transform> anchors)
        {
            while (!anchors.Contains(part)) part = part.parent;
            return part;
        }

        static Mesh Save(CombineInstance[] parts, string name)
        {
            string path = $"{Folder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = parts.Sum(p => p.mesh.vertexCount) > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.CombineMeshes(parts, true, true);
            Vary(mesh, parts);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static void RemoveEmpty(Transform current, Transform root, HashSet<Transform> anchors)
        {
            for (int i = current.childCount - 1; i >= 0; i--) RemoveEmpty(current.GetChild(i), root, anchors);
            if (current != root && !anchors.Contains(current) && current.childCount == 0 && current.GetComponents<Component>().Length == 1)
                Object.DestroyImmediate(current.gameObject);
        }
    }
}
