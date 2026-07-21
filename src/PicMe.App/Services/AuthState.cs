using Microsoft.Maui.Storage;

namespace PicMe.Services;

/// <summary>Hält den aktuellen Login-Zustand und persistiert das JWT sicher.</summary>
public class AuthState
{
    private const string TokenKey = "picme_token";
    private const string UserIdKey = "picme_user_id";
    private const string NameKey = "picme_display_name";

    public string? Token { get; private set; }
    public string? UserId { get; private set; }
    public string? DisplayName { get; private set; }

    public bool IsLoggedIn => !string.IsNullOrEmpty(Token);

    public async Task LoadAsync()
    {
        try
        {
            Token = await SecureStorage.Default.GetAsync(TokenKey);
            UserId = await SecureStorage.Default.GetAsync(UserIdKey);
            DisplayName = await SecureStorage.Default.GetAsync(NameKey);
        }
        catch
        {
            // SecureStorage kann auf manchen Geräten fehlschlagen – dann gilt: nicht eingeloggt.
            Token = UserId = DisplayName = null;
        }
    }

    public async Task SetAsync(string token, string userId, string displayName)
    {
        Token = token;
        UserId = userId;
        DisplayName = displayName;
        try
        {
            await SecureStorage.Default.SetAsync(TokenKey, token);
            await SecureStorage.Default.SetAsync(UserIdKey, userId);
            await SecureStorage.Default.SetAsync(NameKey, displayName);
        }
        catch
        {
            // Im Fehlerfall bleibt der Zustand nur im Speicher – Login gilt für diese Sitzung.
        }
    }

    public void Clear()
    {
        Token = UserId = DisplayName = null;
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(UserIdKey);
        SecureStorage.Default.Remove(NameKey);
    }
}
