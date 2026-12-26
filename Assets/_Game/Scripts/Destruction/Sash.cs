using UnityEngine;

namespace CalmBreach
{
    /// <summary>Sprossen eines Fensters. Kugeln lassen sie stehen, wer hindurchklettert, drückt sie heraus.</summary>
    public sealed class Sash : MonoBehaviour
    {
        public Color color = Color.white;

        public void Break(Vector3 direction)
        {
            if (!gameObject.activeSelf) return;
            Game.I.fx.Shards(transform.position, direction, color, 14);
            Game.I.sound.Play(Game.I.sounds.impactWood, Game.I.feel.volumeMechanics, 0.1f, transform.position);
            gameObject.SetActive(false);
        }
    }
}
