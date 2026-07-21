using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class NewMomentPage : ContentPage
{
    public NewMomentPage() : this(App.Services.GetRequiredService<NewMomentViewModel>())
    {
    }

    public NewMomentPage(NewMomentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
