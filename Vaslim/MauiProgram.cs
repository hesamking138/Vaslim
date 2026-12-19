using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Handlers.Items;
using Vaslim.Services;
using Vaslim.ViewModels;
using Vaslim.Views;


#if WINDOWS
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinScrollBarVisibility = Microsoft.UI.Xaml.Controls.ScrollBarVisibility;
#endif

namespace Vaslim
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
					fonts.AddFont("Vazirmatn-Regular.ttf", "VazirmatnRegular");
					fonts.AddFont("Vazirmatn-SemiBold.ttf", "VazirmatnSemibold");
                });

            // ---- Services ----
            builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IPreferencesStore, MauiPreferencesStore>();
            builder.Services.AddSingleton<IUiDispatcher, MauiUiDispatcher>();
            builder.Services.AddSingleton<IAppInfoService, MauiAppInfoService>();
            builder.Services.AddSingleton<IClipboardService, MauiClipboardService>();
            builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
            builder.Services.AddSingleton<ITrafficCounter, TrafficCounter>();
            builder.Services.AddSingleton<IPingService, PingService>();
            builder.Services.AddSingleton<INetworkDiagnosticsService, NetworkDiagnosticsService>();
            builder.Services.AddSingleton<ISiteMonitorService, SiteMonitorService>();
            builder.Services.AddSingleton<IGameCatalog, GameCatalog>();
            builder.Services.AddSingleton<IDialogService, DialogService>();

            // ---- ViewModels (singletons: results and polling state survive tab switches) ----
            builder.Services.AddSingleton<MonitorViewModel>();
            builder.Services.AddSingleton<DiagnosticsViewModel>();
            builder.Services.AddSingleton<GamePingViewModel>();
            builder.Services.AddSingleton<SettingsViewModel>();

            // ---- Shell + Views ----
            builder.Services.AddSingleton<AppShell>();
            builder.Services.AddTransient<DiagnosticsPage>();
            builder.Services.AddTransient<MonitorPage>();
            builder.Services.AddTransient<GamePingPage>();
            builder.Services.AddTransient<SettingsPage>();

#if WINDOWS
            CollectionViewHandler.Mapper.AppendToMapping("HideScrollBars", (handler, view) =>
            {
                handler.PlatformView.Loaded += (sender, args) =>
                {
                    var scrollViewer = FindDescendant<ScrollViewer>(handler.PlatformView);

                    if (scrollViewer != null)
                    {
                        scrollViewer.VerticalScrollBarVisibility = WinScrollBarVisibility.Hidden;
                        scrollViewer.HorizontalScrollBarVisibility = WinScrollBarVisibility.Hidden;
                    }
                };
            });
#endif

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

#if WINDOWS
        private static T? FindDescendant<T>(DependencyObject parent)
            where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T result)
                    return result;

                var descendant = FindDescendant<T>(child);

                if (descendant != null)
                    return descendant;
            }

            return null;
        }
#endif
    }
}
