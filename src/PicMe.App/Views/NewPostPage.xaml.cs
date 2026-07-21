using Microsoft.Extensions.DependencyInjection;
using PicMe.ViewModels;

namespace PicMe.Views;

public partial class NewPostPage : ContentPage
{
    private readonly NewPostViewModel _viewModel;

    public NewPostPage() : this(App.Services.GetRequiredService<NewPostViewModel>())
    {
    }

    public NewPostPage(NewPostViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadSuggestionsAsync();
    }

    private void OnSuggestionSelected(object sender, EventArgs e)
    {
        if (sender is Picker picker && picker.SelectedItem is string suggestion)
            _viewModel.UseSuggestionCommand.Execute(suggestion);
    }
}
