using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Hält ein Element nur so lange sichtbar, wie es etwas zu sagen hat, und blendet es weich aus.</summary>
    public sealed class Fader
    {
        readonly VisualElement element;
        readonly float fadeIn, fadeOut;
        float left, alpha, speed;

        public float Alpha => alpha;

        public Fader(VisualElement element, float fadeIn = 0.05f, float fadeOut = 0.35f)
        {
            this.element = element;
            this.fadeIn = fadeIn;
            this.fadeOut = fadeOut;
            element.style.opacity = 0f;
        }

        /// <summary>Für mindestens so viele Sekunden zeigen.</summary>
        public void Show(float seconds) => left = Mathf.Max(left, seconds);

        public void Update(float dt)
        {
            float wanted = left > 0f ? 1f : 0f;
            left -= dt;
            if (Mathf.Abs(alpha - wanted) < 0.004f && alpha == Mathf.Round(alpha)) return;
            alpha = Mathf.SmoothDamp(alpha, wanted, ref speed, wanted > alpha ? fadeIn : fadeOut, Mathf.Infinity, dt + 1e-6f);
            if (Mathf.Abs(alpha - wanted) < 0.004f) alpha = wanted;
            element.style.opacity = alpha;
        }
    }

    /// <summary>Feine Linie, die sich zur Mitte hin leert.</summary>
    public sealed class ThinBar : VisualElement
    {
        readonly VisualElement fill = Ui.Still("bar__fill");

        public ThinBar(string classes, Color color)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("bar");
            AddToClassList(classes);
            fill.style.backgroundColor = color;
            Add(fill);
        }

        public void Set(float part) => fill.style.width = Length.Percent(100f * Mathf.Clamp01(part));
    }
}
