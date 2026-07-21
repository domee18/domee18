using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;
using PicMe.Shared;

namespace PicMe.ViewModels;

public partial class PostsViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly AuthState _auth;
    private readonly NotificationCoordinator _notifications;

    [ObservableProperty]
    private string _title = "PicMe";

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private int _unreadCount;

    public bool HasUnread => UnreadCount > 0;

    partial void OnUnreadCountChanged(int value) => OnPropertyChanged(nameof(HasUnread));

    public ObservableCollection<PostDto> Posts { get; } = new();

    public PostsViewModel(ApiService api, AuthState auth, NotificationCoordinator notifications)
    {
        _api = api;
        _auth = auth;
        _notifications = notifications;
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

            var me = await _api.GetMeAsync();
            if (!me.HasPartner)
            {
                await Shell.Current.GoToAsync(Routes.Pairing);
                return;
            }

            Title = $"{me.DisplayName} & {me.PartnerName}";

            var posts = await _api.GetPostsAsync();
            Posts.Clear();
            foreach (var post in posts)
                Posts.Add(post);

            IsEmpty = Posts.Count == 0;

            // Benachrichtigungen abgleichen (zeigt neue als OS-Benachrichtigung).
            await _notifications.EnsurePermissionAsync();
            UnreadCount = await _notifications.SyncAsync();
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
    private Task StartPostAsync() => Shell.Current.GoToAsync(Routes.NewPost);

    [RelayCommand]
    private Task OpenNotificationsAsync() => Shell.Current.GoToAsync(Routes.Notifications);

    [RelayCommand]
    private async Task OpenPostAsync(PostDto? post)
    {
        if (post is null)
            return;
        await Shell.Current.GoToAsync($"{Routes.Post}?id={post.Id}");
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _auth.Clear();
        await Shell.Current.GoToAsync(Routes.Login);
    }
}
