using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;

namespace PicMe.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly ApiService _api;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    public LoginViewModel(ApiService api)
    {
        _api = api;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            await _api.LoginAsync(Email.Trim(), Password);
            var me = await _api.GetMeAsync();
            await Shell.Current.GoToAsync(me.HasPartner ? Routes.Posts : Routes.Pairing);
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
    private Task GoToRegisterAsync() => Shell.Current.GoToAsync(Routes.Register);
}
