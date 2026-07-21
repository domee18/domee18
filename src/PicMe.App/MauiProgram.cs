using Microsoft.Extensions.Logging;
using PicMe.Services;
using PicMe.ViewModels;
using PicMe.Views;

namespace PicMe;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // --- Infrastruktur ---
        builder.Services.AddSingleton<HttpClient>();
        builder.Services.AddSingleton<AuthState>();
        builder.Services.AddSingleton<ApiService>();

        // --- Shell ---
        builder.Services.AddSingleton<AppShell>();

        // --- ViewModels ---
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<PairingViewModel>();
        builder.Services.AddTransient<FeedViewModel>();
        builder.Services.AddTransient<NewMomentViewModel>();
        builder.Services.AddTransient<MomentDetailViewModel>();

        // --- Views ---
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<PairingPage>();
        builder.Services.AddTransient<FeedPage>();
        builder.Services.AddTransient<NewMomentPage>();
        builder.Services.AddTransient<MomentDetailPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
