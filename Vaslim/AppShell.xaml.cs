using Vaslim.Services;

namespace Vaslim
{
    public partial class AppShell : Shell
    {
        public AppShell(ILocalizationService localization)
        {
            InitializeComponent();

            // Drives the translated tab titles and the left-to-right / right-to-left layout.
            BindingContext = localization;
        }
    }
}
