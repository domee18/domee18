using PicMe.ViewModels;
using PicMe.Views;

namespace PicMe;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Detail-/Push-Seiten als Routen registrieren.
        Routing.RegisterRoute(Routes.Register, typeof(RegisterPage));
        Routing.RegisterRoute(Routes.NewPost, typeof(NewPostPage));
        Routing.RegisterRoute(Routes.Post, typeof(PostDetailPage));
        Routing.RegisterRoute(Routes.Notifications, typeof(NotificationsPage));
    }
}
