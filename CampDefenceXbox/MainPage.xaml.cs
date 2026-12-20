using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.Gaming.Input;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;

namespace CampDefenceXbox
{
    public sealed partial class MainPage : Page
    {
        private readonly DispatcherTimer _timer = new DispatcherTimer();
        private WebView2 _web;
        private bool _ready;

        public MainPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Application.Current.RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
        }

        private void SetStatus(string text)
        {
            Status.Text = text;
            Status.Visibility = Visibility.Visible;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            // WebView2 is created in code, not XAML, so a failure to create
            // it can be caught and shown instead of crashing at the splash
            // screen. Known issue: WebView2 crashes Xbox when the package
            // runs as a Game (Dev Mode "treat UWP apps as games"); as an
            // App it works. See MicrosoftEdge/WebView2Feedback#5404.
            try
            {
                SetStatus("CampDefence: creating WebView2...");
                await Task.Delay(500);
                _web = new WebView2();
                Root.Children.Insert(0, _web);
                Windows.UI.Xaml.Controls.Canvas.SetZIndex(Status, 10);

                SetStatus("CampDefence: initializing WebView2...");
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
                    if (args.IsSuccess) Status.Visibility = Visibility.Collapsed;
                    else SetStatus("CampDefence: navigation failed: " + args.WebErrorStatus);
                };
                core.ProcessFailed += (s, args) =>
                    SetStatus("CampDefence: WebView2 process failed: " + args.ProcessFailedKind + " / " + args.Reason +
                              "\nScreenshot this and send it.");
                core.WebMessageReceived += (s, args) =>
                {
                    try { SetStatus(args.TryGetWebMessageAsString()); } catch { }
                };
                SetStatus("CampDefence: loading game...");
                _web.Source = new Uri("https://campdefence.local/index.html");
                _web.Focus(FocusState.Programmatic);

                _timer.Interval = TimeSpan.FromMilliseconds(16);
                _timer.Tick += OnTick;
                _timer.Start();
            }
            catch (Exception ex)
            {
                SetStatus("CampDefence failed to start WebView2.\n" +
                          "If Dev Mode treats UWP apps as games, turn that OFF " +
                          "(WebView2 crashes Xbox in Game classification).\n\n" +
                          ex.GetType().Name + " 0x" + ex.HResult.ToString("X8") + "\n" + ex.Message);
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
