using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CalmBreach.EditorTools
{
    /// <summary>Kleidung der Gegner je Karte. Rote Mütze und gelbes Abzeichen bleiben überall, daran erkennt man sie.</summary>
    public static partial class RangeBuilder
    {
        /// <summary>Jacke, dunkler Saum und Hose. Je Karte zwei Anzüge im Wechsel.</summary>
        static readonly Dictionary<string, (string name, string jacket, string dark, string trousers)[]> Outfits = new Dictionary<string, (string, string, string, string)[]>
        {
            ["Einsatz Wohnhaus"] = new[] { ("Rost", "D9552F", "9C3D22", "4A4238"), ("Kork", "86694C", "614A34", "434A54") },
            ["Einsatz Hotel"] = new[] { ("Nacht", "565C78", "3C4157", "34363F"), ("Kamel", "9A8467", "705F48", "3E3833") },
            ["Einsatz Büro"] = new[] { ("Moos", "68806E", "4B5E50", "41444C"), ("Ziegel", "94604B", "6C4434", "41444C") },
            ["Einsatz Lagerhalle"] = new[] { ("Oliv", "717A4F", "535A39", "403F38"), ("Segeltuch", "A07A4E", "765837", "403F38") },
            ["Einsatz Institut"] = new[] { ("Schiefer", "868C96", "61666F", "434850"), ("Pflaume", "6E5C78", "4F4257", "434850") }
        };

        static void Dress(string asset, Enemy[] enemies)
        {
            if (!Outfits.TryGetValue(asset, out var outfits)) return;
            var plain = enemies.Where(e => !e.evasive).ToArray();
            for (int i = 0; i < plain.Length; i++)
            {
                var (name, jacketColor, dark, legs) = outfits[i % outfits.Length];
                var change = new Dictionary<string, Material>
                {
                    ["Jacke"] = Palette.Lit("Jacke " + name, Palette.Hex(jacketColor), 0.08f), ["Jacke dunkel"] = Palette.Lit($"Jacke {name} dunkel", Palette.Hex(dark), 0.08f),
                    [trousers.name] = Palette.Lit("Hose " + legs, Palette.Hex(legs), 0.05f)
                };
                foreach (var part in plain[i].GetComponentsInChildren<Renderer>(true))
                {
                    if (part.sharedMaterial == null || !change.TryGetValue(part.sharedMaterial.name, out var cloth)) continue;
                    part.sharedMaterial = cloth;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
            }
        }
    }
}
