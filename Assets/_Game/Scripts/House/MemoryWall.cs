using System;
using UnityEngine;

namespace CalmBreach
{
    /// <summary>Erinnerungswand im Schießstand: Jeder geschaffte Einsatz hängt dort als Foto, der Rahmen zeigt den besten Rang.</summary>
    public sealed class MemoryWall : MonoBehaviour
    {
        [Serializable]
        public sealed class Place
        {
            public string scene;
            public GameObject photo;
            public Renderer[] frame;
        }

        public Place[] places;
        [Tooltip("Rahmen für Solide, Souverän, Meisterhaft")] public Material[] ranks;

        /// <summary>So viele Fotos hängen schon.</summary>
        public int Hung { get; private set; }

        void Start()
        {
            var records = Records.File.Load();
            foreach (var place in places)
            {
                var top = records.TopRank(place.scene);
                place.photo.SetActive(top.HasValue);
                if (!top.HasValue) continue;
                Hung++;
                foreach (var part in place.frame) part.sharedMaterial = ranks[(int)top.Value.rank];
            }
        }
    }
}
