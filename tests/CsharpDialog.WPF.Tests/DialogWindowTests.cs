using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using csharpDialog.Core;
using csharpDialog.Core.Models;
using csharpDialog.WPF;
using csharpDialog.WPF.Services;
using CSharpDialog.Core.Models;

namespace csharpDialog.WPF.Tests;

/// <summary>
/// Drives real dialog windows from inside the test process: events are raised on the
/// windows themselves, so no input is sent to the desktop.
/// </summary>
public class DialogWindowTests
{
    private static readonly Dispatcher Ui = StartUiThread();

    private static Dispatcher StartUiThread()
    {
        var ready = new TaskCompletionSource<Dispatcher>();
        var thread = new Thread(() =>
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.Result;
    }

    private static DialogConfiguration Config(params string[] modes)
    {
        var config = new DialogConfiguration { Title = "Test", Message = "Test" };
        foreach (var mode in modes)
            config.Metadata[mode] = true;
        return config;
    }

    private static DialogConfiguration Kiosk() => Config("FullscreenMode", "KioskMode");

    private static T? Find<T>() where T : Window => Application.Current.Windows.OfType<T>().FirstOrDefault();

    /// <summary>
    /// Shows the dialog, runs <paramref name="act"/> once it is up, and reports whether it
    /// was still open two seconds later. A dialog left open is then forced shut.
    /// </summary>
    private static (DialogResult Result, bool LeftOpen) Run(
        DialogConfiguration config, Action<WpfDialogService>? act = null, WpfDialogService? service = null,
        int waitSeconds = 2)
    {
        return Ui.Invoke(() =>
        {
            var dialogs = service ?? new WpfDialogService();
            var leftOpen = false;
            var done = false;

            After(TimeSpan.FromSeconds(1), () =>
            {
                act?.Invoke(dialogs);
                After(TimeSpan.FromSeconds(waitSeconds), () =>
                {
                    if (done)
                        return;
                    leftOpen = true;
                    foreach (var window in Application.Current.Windows.OfType<ProgressDialogWindow>().ToList())
                    {
                        window.AllowClose = true;
                        window.Close();
                    }
                    Find<FullscreenOverlayWindow>()?.Close();
                });
            });

            var result = dialogs.ShowDialog(config);
            done = true;
            return (result, leftOpen);
        });
    }

    private static void After(TimeSpan delay, Action action)
    {
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
    }

    private static Button OkButton()
    {
        var host = Find<FullscreenOverlayWindow>() is { } overlay
            ? (Border)overlay.FindName("DialogHost")
            : null;
        var root = host?.Child as FrameworkElement ?? (FrameworkElement)Find<ProgressDialogWindow>()!.Content;
        return (Button)LogicalTreeHelper.FindLogicalNode(root, "OkButton");
    }

    private static void Quit(WpfDialogService dialogs) => _ = dialogs.ProcessCommandAsync(new Command { Type = "quit" });

    [Fact]
    public void KioskClosesOnQuitCommand()
        => Assert.False(Run(Kiosk(), Quit).LeftOpen);

    [Fact]
    public void KioskClosesOnTimeout()
    {
        var config = Kiosk();
        config.Timeout = 2;

        var (result, leftOpen) = Run(config);

        Assert.False(leftOpen);
        Assert.Equal("timeout", result.ButtonPressed);
    }

    [Fact]
    public void KioskClosesOnButton()
    {
        var (result, leftOpen) = Run(Kiosk(), _ => OkButton().RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

        Assert.False(leftOpen);
        Assert.Equal("button1", result.ButtonPressed);
    }

    private static DialogConfiguration TwoButtons()
    {
        var config = Config("WindowMode");
        config.Buttons.Add(new DialogButton { Text = "Yes", Action = "button1" });
        config.Buttons.Add(new DialogButton { Text = "No", Action = "button2" });
        return config;
    }

    [Fact]
    public void SecondButtonCanBePressed()
    {
        var (result, leftOpen) = Run(TwoButtons(), _ => ((Button)LogicalTreeHelper.FindLogicalNode(
            (FrameworkElement)Find<ProgressDialogWindow>()!.Content, "SecondButton"))
            .RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));

        Assert.False(leftOpen);
        Assert.Equal("button2", result.ButtonPressed);
    }

    [Fact]
    public void ClosingAChoiceWithoutAnsweringIsNotButton1()
    {
        var (result, _) = Run(TwoButtons(), _ => Find<ProgressDialogWindow>()!.Close());

        Assert.Equal("closed", result.ButtonPressed);
    }

    // Window.Close() is what Alt+F4 ends up calling on the focused window.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OverlayRefusesToCloseWhileLocked(bool kiosk)
    {
        var config = kiosk ? Kiosk() : Config("FullscreenMode");
        config.Button1Disabled = !kiosk;
        var survived = false;

        var (_, leftOpen) = Run(config, dialogs =>
        {
            Find<FullscreenOverlayWindow>()!.Close();
            After(TimeSpan.FromMilliseconds(500), () =>
            {
                survived = Find<FullscreenOverlayWindow>() is { IsVisible: true };
                Quit(dialogs);
            });
        });

        Assert.True(survived);
        Assert.False(leftOpen);
    }

    [Fact]
    public void UnlockedOverlayStillCloses()
    {
        var (result, leftOpen) = Run(Config("FullscreenMode"), _ => Find<FullscreenOverlayWindow>()!.Close());

        Assert.False(leftOpen);
        Assert.Equal("ok", result.ButtonPressed);
    }

    [DllImport("user32.dll")]
    private static extern bool SetKeyboardState(byte[] state);

    private static bool Press(Window window, Key key)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        window.RaiseEvent(args);
        return args.Handled;
    }

    [Fact]
    public void QuitKeyWorksOnOverlay()
    {
        var config = Kiosk();
        config.QuitKey = "q";

        var (result, leftOpen) = Run(config, _ =>
        {
            // Holds Ctrl for this thread only.
            var state = new byte[256];
            state[0x11] = state[0xA2] = 0x80;
            SetKeyboardState(state);
            Press(Find<FullscreenOverlayWindow>()!, Key.Q);
            SetKeyboardState(new byte[256]);
        });

        Assert.False(leftOpen);
        Assert.Equal("quit", result.ButtonPressed);
    }

    [Fact]
    public void OverlaySuppressesDefaultKeys()
    {
        var config = Config("FullscreenMode");
        config.HideDefaultKeyboardAction = true;
        var handled = false;

        Run(config, dialogs =>
        {
            handled = Press(Find<FullscreenOverlayWindow>()!, Key.Escape);
            Quit(dialogs);
        });

        Assert.True(handled);
    }

    // The Cimian monitor adds its rows before the dialog is shown.
    [Theory]
    [InlineData("WindowMode")]
    [InlineData("FullscreenMode")]
    public void RowsAddedBeforeTheDialogIsShownAppear(string mode)
    {
        var dialogs = new WpfDialogService();
        _ = dialogs.AddListItemAsync("First", ListItemStatus.Pending, "Waiting...");
        _ = dialogs.AddListItemAsync("Second", ListItemStatus.Pending, "Waiting...");
        var rows = 0;

        Run(Config(mode), d =>
        {
            rows = ((StackPanel)Find<ProgressDialogWindow>()!.FindName("ListItemsPanel")).Children.Count;
            Quit(d);
        }, dialogs);

        Assert.Equal(2, rows);
    }

    [Fact]
    public void FactoryReturnsWpfServiceForFullscreen()
        => Assert.IsType<WpfDialogService>(DialogServiceFactory.CreateDialogService(Kiosk()));
}
