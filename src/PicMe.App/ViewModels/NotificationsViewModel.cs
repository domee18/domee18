using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;
using PicMe.Shared;

namespace PicMe.ViewModels;

public partial class NotificationsViewModel : BaseViewModel
{
    private readonly ApiService _api;

    [ObservableProperty]
    private bool _isEmpty;

    public ObservableCollection<NotificationDto> Items { get; } = new();

    public NotificationsViewModel(ApiService api)
    {
        _api = api;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;

            var items = await _api.GetNotificationsAsync();
            Items.Clear();
            foreach (var item in items)
                Items.Add(item);

            IsEmpty = Items.Count == 0;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Keine Verbindung zum Server.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenAsync(NotificationDto? notification)
    {
        if (notification is null)
            return;

        try
        {
            await _api.MarkNotificationReadAsync(notification.Id);
        }
        catch
        {
            // Als-gelesen-Markierung ist nicht kritisch für die Navigation.
        }

        await Shell.Current.GoToAsync($"{Routes.Post}?id={notification.PostId}");
    }

    [RelayCommand]
    private async Task MarkAllReadAsync()
    {
        try
        {
            await _api.MarkAllNotificationsReadAsync();
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private Task BackAsync() => Shell.Current.GoToAsync("..");
}
