using Microsoft.Extensions.Logging;
using PicMe.Services;
using PicMe.ViewModels;
using PicMe.Views;
using Plugin.LocalNotification;

namespace PicMe;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseLocalNotification()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // --- Infrastruktur ---
        builder.Services.AddSingleton<HttpClient>();
        builder.Services.AddSingleton<AuthState>();
        builder.Services.AddSingleton<ApiService>();
        builder.Services.AddSingleton<PushNotifier>();
        builder.Services.AddSingleton<NotificationCoordinator>();

        // --- Shell ---
        builder.Services.AddSingleton<AppShell>();

        // --- ViewModels ---
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<RegisterViewModel>();
        builder.Services.AddTransient<PairingViewModel>();
        builder.Services.AddTransient<PostsViewModel>();
        builder.Services.AddTransient<NewPostViewModel>();
        builder.Services.AddTransient<PostDetailViewModel>();
        builder.Services.AddTransient<NotificationsViewModel>();

        // --- Views ---
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<PairingPage>();
        builder.Services.AddTransient<PostsPage>();
        builder.Services.AddTransient<NewPostPage>();
        builder.Services.AddTransient<PostDetailPage>();
        builder.Services.AddTransient<NotificationsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
