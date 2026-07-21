using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;

namespace PicMe.ViewModels;

public partial class NewMomentViewModel : BaseViewModel
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string? _photoPath;

    [ObservableProperty]
    private string _caption = string.Empty;

    public bool HasPhoto => !string.IsNullOrEmpty(PhotoPath);

    partial void OnPhotoPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasPhoto));
        SubmitCommand.NotifyCanExecuteChanged();
    }

    public NewMomentViewModel(ApiService api)
    {
        _api = api;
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
                PhotoPath = await CopyLocalAsync(photo);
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
                PhotoPath = await CopyLocalAsync(photo);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Foto konnte nicht gewählt werden: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(HasPhoto))]
    private async Task SubmitAsync()
    {
        if (IsBusy || string.IsNullOrEmpty(PhotoPath))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            await _api.StartMomentAsync(PhotoPath, Caption);
            await Shell.Current.GoToAsync(Routes.Feed);
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Der Moment konnte nicht gesendet werden.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static async Task<string> CopyLocalAsync(FileResult photo)
    {
        var localPath = Path.Combine(FileSystem.CacheDirectory, $"{Guid.NewGuid():N}_{photo.FileName}");
        await using var source = await photo.OpenReadAsync();
        await using var target = File.Create(localPath);
        await source.CopyToAsync(target);
        return localPath;
    }
}
