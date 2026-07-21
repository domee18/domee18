using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;
using PicMe.Shared;

namespace PicMe.ViewModels;

public partial class MomentDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string? _momentId;

    [ObservableProperty]
    private MomentDto? _moment;

    [ObservableProperty]
    private string? _completePhotoPath;

    [ObservableProperty]
    private string _completeCaption = string.Empty;

    public bool IsWaitingForMe => Moment?.IsWaitingForMe ?? false;
    public bool IsCompleted => Moment?.Status == MomentStatus.Completed;
    public bool IsExpired => Moment?.Status == MomentStatus.Expired;
    public bool IsWaitingForPartner =>
        Moment is { Status: MomentStatus.Pending } && !Moment.IsWaitingForMe;
    public bool HasCompletePhoto => !string.IsNullOrEmpty(CompletePhotoPath);

    partial void OnMomentChanged(MomentDto? value)
    {
        OnPropertyChanged(nameof(IsWaitingForMe));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(IsExpired));
        OnPropertyChanged(nameof(IsWaitingForPartner));
    }

    partial void OnCompletePhotoPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasCompletePhoto));
        CompleteCommand.NotifyCanExecuteChanged();
    }

    public MomentDetailViewModel(ApiService api)
    {
        _api = api;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var value))
        {
            MomentId = value?.ToString();
            _ = LoadAsync();
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (IsBusy || string.IsNullOrEmpty(MomentId))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            Moment = await _api.GetMomentAsync(MomentId);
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
        if (IsBusy || string.IsNullOrEmpty(MomentId) || string.IsNullOrEmpty(CompletePhotoPath))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            Moment = await _api.CompleteMomentAsync(MomentId, CompletePhotoPath, CompleteCaption);
            CompletePhotoPath = null;
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Die zweite Hälfte konnte nicht gesendet werden.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task BackToFeedAsync() => Shell.Current.GoToAsync(Routes.Feed);

    private static async Task<string> CopyLocalAsync(FileResult photo)
    {
        var localPath = Path.Combine(FileSystem.CacheDirectory, $"{Guid.NewGuid():N}_{photo.FileName}");
        await using var source = await photo.OpenReadAsync();
        await using var target = File.Create(localPath);
        await source.CopyToAsync(target);
        return localPath;
    }
}
