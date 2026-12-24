using UnityEngine;

namespace CalmBreach
{
    /// <summary>Zielfernrohr eines Scharfschützen: Bevor er schießt, blitzt die Linse immer heller auf, und ein feiner Strahl zeigt, wohin er zielt.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class EnemyScope : MonoBehaviour
    {
        public Transform glint;
        [Tooltip("1 m lang entlang Z")] public Transform beam;

        float shown, speed;

        /// <summary>0 = ruht, 1 = der Schuss fällt.</summary>
        public float Steady { get; set; }
        public Vector3 Target { get; set; }
        public float Shown => shown;

        void OnEnable() => Show(0f);

        void Show(float amount)
        {
            glint.gameObject.SetActive(amount > 0.02f);
            beam.gameObject.SetActive(amount > 0.3f);
        }

        void LateUpdate()
        {
            shown = Mathf.SmoothDamp(shown, Steady, ref speed, 0.08f);
            Show(shown);
            if (shown <= 0.02f) return;
            var eye = Game.I.look.cam.transform.position;
            var way = eye - transform.position;
            // Von weitem bleibt der Blitz so groß, dass man ihn bemerkt. Er funkelt ruhig, er blinkt nicht.
            float size = Mathf.Lerp(0.25f, 1f, shown) * Mathf.Clamp(way.magnitude * 0.13f, 0.7f, 5f) * (1f + 0.12f * Mathf.Sin(Time.time * 9f));
            glint.SetPositionAndRotation(transform.position + way.normalized * 0.04f, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Time.time * 20f));
            glint.localScale = Vector3.one * size;
            if (shown <= 0.3f) return;
            var line = Target - transform.position;
            beam.SetPositionAndRotation(transform.position + line * 0.5f, Quaternion.LookRotation(line));
            float width = Mathf.Lerp(0.4f, 1.5f, shown);
            beam.localScale = new Vector3(width, width, line.magnitude);
        }
    }
}
