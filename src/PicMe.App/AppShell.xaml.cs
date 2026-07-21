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
        Routing.RegisterRoute(Routes.NewMoment, typeof(NewMomentPage));
        Routing.RegisterRoute(Routes.Moment, typeof(MomentDetailPage));
    }
}
