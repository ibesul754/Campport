using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.Gaming.Input;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.ViewManagement;
using Windows.Graphics.Display;

namespace CampDefenceXbox
{
    // build 1.0.4: the shell shows a plain text screen first,
    // with NO WebView2 created. WebView2 is only created after the user
    // presses A / clicks the button, one stage at a time with the stage
    // name on screen. This isolates whether the startup crash is the
    // shell itself (crash before this screen) or WebView2 creation /
    // initialization / navigation (crash after pressing the button, at
    // the stage shown). Known documented issue: WebView2 in a UWP Game
    // crashes Xbox (MicrosoftEdge/WebView2Feedback#5404); the reporter
    // found it works as an App and that even a bare new WebView2()
    // triggers it, while other WinUI controls are fine.
    public sealed partial class MainPage : Page
    {
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private WebView2 _web;
        private bool _ready;
        private bool _started;

        public MainPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Application.Current.RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
        }

        private void SetStatus(string text)
        {
            Status.Text = text;
            DiagPanel.Visibility = Visibility.Visible;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            var view = ApplicationView.GetForCurrentView();
            view.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);
            if (!view.IsFullScreenMode) view.TryEnterFullScreenMode();
            var b = view.VisibleBounds;
            var dpi = DisplayInformation.GetForCurrentView().LogicalDpi;
            SetStatus("1.0.4: shell started, starting game automatically...\n" +
                      "Window " + (int)b.Width + "x" + (int)b.Height +
                      " @ " + (int)dpi + " dpi, fullscreen=" + view.IsFullScreenMode);
            StartButton.Focus(FocusState.Programmatic);
            await Task.Delay(2000);
            OnStartClick(this, null);
        }

        private async void OnStartClick(object sender, RoutedEventArgs e)
        {
            if (_started) return;
            _started = true;
            StartButton.IsEnabled = false;
            try
            {
                SetStatus("Stage 1/4: creating WebView2 control (new WebView2)...");
                await Task.Delay(1500);
                _web = new WebView2();

                SetStatus("Stage 2/4: adding WebView2 to the page...");
                await Task.Delay(1500);
                Root.Children.Insert(0, _web);
                Windows.UI.Xaml.Controls.Canvas.SetZIndex(DiagPanel, 10);

                SetStatus("Stage 3/4: EnsureCoreWebView2Async (starting Edge runtime)...");
                await Task.Delay(1500);
                await _web.EnsureCoreWebView2Async();
                var core = _web.CoreWebView2;
                if (core == null) throw new InvalidOperationException("CoreWebView2 is null after EnsureCoreWebView2Async");
                core.Settings.IsStatusBarEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.IsZoomControlEnabled = false;
                core.SetVirtualHostNameToFolderMapping(
                    "campdefence.local", "www", CoreWebView2HostResourceAccessKind.Allow);
                core.NavigationCompleted += (s, args) =>
                {
                    _ready = args.IsSuccess;
                    if (args.IsSuccess) DiagPanel.Visibility = Visibility.Collapsed;
                    else SetStatus("Stage 4/4 failed: navigation error " + args.WebErrorStatus +
                                   "\nScreenshot this and send it.");
                };
                core.ProcessFailed += (s, args) =>
                    SetStatus("WebView2 process failed: " + args.ProcessFailedKind + " / " + args.Reason +
                              "\nScreenshot this and send it.");
                core.WebMessageReceived += (s, args) =>
                {
                    try { SetStatus(args.TryGetWebMessageAsString()); } catch { }
                };

                SetStatus("Stage 4/4: navigating to the game...");
                await Task.Delay(1500);
                _web.Source = new Uri("https://campdefence.local/index.html");
                _web.Focus(FocusState.Programmatic);

                _timer.Interval = TimeSpan.FromMilliseconds(16);
                _timer.Tick += OnTick;
                _timer.Start();
            }
            catch (Exception ex)
            {
                SetStatus("WebView2 failed at the stage shown before this message.\n\n" +
                          ex.GetType().Name + " 0x" + ex.HResult.ToString("X8") + "\n" + ex.Message +
                          "\nScreenshot this and send it.");
            }
        }

        private async void OnTick(object sender, object e)
        {
            if (!_ready || _web?.CoreWebView2 == null || Gamepad.Gamepads.Count == 0) return;
            var r = Gamepad.Gamepads[0].GetCurrentReading();
            string F(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);
            var js = "window.__hostGamepad && window.__hostGamepad({" +
                $"lx:{F(r.LeftThumbstickX)},ly:{F(r.LeftThumbstickY)}," +
                $"rx:{F(r.RightThumbstickX)},ry:{F(r.RightThumbstickY)}," +
                $"lt:{F(r.LeftTrigger)},rt:{F(r.RightTrigger)}," +
                $"b:{(int)r.Buttons}}});";
            try { await _web.CoreWebView2.ExecuteScriptAsync(js); } catch { }
        }
    }
}
