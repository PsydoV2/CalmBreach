using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>Stahltor im Übungshaus. Ist die Lektion geschafft, versinkt es im Boden und die Leuchte darüber wird hell.</summary>
    public sealed class SinkingGate : MonoBehaviour
    {
        const float Depth = 2.35f, SinkTime = 0.45f;

        public Transform leaf;
        [Tooltip("Sperrt das Wegenetz, solange das Tor steht")] public NavMeshObstacle obstacle;
        public GameObject openLight;

        float speed;

        public bool Open { get; private set; }

        void Awake() => openLight.SetActive(false);

        public void Sink()
        {
            if (Open) return;
            Open = true;
            obstacle.enabled = false;
            openLight.SetActive(true);
            Game.I.sound.Play(Game.I.sounds.doorOpen, Game.I.feel.volumeMechanics, 0.03f, transform.position + Vector3.up);
        }

        void Update()
        {
            if (!Open || !leaf.gameObject.activeSelf) return;
            float y = Mathf.SmoothDamp(leaf.localPosition.y, -Depth, ref speed, SinkTime);
            leaf.localPosition = new Vector3(0f, y, 0f);
            if (y < -Depth + 0.02f) leaf.gameObject.SetActive(false);
        }
    }
}
