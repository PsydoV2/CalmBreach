using UnityEngine;
using UnityEngine.AI;

namespace CalmBreach
{
    /// <summary>
    /// Raumhohe Scheibe. Ein Treffer lässt sie ganz zerspringen: Nah am Einschlag fliegen die Scherben mit der Kugel davon, weiter weg
    /// sackt die Fläche in sich zusammen. Zurück bleiben Zacken im Rahmen und Scherben am Boden, und der Weg ist frei, auch für Gegner.
    /// Alle Scheiben einer Karte teilen sich einen Partikelschauer, eigene Starrkörper gibt es nicht.
    /// </summary>
    public sealed class GlassWall : MonoBehaviour
    {
        const float Piece = 0.135f;
        const float LandTime = 0.6f;

        [Tooltip("Breite und Höhe in Metern")] public Vector2 size = new Vector2(1.2f, 2.6f);
        [Tooltip("Gemeinsam für alle Scheiben der Karte")] public ParticleSystem shower;
        [Tooltip("Zacken im Rahmen, erst danach zu sehen")] public GameObject teeth;
        [Tooltip("Scherben am Boden, sobald der Schauer landet")] public GameObject litter;
        [Tooltip("Sperrt das Wegenetz, solange die Scheibe steht")] public NavMeshObstacle barrier;

        float landAt;

        public bool Broken { get; private set; }

        void Awake() => enabled = false;

        public void Shatter(in HitInfo hit)
        {
            if (Broken) return;
            Broken = true;
            var game = Game.I;
            Rain(hit);
            var sounds = game.sounds;
            bool own = sounds.glassPane != null && sounds.glassPane.Length > 0 && sounds.glassPane[0] != null;
            game.sound.Play(own ? sounds.glassPane : sounds.shatter, game.feel.volumeFeedback * 1.2f, 0.06f, hit.Point);
            game.Noise(transform.position, 16f);

            if (teeth != null) teeth.SetActive(true);
            if (barrier != null) barrier.enabled = false;
            landAt = Time.time + LandTime;
            enabled = litter != null;
        }

        /// <summary>Ein Raster aus Scherben über die ganze Fläche. Der Schwung nimmt mit dem Abstand vom Einschlag ab.</summary>
        void Rain(in HitInfo hit)
        {
            var center = (Vector2)transform.InverseTransformPoint(hit.Point);
            int columns = Mathf.CeilToInt(size.x / Piece), rows = Mathf.CeilToInt(size.y / Piece);
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    var at = new Vector2(((c + Random.value) / columns - 0.5f) * size.x, ((r + Random.value) / rows - 0.5f) * size.y);
                    float near = Mathf.Exp(-(at - center).sqrMagnitude / 0.4f);
                    shower.Emit(new ParticleSystem.EmitParams
                    {
                        position = transform.TransformPoint(at),
                        velocity = hit.Direction * (near * Random.Range(1.5f, 5.5f) + Random.Range(0.1f, 0.7f)) + Random.insideUnitSphere * Mathf.Lerp(0.35f, 1.9f, near),
                        startSize = Random.Range(0.7f, 1.7f) * Mathf.Lerp(1f, 0.55f, near),
                        startLifetime = Random.Range(1.1f, 2.1f),
                        startColor = Color.Lerp(new Color(0.72f, 0.88f, 0.88f, 0.5f), new Color(1f, 1f, 1f, 0.95f), Random.value * Random.value),
                        rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                        angularVelocity3D = Random.insideUnitSphere * 420f
                    }, 1);
                }
        }

        void Update()
        {
            if (Time.time < landAt) return;
            litter.SetActive(true);
            enabled = false;
        }
    }
}
