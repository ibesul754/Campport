using System;
using Windows.ApplicationModel.Activation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace CampDefenceXbox
{
    sealed partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // Diagnostic: keep the app alive on managed unhandled
            // exceptions so the failure can be seen instead of a silent
            // close at the splash screen. Native crashes (e.g. inside
            // WebView2) cannot be caught here.
            UnhandledException += (s, e) => { e.Handled = true; };
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            var frame = Window.Current.Content as Frame ?? new Frame();
            Window.Current.Content = frame;
            if (frame.Content == null) frame.Navigate(typeof(MainPage), e.Arguments);
            Window.Current.Activate();
        }
    }
}
