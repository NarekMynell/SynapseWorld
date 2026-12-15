using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // While the camera is pinned to an animal, a small strip at the top of the view says so and carries the way out.
    internal sealed class PinPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly ICameraRig _rig;
        private VisualElement _strip;
        private Label _name;
        private IOrganism _shown;

        public PinPresenter(IUiLayout layout, ICameraRig rig)
        {
            _layout = layout;
            _rig = rig;
        }

        public void Start()
        {
            _strip = Widgets.Box("sw-pin", "sw-hidden");
            _strip.Add(Widgets.Text("PINNED", "sw-caps"));
            _name = Widgets.Text(string.Empty, "sw-pin-name");
            _strip.Add(_name);
            _strip.Add(Widgets.Text("drag turns · wheel zooms", "sw-faint"));
            var release = Widgets.Button(null, "Release", "Let the animal go and move the view freely (Esc)", _rig.StopFollowing);
            _strip.Add(release);
            _strip.Add(Widgets.Text("Esc", "sw-key"));
            _layout.Viewport.Add(_strip);
        }

        public void Tick()
        {
            var followed = _rig.Followed;
            if (followed == _shown) return;
            _shown = followed;
            _strip.EnableInClassList("sw-hidden", followed == null);
            if (followed != null) _name.text = followed.Label;
        }
    }
}
