using System;
using Windows.ApplicationModel.Activation;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace CampDefenceXbox
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // Optional on Xbox: PreferredLaunchWindowingMode may throw
            // NotSupportedException (0x80131515) there. Never let an
            // optional windowing call stop startup.
            try
            {
                ApplicationView.PreferredLaunchWindowingMode =
                    ApplicationViewWindowingMode.FullScreen;
            }
            catch { }
            // Do NOT silently swallow startup exceptions: with
            // Handled=true and no UI, a navigation failure leaves the
            // app hanging forever on the splash screen (Microsoft docs
            // warn exactly about this). Show the error instead.
            UnhandledException += (s, e) =>
            {
                e.Handled = true;
                ShowError(e.Exception);
            };
        }

        private static void ShowError(Exception ex)
        {
            try
            {
                var text = new TextBlock
                {
                    Text = "STARTUP ERROR\n\n" +
                           (ex == null ? "unknown" :
                            ex.GetType().Name + " 0x" + ex.HResult.ToString("X8") +
                            "\n" + ex.Message) +
                           "\n\nScreenshot this and send it.",
                    Foreground = new SolidColorBrush(Windows.UI.Colors.White),
                    FontSize = 30,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(60),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Window.Current.Content = new Grid
                {
                    Background = new SolidColorBrush(Windows.UI.Colors.Black),
                    Children = { text }
                };
                Window.Current.Activate();
            }
            catch { }
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            try
            {
                // Each optional windowing call guarded separately:
                // SetDesiredBoundsMode/TryEnterFullScreenMode can throw
                // NotSupportedException on Xbox; log and continue.
                try
                {
                    var view = ApplicationView.GetForCurrentView();
                    try { view.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow); }
                    catch (Exception ex) { StartupLog.Add("SetDesiredBoundsMode: " + ex.GetType().Name); }
                    try { if (!view.IsFullScreenMode) view.TryEnterFullScreenMode(); }
                    catch (Exception ex) { StartupLog.Add("TryEnterFullScreenMode: " + ex.GetType().Name); }
                }
                catch (Exception ex) { StartupLog.Add("GetForCurrentView: " + ex.GetType().Name); }

                var frame = Window.Current.Content as Frame ?? new Frame();
                Window.Current.Content = frame;
                if (frame.Content == null) frame.Navigate(typeof(MainPage), e.Arguments);
                Window.Current.Activate();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    // Stage log shown on the status screen; optional-call failures
    // are recorded here instead of stopping startup.
    internal static class StartupLog
    {
        private static readonly System.Collections.Generic.List<string> Lines =
            new System.Collections.Generic.List<string>();
        public static void Add(string line) { Lines.Add(line); }
        public static string Text => string.Join("\n", Lines);
    }
}
