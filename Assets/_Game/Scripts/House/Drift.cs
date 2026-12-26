using UnityEngine;

namespace CalmBreach
{
    /// <summary>Dreht oder schwimmt gemächlich im Kreis.</summary>
    public sealed class Drift : MonoBehaviour
    {
        [Tooltip("Grad je Sekunde")] public float speed = 20f;
        [Tooltip("Halbachsen der Bahn, 0 dreht auf der Stelle")] public Vector3 path;
        public float phase;

        Vector3 middle;

        void Awake() => middle = transform.localPosition;

        void Update()
        {
            phase += speed * Time.deltaTime;
            float angle = phase * Mathf.Deg2Rad;
            transform.localPosition = middle + new Vector3(Mathf.Cos(angle) * path.x, Mathf.Sin(angle * 0.7f) * path.y, Mathf.Sin(angle) * path.z);
            transform.localEulerAngles = new Vector3(0f, path == Vector3.zero ? phase : -phase, 0f);
        }
    }
}
