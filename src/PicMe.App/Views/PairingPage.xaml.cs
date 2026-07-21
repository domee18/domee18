using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class PairingPage : ContentPage
{
    public PairingPage() : this(App.Services.GetRequiredService<PairingViewModel>())
    {
    }

    public PairingPage(PairingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
