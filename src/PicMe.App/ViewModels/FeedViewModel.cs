using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicMe.Services;
using PicMe.Shared;

namespace PicMe.ViewModels;

public partial class FeedViewModel : BaseViewModel
{
    private readonly ApiService _api;
    private readonly AuthState _auth;

    [ObservableProperty]
    private string _greeting = "PicMe";

    [ObservableProperty]
    private bool _isEmpty;

    public ObservableCollection<MomentDto> Moments { get; } = new();

    public FeedViewModel(ApiService api, AuthState auth)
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

            Greeting = $"{me.DisplayName} & {me.PartnerName}";

            var moments = await _api.GetMomentsAsync();
            Moments.Clear();
            foreach (var moment in moments)
                Moments.Add(moment);

            IsEmpty = Moments.Count == 0;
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
    private Task StartMomentAsync() => Shell.Current.GoToAsync(Routes.NewMoment);

    [RelayCommand]
    private async Task OpenMomentAsync(MomentDto? moment)
    {
        if (moment is null)
            return;
        await Shell.Current.GoToAsync($"{Routes.Moment}?id={moment.Id}");
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _auth.Clear();
        await Shell.Current.GoToAsync(Routes.Login);
    }
}
