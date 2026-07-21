using PicMe.Services;
using PicMe.ViewModels;

namespace PicMe;

public partial class App : Application
{
    /// <summary>Zugriff auf den DI-Container für parameterlose Seiten-Konstruktoren.</summary>
    public static IServiceProvider Services { get; private set; } = default!;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        Services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = (AppShell)Services.GetService(typeof(AppShell))!;
        var window = new Window(shell);

        // Auto-Login: gespeichertes Token prüfen und zur passenden Startseite navigieren.
        shell.Dispatcher.Dispatch(async () => await BootstrapAsync());

        return window;
    }

    private static async Task BootstrapAsync()
    {
        var auth = (AuthState)Services.GetService(typeof(AuthState))!;

        await auth.LoadAsync();
        if (!auth.IsLoggedIn)
        {
            await Shell.Current.GoToAsync(Routes.Login);
            return;
        }

        try
        {
            var api = (ApiService)Services.GetService(typeof(ApiService))!;
            var me = await api.GetMeAsync();
            await Shell.Current.GoToAsync(me.HasPartner ? Routes.Posts : Routes.Pairing);
        }
        catch
        {
            // Token abgelaufen oder Server nicht erreichbar -> zurück zum Login.
            auth.Clear();
            await Shell.Current.GoToAsync(Routes.Login);
        }
    }
}
