using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace CalmBreach
{
    /// <summary>
    /// Bedienung aller Menüs mit Gamepad oder Pfeiltasten. Ein weicher Rahmen gleitet zum nächsten Knopf oder Regler in der gedrückten Richtung.
    /// Die Menüs selbst wissen nichts davon, neue Knöpfe sind von allein erreichbar.
    /// </summary>
    public sealed class MenuFocus
    {
        const float RepeatDelay = 0.38f, RepeatStep = 0.11f, Glide = 0.045f;
        static readonly string[] Chosen = { "pick--on", "pause__item--on", "feel__tab--on" };

        readonly VisualElement root;
        readonly VisualElement frame = Ui.Still("focus-frame"), legend = Ui.Still("focus-legend");
        readonly Label choose = Ui.Key(""), back = Ui.Key("");
        readonly Dictionary<string, string> remembered = new Dictionary<string, string>();
        VisualElement screen, at;
        VisualElement question, before; // Rückfrage, die den Rahmen zu sich holt, und wo er vorher war
        Rect place;
        float speedX, speedY, speedW, speedH;
        Vector2Int held;
        float repeat;
        bool byKeys, shown;

        /// <summary>Was gerade gewählt ist, sonst null.</summary>
        public VisualElement At => shown ? at : null;

        public MenuFocus(VisualElement root)
        {
            this.root = root;
            legend.Holding(choose, Ui.Text("Wählen", "text small"), back, Ui.Text("Zurück", "text small"));
            root.Holding(frame, legend);
            // Unity steuert Regler sonst zusätzlich selbst.
            root.RegisterCallback<NavigationMoveEvent>(e =>
            {
                e.StopImmediatePropagation();
                root.focusController?.IgnoreEvent(e);
            }, TrickleDown.TrickleDown);
            Show(false);
        }

        void Show(bool on)
        {
            shown = on;
            frame.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            legend.style.display = on && Keys.PadUsed ? DisplayStyle.Flex : DisplayStyle.None;
            choose.text = Keys.NameOf("<Gamepad>/buttonSouth");
            back.text = Keys.NameOf("<Gamepad>/buttonEast");
        }

        public void Update(VisualElement open, GameInput input, bool typing, float dt)
        {
            if (open != screen)
            {
                Leave();
                screen = open;
                at = null;
                byKeys = false;
            }
            if (screen == null || Keys.Listening && !Keys.PadUsed || typing && !Keys.PadUsed)
            {
                Show(false);
                return;
            }

            var step = Keys.Listening ? Vector2Int.zero : Step(input, dt);
            if (step != Vector2Int.zero && !Keys.PadUsed) byKeys = true;
            if (!Keys.PadUsed && MouseMoved()) byKeys = false;
            if (!Keys.PadUsed && !byKeys)
            {
                if (shown) Leave();
                Show(false);
                return;
            }

            if (at != null && !Reachable(at))
            {
                at = Again();
                before = null;
            }
            if (at == null)
            {
                Enter(First());
                if (at == null) return;
                place = Target();
                step = Vector2Int.zero;
            }
            var asked = screen.Q<Button>(className: "focus-first");
            if (asked != question && (asked == null || Reachable(asked)))
            {
                if (asked != null)
                {
                    if (question == null) before = at;
                    Enter(asked);
                }
                question = asked;
            }
            if (step != Vector2Int.zero)
            {
                if (step.x != 0 && at is Slider slider) slider.value += step.x * (slider.highValue - slider.lowValue) / 20f;
                else if (Neighbour(step) is VisualElement next) Enter(next);
            }
            if (!Keys.Listening)
            {
                if (input.TabLeft.WasPressedThisFrame()) Tab(-1);
                if (input.TabRight.WasPressedThisFrame()) Tab(1);
                if (input.Submit.WasPressedThisFrame() && at is Button button) Press(button);
            }

            Show(true);
            if (at == null || !Reachable(at)) return;
            var goal = Target();
            place = new Rect(
                Mathf.SmoothDamp(place.x, goal.x, ref speedX, Glide, Mathf.Infinity, dt + 1e-6f), Mathf.SmoothDamp(place.y, goal.y, ref speedY, Glide, Mathf.Infinity, dt + 1e-6f),
                Mathf.SmoothDamp(place.width, goal.width, ref speedW, Glide, Mathf.Infinity, dt + 1e-6f), Mathf.SmoothDamp(place.height, goal.height, ref speedH, Glide, Mathf.Infinity, dt + 1e-6f));
            frame.style.left = place.x;
            frame.style.top = place.y;
            frame.style.width = place.width;
            frame.style.height = place.height;
        }

        Rect Target()
        {
            var box = root.WorldToLocal(at.worldBound);
            return new Rect(box.x - 4f, box.y - 4f, box.width + 8f, box.height + 8f);
        }

        static bool MouseMoved()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            return mouse != null && mouse.delta.ReadValue().sqrMagnitude > 9f;
        }

        /// <summary>Erst ein Schritt, nach kurzem Halten laufend weitere.</summary>
        Vector2Int Step(GameInput input, float dt)
        {
            var stick = input.Navigate.ReadValue<Vector2>();
            var wanted = stick.magnitude < 0.5f ? Vector2Int.zero
                : Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2Int((int)Mathf.Sign(stick.x), 0) : new Vector2Int(0, -(int)Mathf.Sign(stick.y));
            if (wanted != held)
            {
                held = wanted;
                repeat = RepeatDelay;
                return wanted;
            }
            if (wanted == Vector2Int.zero || (repeat -= dt) > 0f) return Vector2Int.zero;
            repeat = RepeatStep;
            return wanted;
        }

        IEnumerable<VisualElement> Stops() => screen.Query<VisualElement>().Where(e => (e is Button || e is Slider) && Reachable(e)).ToList();

        static bool Reachable(VisualElement element)
        {
            if (element.panel == null || !element.enabledInHierarchy || !(element.worldBound.width > 1f)) return false;
            for (var e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            // Die Laufleiste gehört nicht dazu, gescrollt wird von selbst.
            return element.GetFirstAncestorOfType<Scroller>() == null;
        }

        VisualElement First()
        {
            var stops = Stops().ToList();
            if (remembered.TryGetValue(screen.name, out string name) && stops.Find(e => e.name == name) is VisualElement last) return last;
            return stops.Find(e => Chosen.Any(e.ClassListContains)) ?? stops.FirstOrDefault();
        }

        /// <summary>Das Menü hat sich neu aufgebaut: derselbe Knopf, sonst der nächstgelegene.</summary>
        VisualElement Again()
        {
            if (before != null && Reachable(before)) return before;
            string name = at.name;
            var stops = Stops().ToList();
            var found = !string.IsNullOrEmpty(name) ? stops.Find(e => e.name == name) : null;
            return found ?? stops.OrderBy(e => (root.WorldToLocal(e.worldBound).center - place.center).sqrMagnitude).FirstOrDefault();
        }

        /// <summary>Das nächste Element in dieser Richtung. In einer Liste geht es zuerst darin weiter.</summary>
        VisualElement Neighbour(Vector2Int step)
        {
            var list = at.GetFirstAncestorOfType<ScrollView>();
            var others = Stops().Where(e => e != at).ToList();
            var within = list != null ? Closest(others.Where(e => e.GetFirstAncestorOfType<ScrollView>() == list), step) : null;
            return within ?? Closest(others.Where(e => Visible(e)), step);
        }

        static bool Visible(VisualElement element)
        {
            var list = element.GetFirstAncestorOfType<ScrollView>();
            return list == null || list.contentViewport.worldBound.Overlaps(element.worldBound);
        }

        VisualElement Closest(IEnumerable<VisualElement> stops, Vector2Int step)
        {
            var from = at.worldBound;
            VisualElement best = null;
            float least = float.PositiveInfinity;
            foreach (var stop in stops)
            {
                var to = stop.worldBound;
                float way = step.x != 0 ? (to.center.x - from.center.x) * step.x : (to.center.y - from.center.y) * step.y;
                if (way < 4f) continue;
                // Was sich seitlich überlappt, liegt geradeaus.
                float aside = step.x != 0 ? Gap(from.yMin, from.yMax, to.yMin, to.yMax) : Gap(from.xMin, from.xMax, to.xMin, to.xMax);
                float drift = step.x != 0 ? Mathf.Abs(to.center.y - from.center.y) : Mathf.Abs(to.center.x - from.center.x);
                float cost = way + aside * 3f + drift * 0.15f;
                // Seitwärts nur in derselben Höhe, sonst springt der Rahmen quer durchs Menü.
                if (step.x != 0 && aside > 160f || cost >= least) continue;
                least = cost;
                best = stop;
            }
            return best;
        }

        static float Gap(float aMin, float aMax, float bMin, float bMax) => Mathf.Max(0f, Mathf.Max(aMin, bMin) - Mathf.Min(aMax, bMax));

        void Enter(VisualElement next)
        {
            if (next == null || next == at) return;
            Leave();
            at = next;
            if (!string.IsNullOrEmpty(at.name)) remembered[screen.name] = at.name;
            at.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(at);
            // Vorschau und Klang wie beim Überfahren mit der Maus
            using var enter = PointerEnterEvent.GetPooled();
            enter.target = at;
            at.SendEvent(enter);
        }

        void Leave()
        {
            if (!shown || at?.panel == null) return;
            using var leave = PointerLeaveEvent.GetPooled();
            leave.target = at;
            at.SendEvent(leave);
        }

        static void Press(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        /// <summary>Schultertasten blättern durch die Reiter.</summary>
        void Tab(int step)
        {
            var tabs = Stops().OfType<Button>().Where(b => b.ClassListContains("tab") || b.name.StartsWith("reiter-")).ToList();
            int now = tabs.FindIndex(t => Chosen.Any(t.ClassListContains));
            if (tabs.Count == 0) return;
            var next = tabs[(now + step + tabs.Count) % tabs.Count];
            Enter(next);
            Press(next);
        }
    }
}
