using System;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // Small constructors for the interface's recurring pieces.
    internal static class Widgets
    {
        public static VisualElement Box(params string[] classes)
        {
            var box = new VisualElement();
            foreach (var c in classes) box.AddToClassList(c);
            return box;
        }

        public static Label Text(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (var c in classes) label.AddToClassList(c);
            label.pickingMode = PickingMode.Ignore;
            return label;
        }

        public static Button Button(Glyph? glyph, string label, string tooltip, Action onClick, params string[] classes)
        {
            var button = new Button(onClick) { tooltip = tooltip, text = string.Empty };
            button.AddToClassList("sw-button");
            foreach (var c in classes) button.AddToClassList(c);
            if (glyph.HasValue) button.Add(new GlyphElement(glyph.Value));
            if (!string.IsNullOrEmpty(label)) button.Add(Text(label, "sw-label"));
            return button;
        }

        // A list that scrolls up and down, and never sideways.
        public static ScrollView Scroll()
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("sw-scroll");
            return scroll;
        }

        public static VisualElement Meter(out VisualElement fill)
        {
            var meter = Box("sw-meter");
            fill = Box("sw-meter-fill");
            meter.Add(fill);
            return meter;
        }

        // Labelled slider with a live value read-out formatted by the caller.
        public static Slider Slider(VisualElement parent, string name, float low, float high, float value, Func<float, string> format, Action<float> changed)
        {
            var field = Box("sw-field");
            var head = Box("sw-field-head");
            var valueLabel = Text(format(value), "sw-mono");
            head.Add(Text(name, "sw-muted"));
            head.Add(valueLabel);
            var slider = new Slider(low, high) { value = value };
            slider.AddToClassList("sw-slider");
            slider.RegisterValueChangedCallback(e =>
            {
                valueLabel.text = format(e.newValue);
                changed(e.newValue);
            });
            field.Add(head);
            field.Add(slider);
            parent.Add(field);
            return slider;
        }

        public static void Toggle(VisualElement parent, string name, bool value, Action<bool> changed)
        {
            var row = Box("sw-toggle-row");
            row.Add(Text(name, "sw-muted"));
            var toggle = new Toggle { value = value };
            toggle.RegisterValueChangedCallback(e => changed(e.newValue));
            row.Add(toggle);
            parent.Add(row);
        }

        public static VisualElement Section(VisualElement parent, string title, string aside = null)
        {
            var section = Box("sw-section");
            var head = Box("sw-section-title");
            head.Add(Text(title, "sw-caps"));
            if (aside != null) head.Add(Text(aside, "sw-caps"));
            section.Add(head);
            parent.Add(section);
            return section;
        }

        public static void SetOn(VisualElement element, bool on) => element.EnableInClassList("sw-on", on);
    }
}
