using Microsoft.Extensions.DependencyInjection;
using Vaslim.Services;
using Vaslim.ViewModels;

namespace Vaslim
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;
        private readonly MonitorViewModel _monitor;
        private readonly ILocalizationService _localization;

        public App(IServiceProvider services, MonitorViewModel monitor, ILocalizationService localization)
        {
            InitializeComponent();

            _services = services;
            _monitor = monitor;
            _localization = localization;

            // The design is dark-only.
            UserAppTheme = AppTheme.Dark;

            ApplyFonts();
            _localization.LanguageChanged += (_, _) => ApplyFonts();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(_services.GetRequiredService<AppShell>());

            // Keep the live monitor polling while the app is visible; pause it otherwise.
            window.Created += (_, _) => _monitor.Start();
            window.Resumed += (_, _) => _monitor.Start();
            window.Stopped += (_, _) => _monitor.Stop();
            window.Destroying += (_, _) => _monitor.Stop();

#if WINDOWS
            ConfigureDesktopWindow(window);
#endif

            return window;
        }

#if WINDOWS
        /// <summary>Opens as a centred square (at most 960 x 960 and never taller than the screen); still resizable.</summary>
        private static void ConfigureDesktopWindow(Window window)
        {
            var display = DeviceDisplay.Current.MainDisplayInfo;
            double screenWidth = display.Width / display.Density;
            double screenHeight = display.Height / display.Density;

            double side = Math.Min(960, screenHeight * 0.9);

            window.MinimumWidth = Math.Min(640, side);
            window.MinimumHeight = Math.Min(640, side);
            window.Width = side;
            window.Height = side;
            window.X = Math.Max(0, (screenWidth - side) / 2);
            window.Y = Math.Max(0, (screenHeight - side) / 2);
        }
#endif

        /// <summary>Farsi uses Vazirmatn (the Latin-only default font has no Arabic-script glyphs).</summary>
        private void ApplyFonts()
        {
            bool farsi = _localization.CurrentLanguage == "fa";
            Resources["AppFontRegular"] = farsi ? "VazirmatnRegular" : "OpenSansRegular";
            Resources["AppFontSemibold"] = farsi ? "VazirmatnSemibold" : "OpenSansSemibold";
        }
    }
}
