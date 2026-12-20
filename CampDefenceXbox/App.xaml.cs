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
            // Full screen from the first launch: without this the Xbox
            // window stayed at a quarter of a 4K screen (1920x1080
            // logical bounds, pointer confined to that quarter).
            ApplicationView.PreferredLaunchWindowingMode =
                ApplicationViewWindowingMode.FullScreen;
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
                var view = ApplicationView.GetForCurrentView();
                view.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow);
                if (!view.IsFullScreenMode) view.TryEnterFullScreenMode();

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
}
