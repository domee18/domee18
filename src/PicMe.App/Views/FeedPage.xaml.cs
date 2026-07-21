using Microsoft.Extensions.DependencyInjection;
using PicMe.Shared;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class FeedPage : ContentPage
{
    private readonly FeedViewModel _viewModel;

    public FeedPage() : this(App.Services.GetRequiredService<FeedViewModel>())
    {
    }

    public FeedPage(FeedViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    private void OnMomentSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is MomentDto moment)
            _viewModel.OpenMomentCommand.Execute(moment);

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;
    }
}
