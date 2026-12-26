using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Vorhang zwischen zwei Szenen, siehe Passage. Vor einem Einsatz mit Bild, Name und Lage.</summary>
    public sealed class Curtain : VisualElement
    {
        readonly VisualElement picture = Ui.Still("curtain__picture"), text = Ui.Still("curtain__text");
        readonly Label title = Ui.Text("", "title curtain__title"), briefing = Ui.Text("", "text soft curtain__briefing");
        MissionInfo shown;
        LoadingView welcome;

        public Curtain()
        {
            name = "vorhang";
            this.With("screen curtain");
            this.Holding(picture, text.Holding(title, briefing));
            if (Passage.Welcome != null) Add(welcome = new LoadingView(Passage.Welcome));
            Tell();
            Refresh();
        }

        public void Refresh()
        {
            if (shown != Passage.Goal) Tell();
            float t = Passage.Covered;
            style.opacity = t * t * (3f - 2f * t);
            style.display = t > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            if (welcome == null) return;
            welcome.Refresh(1f, Mathf.Min(Time.unscaledDeltaTime, 0.04f));
            if (t > 0f) return;
            welcome.RemoveFromHierarchy();
            welcome = null;
            Passage.Welcome = null;
        }

        void Tell()
        {
            shown = Passage.Goal;
            picture.style.display = text.style.display = shown != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (shown == null) return;
            var stored = LoadoutStore.Load();
            picture.style.backgroundImage = Daily.Active != null ? shown.PictureOf(Daily.Active.Time, Daily.Active.Weather) : shown.PictureOf(stored.time, stored.weather);
            title.text = shown.displayName;
            briefing.text = shown.briefing;
        }
    }
}
