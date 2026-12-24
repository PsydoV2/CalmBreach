using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>Tastensymbol, das von selbst der aktuellen Belegung und dem zuletzt benutzten Gerät folgt.</summary>
    public sealed class KeyCap : Label
    {
        Act act;

        public Act Act
        {
            get => act;
            set
            {
                if (act == value) return;
                act = value;
                Refresh();
            }
        }

        public KeyCap(Act act)
        {
            this.act = act;
            pickingMode = PickingMode.Ignore;
            AddToClassList("key");
            RegisterCallback<AttachToPanelEvent>(_ => { Keys.Changed += Refresh; Refresh(); });
            RegisterCallback<DetachFromPanelEvent>(_ => Keys.Changed -= Refresh);
            Refresh();
        }

        void Refresh() => text = Keys.Name(act);
    }
}
