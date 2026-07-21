using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;

namespace PicMe.ViewModels;

public partial class RegisterViewModel : BaseViewModel
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    public RegisterViewModel(ApiService api)
    {
        _api = api;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            await _api.RegisterAsync(DisplayName.Trim(), Email.Trim(), Password);
            // Frisch registriert => es gibt noch keine:n Partner:in.
            await Shell.Current.GoToAsync(Routes.Pairing);
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception)
        {
            ErrorMessage = "Keine Verbindung zum Server. Läuft das Backend?";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task BackToLoginAsync() => Shell.Current.GoToAsync(Routes.Login);
}
