using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Waller.Native.App.ViewModels;

namespace Waller.Native.App.Controls;

/// <summary>The one place for messages. Every notice reaches screen readers; only some are shown.</summary>
public sealed partial class NoticeBar : UserControl
{
    private static readonly TimeSpan InfoTime = TimeSpan.FromSeconds(4);

    private readonly DispatcherTimer timer = new() { Interval = InfoTime };
    private readonly MotionValue presence;

    public NoticeBar()
    {
        InitializeComponent();
        presence = new MotionValue(0, Apply, seconds: 0.25, precision: 0.005) { Settled = CollapseWhenGone };
        timer.Tick += (_, _) => ViewModel?.DismissNotice();
    }

    public MainPageViewModel? ViewModel
    {
        get;
        set
        {
            if (field is not null)
            {
                field.PropertyChanged -= OnViewModelPropertyChanged;
            }

            field = value;
            Bindings.Update();
            if (value is not null)
            {
                value.PropertyChanged += OnViewModelPropertyChanged;
            }
        }
    }

    // A UserControl has no automation peer of its own, and notices are announced through one.
    protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(MainPageViewModel.Notice))
        {
            Show(ViewModel?.Notice);
        }
    }

    private void Show(Notice? notice)
    {
        timer.Stop();
        if (notice is not null)
        {
            FrameworkElementAutomationPeer.CreatePeerForElement(this).RaiseNotificationEvent(
                AutomationNotificationKind.Other,
                AutomationNotificationProcessing.MostRecent,
                notice.Text,
                nameof(NoticeBar));
        }

        if (notice is null or { Tone: NoticeTone.Quiet })
        {
            presence.To(0);
            return;
        }

        var isError = notice.Tone == NoticeTone.Error;
        Message.Text = notice.Text;
        ToolTipService.SetToolTip(Message, notice.Text);
        ErrorIcon.Visibility = CloseButton.Visibility = isError ? Visibility.Visible : Visibility.Collapsed;
        Surface.Visibility = Visibility.Visible;
        presence.To(1);
        if (!isError)
        {
            timer.Start();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs args) => ViewModel?.DismissNotice();

    private void Apply(double value)
    {
        Surface.Opacity = Math.Clamp(value, 0, 1);
        Shift.TranslateY = -8 * (1 - value);
    }

    private void CollapseWhenGone()
    {
        if (presence.Target == 0)
        {
            Surface.Visibility = Visibility.Collapsed;
        }
    }
}
