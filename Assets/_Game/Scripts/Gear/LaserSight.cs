using UnityEngine;

namespace CalmBreach
{
    /// <summary>Laserpunkt dort, wo die Kugel einschlagen wird, dazu ein feiner Strahl vom Gerät dorthin.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class LaserSight : MonoBehaviour
    {
        public Weapon weapon;
        public HandMotion motion;
        public Transform dot;
        [Tooltip("1 m lang entlang Z")] public Transform beam;

        void OnDisable() => SetVisible(false);

        void SetVisible(bool visible)
        {
            weapon.LaserShown = visible;
            dot.gameObject.SetActive(visible);
            beam.gameObject.SetActive(visible);
        }

        void LateUpdate()
        {
            bool visible = weapon.LightOn && weapon.Ready && !weapon.Reloading && !motion.Inspecting && motion.Run < 0.2f;
            var eye = weapon.eye;
            RaycastHit hit = default;
            visible = visible && Physics.Raycast(eye.position, eye.forward, out hit, 60f, Layers.ShotMask, QueryTriggerInteraction.Ignore);
            SetVisible(visible);
            if (!visible) return;

            dot.SetPositionAndRotation(hit.point + hit.normal * 0.006f, Quaternion.LookRotation(hit.normal));
            // Vor einer Wand ist die Waffe verkleinert, Punkt und Strahl bleiben in echter Größe.
            float scale = 1f / transform.lossyScale.x;
            dot.localScale = Vector3.one * (Mathf.Clamp(hit.distance * 0.2f, 0.6f, 4f) * scale);
            var line = hit.point - transform.position;
            beam.SetPositionAndRotation(transform.position + line * 0.5f, Quaternion.LookRotation(line));
            beam.localScale = new Vector3(1f, 1f, line.magnitude) * scale;
        }
    }
}
