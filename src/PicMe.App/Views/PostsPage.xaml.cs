using Microsoft.Extensions.DependencyInjection;
using PicMe.Shared;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class PostsPage : ContentPage
{
    private readonly PostsViewModel _viewModel;

    public PostsPage() : this(App.Services.GetRequiredService<PostsViewModel>())
    {
    }

    public PostsPage(PostsViewModel viewModel)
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

    private void OnPostSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is PostDto post)
            _viewModel.OpenPostCommand.Execute(post);

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;
    }
}
