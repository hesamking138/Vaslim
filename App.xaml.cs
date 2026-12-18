using Microsoft.Extensions.DependencyInjection;
using Vaslim.ViewModels;

namespace Vaslim
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;
        private readonly MonitorViewModel _monitor;

        public App(IServiceProvider services, MonitorViewModel monitor)
        {
            InitializeComponent();
            _services = services;
            _monitor = monitor;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(_services.GetRequiredService<AppShell>());

            // Keep the live monitor polling while the app is visible; pause it otherwise.
            window.Created += (_, _) => _monitor.Start();
            window.Resumed += (_, _) => _monitor.Start();
            window.Stopped += (_, _) => _monitor.Stop();
            window.Destroying += (_, _) => _monitor.Stop();

            return window;
        }
    }
}
