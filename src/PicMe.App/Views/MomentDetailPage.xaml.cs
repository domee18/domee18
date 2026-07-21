using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class MomentDetailPage : ContentPage
{
    public MomentDetailPage() : this(App.Services.GetRequiredService<MomentDetailViewModel>())
    {
    }

    public MomentDetailPage(MomentDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
