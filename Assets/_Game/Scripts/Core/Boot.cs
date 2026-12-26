using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Allererste Szene: zeigt sofort das Ladebild und lädt dahinter den Schießstand, beim ersten Start das Tutorial.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Boot : MonoBehaviour
    {
        const float LeastTime = 1.4f; // kürzer würde es nur aufblitzen
        const float FadeTime = 0.45f, FillTime = 0.18f;

        public StyleSheet look;
        public GameFeelConfig feel;
        public Texture2D[] pictures;

        LoadingView view;
        float shown, speed;

        /// <summary>0 bis 1, wie der Balken steht.</summary>
        public float Shown => shown;

        void Start()
        {
            Settings.Load(feel);
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(look);
            Ui.ApplyFont(root);
            var content = new LoadingView.Content { Picture = pictures.Length > 0 ? pictures[Random.Range(0, pictures.Length)] : null, Tip = LoadingView.Tips[Random.Range(0, LoadingView.Tips.Length)] };
            Passage.Greet(content);
            root.Add(view = new LoadingView(content));
            view.style.opacity = 0f;
            StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            // Erst ist das Bild zu sehen, dann beginnt die Arbeit.
            yield return null;
            yield return null;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            var loading = SceneManager.LoadSceneAsync(Tutorial.Seen ? Game.RangeScene : Game.TutorialScene);
            loading.allowSceneActivation = false;
            for (float time = 0f; loading.progress < 0.9f || time < LeastTime || shown < 0.985f;)
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                time += step;
                shown = Mathf.SmoothDamp(shown, Mathf.Min(loading.progress / 0.9f, time / (LeastTime - 0.3f)), ref speed, FillTime, Mathf.Infinity, step);
                view.Refresh(shown, step);
                float t = Mathf.Clamp01(time / FadeTime);
                view.style.opacity = t * t * (3f - 2f * t);
                yield return null;
            }
            view.Refresh(1f, 0f);
            yield return null;
            Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
            loading.allowSceneActivation = true;
        }
    }
}
