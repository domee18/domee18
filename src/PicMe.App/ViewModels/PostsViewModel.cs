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

    [ObservableProperty]
    private string _title = "PicMe";

    [ObservableProperty]
    private bool _isEmpty;

    public ObservableCollection<PostDto> Posts { get; } = new();

    public PostsViewModel(ApiService api, AuthState auth)
    {
        _api = api;
        _auth = auth;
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
