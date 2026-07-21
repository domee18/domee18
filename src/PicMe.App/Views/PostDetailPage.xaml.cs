using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class PostDetailPage : ContentPage
{
    public PostDetailPage() : this(App.Services.GetRequiredService<PostDetailViewModel>())
    {
    }

    public PostDetailPage(PostDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
