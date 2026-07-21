using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;
using PicMe.Shared;

namespace PicMe.ViewModels;

public partial class PostDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string? _postId;

    [ObservableProperty]
    private PostDto? _post;

    [ObservableProperty]
    private string? _completePhotoPath;

    [ObservableProperty]
    private string _completeCaption = string.Empty;

    public bool IsRevealed => Post?.Status == PostStatus.Revealed;

    /// <summary>Ich muss meine Hälfte noch blind versiegeln.</summary>
    public bool IsWaitingForMe => Post?.IsWaitingForMe ?? false;

    /// <summary>Ich habe gestartet und warte darauf, dass mein:e Partner:in blind ergänzt.</summary>
    public bool IsWaitingForPartner =>
        Post is { Status: PostStatus.AwaitingPartner, IsMine: true };

    public bool HasCompletePhoto => !string.IsNullOrEmpty(CompletePhotoPath);

    partial void OnPostChanged(PostDto? value)
    {
        OnPropertyChanged(nameof(IsRevealed));
        OnPropertyChanged(nameof(IsWaitingForMe));
        OnPropertyChanged(nameof(IsWaitingForPartner));
    }

    partial void OnCompletePhotoPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasCompletePhoto));
        CompleteCommand.NotifyCanExecuteChanged();
    }

    public PostDetailViewModel(ApiService api)
    {
        _api = api;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var value))
        {
            PostId = value?.ToString();
            _ = LoadAsync();
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy || string.IsNullOrEmpty(PostId))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            // Es wird stets nur der Post in seinem aktuellen Zustand geladen.
            // Die Partner-Hälfte ist vor dem Reveal serverseitig gar nicht enthalten.
            Post = await _api.GetPostAsync(PostId);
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
    private async Task CapturePhotoAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            ErrorMessage = "Auf diesem Gerät ist keine Kamera verfügbar.";
            return;
        }

        try
        {
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is not null)
                CompletePhotoPath = await CopyLocalAsync(photo);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Foto konnte nicht aufgenommen werden: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task PickPhotoAsync()
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync();
            if (photo is not null)
                CompletePhotoPath = await CopyLocalAsync(photo);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Foto konnte nicht gewählt werden: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(HasCompletePhoto))]
    private async Task CompleteAsync()
    {
        if (IsBusy || string.IsNullOrEmpty(PostId) || string.IsNullOrEmpty(CompletePhotoPath))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            // Antwort ist bereits revealed -> beide Hälften kommen jetzt (und erst jetzt) zurück.
            Post = await _api.CompletePostAsync(PostId, CompletePhotoPath, CompleteCaption);
            CompletePhotoPath = null;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Deine Hälfte konnte nicht gesendet werden.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task BackToPostsAsync() => Shell.Current.GoToAsync(Routes.Posts);

    private static async Task<string> CopyLocalAsync(FileResult photo)
    {
        var localPath = Path.Combine(FileSystem.CacheDirectory, $"{Guid.NewGuid():N}_{photo.FileName}");
        await using var source = await photo.OpenReadAsync();
        await using var target = File.Create(localPath);
        await source.CopyToAsync(target);
        return localPath;
    }
}
