using Vaslim.ViewModels;

namespace Vaslim.Views;

public partial class MonitorPage : ContentPage
{
    public MonitorPage(MonitorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
