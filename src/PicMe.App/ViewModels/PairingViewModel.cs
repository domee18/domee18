using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;

namespace PicMe.ViewModels;

public partial class PairingViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly AuthState _auth;

    [ObservableProperty]
    private string? _inviteCode;

    [ObservableProperty]
    private string _codeToAccept = string.Empty;

    [ObservableProperty]
    private string? _statusMessage;

    public bool HasInviteCode => !string.IsNullOrEmpty(InviteCode);

    partial void OnInviteCodeChanged(string? value) => OnPropertyChanged(nameof(HasInviteCode));

    public PairingViewModel(ApiService api, AuthState auth)
    {
        _api = api;
        _auth = auth;
    }

    [RelayCommand]
    private async Task CreateInviteAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var invite = await _api.CreateInviteAsync();
            InviteCode = invite.Code;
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
    private async Task ShareInviteAsync()
    {
        if (string.IsNullOrEmpty(InviteCode))
            return;

        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "PicMe – lass uns zu zweit posten",
            Text = $"Sei meine andere Hälfte auf PicMe. Mein Code: {InviteCode}"
        });
    }

    [RelayCommand]
    private async Task AcceptCodeAsync()
    {
        if (IsBusy || string.IsNullOrWhiteSpace(CodeToAccept))
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var duo = await _api.AcceptInviteAsync(CodeToAccept.Trim());
            StatusMessage = $"Ihr seid jetzt verbunden mit {duo.PartnerName}!";
            await Shell.Current.GoToAsync(Routes.Posts);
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

    /// <summary>Prüft, ob inzwischen jemand den eigenen Code eingelöst hat.</summary>
    [RelayCommand]
    private async Task CheckStatusAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            var me = await _api.GetMeAsync();
            if (me.HasPartner)
                await Shell.Current.GoToAsync(Routes.Posts);
            else
                StatusMessage = "Noch niemand verbunden – teile deinen Code oder gib den Code deiner Person ein.";
        }
        catch (Exception)
        {
            ErrorMessage = "Status konnte nicht geprüft werden.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Logout()
    {
        _auth.Clear();
        Shell.Current.GoToAsync(Routes.Login);
    }
}
