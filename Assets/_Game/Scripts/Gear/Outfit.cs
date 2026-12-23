using UnityEngine;

namespace CalmBreach
{
    /// <summary>Die eigene Figur für das Ausrüstungsmenü. Sie trägt die gewählte Weste und den gewählten Helm.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class Outfit : HeldItem
    {
        public HandMotion motion;
        [Tooltip("In der Reihenfolge von Vest")] public GameObject[] vests;
        [Tooltip("In der Reihenfolge von Helmet")] public GameObject[] helmets;
        public Texture2D[] vestIcons, helmetIcons;

        public void Wear(Vest vest, Helmet helmet)
        {
            for (int i = 0; i < vests.Length; i++) vests[i].SetActive(i == (int)vest);
            for (int i = 0; i < helmets.Length; i++) helmets[i].SetActive(i == (int)helmet);
        }

        void LateUpdate() => motion.Place(this, Vector3.zero, Quaternion.identity);
    }
}
