using System;
using MessagePipe;
using SynapseWorld.Interaction.Messages;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class NoticePresenter : IStartable, IDisposable
    {
        private const long VisibleMilliseconds = 3800;
        private const int MaxVisible = 4;

        private readonly IUiLayout _layout;
        private readonly ISubscriber<NoticeRaised> _notices;
        private IDisposable _subscription;

        public NoticePresenter(IUiLayout layout, ISubscriber<NoticeRaised> notices)
        {
            _layout = layout;
            _notices = notices;
        }

        public void Start() => _subscription = _notices.Subscribe(Show);

        public void Dispose() => _subscription?.Dispose();

        private void Show(NoticeRaised notice)
        {
            var toasts = _layout.Toasts;
            var toast = Widgets.Box("sw-toast", "sw-panel");
            toast.EnableInClassList("sw-problem", notice.IsProblem);
            toast.Add(Widgets.Text(notice.Text, notice.IsProblem ? "sw-title" : "sw-muted"));
            toasts.Insert(0, toast);
            while (toasts.childCount > MaxVisible) toasts.RemoveAt(toasts.childCount - 1);
            toast.schedule.Execute(() => toast.style.opacity = 0f).StartingIn(VisibleMilliseconds);
            toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(VisibleMilliseconds + 500);
        }
    }
}
