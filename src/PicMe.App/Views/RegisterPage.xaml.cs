using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class RegisterPage : ContentPage
{
    public RegisterPage() : this(App.Services.GetRequiredService<RegisterViewModel>())
    {
    }

    public RegisterPage(RegisterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
