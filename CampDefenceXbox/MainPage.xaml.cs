using System;
using System.Globalization;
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
        private bool _ready;

        public MainPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            // Xbox: keep pointer (mouse) mode so a USB mouse works and the
            // WebView2 does not trap XY focus navigation.
            Application.Current.RequiresPointerMode = ApplicationRequiresPointerMode.WhenRequested;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            await Web.EnsureCoreWebView2Async();
            var core = Web.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            // Serve the packaged Godot web export from a virtual HTTPS host.
            // Secure context is required for Gamepad/WebAudio APIs.
            core.SetVirtualHostNameToFolderMapping(
                "campdefence.local", "www", CoreWebView2HostResourceAccessKind.Allow);
            core.NavigationCompleted += (s, args) => { _ready = args.IsSuccess; };
            Web.Source = new Uri("https://campdefence.local/index.html");
            Web.Focus(FocusState.Programmatic);

            // The Gamepad API does not reach WebView2 content on UWP/Xbox,
            // so poll Windows.Gaming.Input natively and bridge the state
            // to the page (~60 Hz). host-bridge.js turns it into a virtual
            // cursor + synthetic mouse/keyboard events on the Godot canvas.
            _timer.Interval = TimeSpan.FromMilliseconds(16);
            _timer.Tick += OnTick;
            _timer.Start();
        }

        private async void OnTick(object sender, object e)
        {
            if (!_ready || Gamepad.Gamepads.Count == 0) return;
            var r = Gamepad.Gamepads[0].GetCurrentReading();
            string F(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);
            var js = "window.__hostGamepad && window.__hostGamepad({" +
                $"lx:{F(r.LeftThumbstickX)},ly:{F(r.LeftThumbstickY)}," +
                $"rx:{F(r.RightThumbstickX)},ry:{F(r.RightThumbstickY)}," +
                $"lt:{F(r.LeftTrigger)},rt:{F(r.RightTrigger)}," +
                $"b:{(int)r.Buttons}}});";
            try { await Web.CoreWebView2.ExecuteScriptAsync(js); } catch { }
        }
    }
}
