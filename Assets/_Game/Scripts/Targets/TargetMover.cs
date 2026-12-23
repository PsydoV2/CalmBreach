using UnityEngine;

namespace CalmBreach
{
    /// <summary>Fährt eine Puppe auf einer Schiene hin und her, solange sie steht.</summary>
    public sealed class TargetMover : MonoBehaviour
    {
        public TargetDummy dummy;
        public Vector3 travel = new Vector3(3f, 0f, 0f);
        public float period = 5f;

        Vector3 origin;
        float phase;

        void Awake() => origin = transform.localPosition;

        void Update()
        {
            if (!dummy.Alive) return;
            phase += Time.deltaTime / period;
            transform.localPosition = origin + travel * (0.5f - 0.5f * Mathf.Cos(phase * 2f * Mathf.PI));
        }
    }
}
