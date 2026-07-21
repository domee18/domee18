using CommunityToolkit.Mvvm.ComponentModel;

namespace PicMe.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));
}

/// <summary>Zentrale Routen-Namen für die Shell-Navigation.</summary>
public static class Routes
{
    public const string Login = "//login";
    public const string Pairing = "//pairing";
    public const string Posts = "//posts";

    public const string Register = "register";
    public const string NewPost = "newpost";
    public const string Post = "post";
    public const string Notifications = "notifications";
}
