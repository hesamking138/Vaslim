using Vaslim.ViewModels;

namespace Vaslim.Views;

public partial class GamePingPage : ContentPage
{
    private readonly GamePingViewModel _viewModel;

    public GamePingPage(GamePingViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    // The ping loop only runs while this page is on screen.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartPinging();
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopPinging();
        base.OnDisappearing();
    }
}
