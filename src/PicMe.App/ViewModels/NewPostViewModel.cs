using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;

namespace PicMe.ViewModels;

public partial class NewPostViewModel : BaseViewModel
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string _prompt = string.Empty;

    [ObservableProperty]
    private string? _photoPath;

    [ObservableProperty]
    private string _caption = string.Empty;

    public ObservableCollection<string> Suggestions { get; } = new();

    public bool HasPhoto => !string.IsNullOrEmpty(PhotoPath);
    public bool CanSubmit => HasPhoto && !string.IsNullOrWhiteSpace(Prompt);

    partial void OnPhotoPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasPhoto));
        OnPropertyChanged(nameof(CanSubmit));
        SubmitCommand.NotifyCanExecuteChanged();
    }

    partial void OnPromptChanged(string value)
    {
        OnPropertyChanged(nameof(CanSubmit));
        SubmitCommand.NotifyCanExecuteChanged();
    }

    public NewPostViewModel(ApiService api)
    {
        _api = api;
    }

    [RelayCommand]
    public async Task LoadSuggestionsAsync()
    {
        if (Suggestions.Count > 0)
            return;

        try
        {
            var prompts = await _api.GetPromptsAsync();
            foreach (var p in prompts)
                Suggestions.Add(p);
        }
        catch
        {
            // Vorschläge sind optional – ein leeres Feld bleibt bedienbar.
        }
    }

    [RelayCommand]
    private void UseSuggestion(string? suggestion)
    {
        if (!string.IsNullOrWhiteSpace(suggestion))
            Prompt = suggestion;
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

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        if (IsBusy || !CanSubmit)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            await _api.StartPostAsync(Prompt.Trim(), PhotoPath!, Caption);
            await Shell.Current.GoToAsync(Routes.Posts);
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Der Post konnte nicht gesendet werden.";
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
