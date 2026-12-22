using SynapseWorld.UI.Pages;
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
            builder.Register<AnimalsPage>(Lifetime.Singleton).As<IDockPage>();
            builder.Register<FoodPage>(Lifetime.Singleton).As<IDockPage>();
            builder.Register<StimuliPage>(Lifetime.Singleton).As<IDockPage>();
            builder.Register<ClimatePage>(Lifetime.Singleton).As<IDockPage>();
            builder.RegisterEntryPoint<NeuralViewPresenter>().As<INeuralView>();
            builder.RegisterEntryPoint<HelpPresenter>().As<IHelpView>();
            builder.RegisterEntryPoint<CornerPresenter>();
            builder.RegisterEntryPoint<ScaleBarPresenter>();
            builder.RegisterEntryPoint<StripPresenter>();
            builder.RegisterEntryPoint<CompactPresenter>();
            builder.RegisterEntryPoint<TopBarPresenter>();
            builder.RegisterEntryPoint<DockPresenter>().As<IDockView>();
            builder.RegisterEntryPoint<StatusBarPresenter>();
            builder.RegisterEntryPoint<TooltipPresenter>();
            builder.RegisterEntryPoint<InspectorPresenter>();
            builder.RegisterEntryPoint<NoticePresenter>();
            builder.RegisterEntryPoint<StartupPresenter>();
            builder.RegisterEntryPoint<CalloutPresenter>();
            builder.RegisterEntryPoint<ShortcutPresenter>();
        }
    }
}
