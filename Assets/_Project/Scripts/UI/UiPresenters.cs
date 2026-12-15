using SynapseWorld.UI.Presenters;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.UI
{
    // The interface is a set of presenters, each owning one region of the screen.
    internal static class UiPresenters
    {
        public static void Register(IContainerBuilder builder)
        {
            builder.Register<UiLayout>(Lifetime.Singleton).As<IUiLayout>();
            builder.Register<EnvironmentPanel>(Lifetime.Singleton).As<IEnvironmentPanel>();
            builder.RegisterEntryPoint<NeuralViewPresenter>().As<INeuralView>();
            builder.RegisterEntryPoint<HelpPresenter>().As<IHelpView>();
            builder.RegisterEntryPoint<MarkerPresenter>().As<IMarkers>();
            builder.RegisterEntryPoint<PinPresenter>();
            builder.RegisterEntryPoint<CompactPresenter>();
            builder.RegisterEntryPoint<TopBarPresenter>();
            builder.RegisterEntryPoint<RosterPresenter>();
            builder.RegisterEntryPoint<StatusBarPresenter>();
            builder.RegisterEntryPoint<TooltipPresenter>();
            builder.RegisterEntryPoint<ToolDockPresenter>();
            builder.RegisterEntryPoint<InspectorPresenter>();
            builder.RegisterEntryPoint<NoticePresenter>();
            builder.RegisterEntryPoint<StartupPresenter>();
            builder.RegisterEntryPoint<HoverTagPresenter>();
            builder.RegisterEntryPoint<ShortcutPresenter>();
        }
    }
}
