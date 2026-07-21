using Microsoft.Extensions.DependencyInjection;
using PicMe.Shared;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class NotificationsPage : ContentPage
{
    private readonly NotificationsViewModel _viewModel;

    public NotificationsPage() : this(App.Services.GetRequiredService<NotificationsViewModel>())
    {
    }

    public NotificationsPage(NotificationsViewModel viewModel)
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

    private void OnNotificationSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is NotificationDto notification)
            _viewModel.OpenCommand.Execute(notification);

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;
    }
}
