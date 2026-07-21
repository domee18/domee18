using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PicMe.Config;
using PicMe.Shared;

namespace PicMe.Services;

/// <summary>Fehler mit einer für die UI geeigneten Meldung.</summary>
public class ApiException : Exception
{
    public ApiException(string message) : base(message) { }
}

/// <summary>Typisierter Zugriff auf das PicMe-Backend.</summary>
public class ApiService
{
    private readonly HttpClient _http;
    private readonly AuthState _auth;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    public ApiService(HttpClient http, AuthState auth)
    {
        _http = http;
        _auth = auth;
        if (_http.BaseAddress is null)
            _http.BaseAddress = new Uri(ApiConfig.BaseUrl);
    }

    private void ApplyAuth()
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(_auth.Token)
            ? null
            : new AuthenticationHeaderValue("Bearer", _auth.Token);
    }

    // ---------- Auth ----------

    public async Task<AuthResponse> RegisterAsync(string displayName, string email, string password)
    {
        var resp = await _http.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(displayName, email, password), _json);
        var auth = await ReadAsync<AuthResponse>(resp);
        await _auth.SetAsync(auth.Token, auth.UserId, auth.DisplayName);
        return auth;
    }

    public async Task<AuthResponse> LoginAsync(string email, string password)
    {
        var resp = await _http.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, password), _json);
        var auth = await ReadAsync<AuthResponse>(resp);
        await _auth.SetAsync(auth.Token, auth.UserId, auth.DisplayName);
        return auth;
    }

    // ---------- Profil / Pairing ----------

    public async Task<MeResponse> GetMeAsync()
    {
        ApplyAuth();
        return await ReadAsync<MeResponse>(await _http.GetAsync("/api/me"));
    }

    public async Task<InviteResponse> CreateInviteAsync()
    {
        ApplyAuth();
        return await ReadAsync<InviteResponse>(await _http.PostAsync("/api/invites", null));
    }

    public async Task<DuoResponse> AcceptInviteAsync(string code)
    {
        ApplyAuth();
        var resp = await _http.PostAsJsonAsync("/api/invites/accept", new AcceptInviteRequest(code), _json);
        return await ReadAsync<DuoResponse>(resp);
    }

    // ---------- Prompts ----------

    public async Task<List<string>> GetPromptsAsync()
    {
        ApplyAuth();
        return await ReadAsync<List<string>>(await _http.GetAsync("/api/prompts"));
    }

    // ---------- Posts ----------

    public async Task<List<PostDto>> GetPostsAsync()
    {
        ApplyAuth();
        return await ReadAsync<List<PostDto>>(await _http.GetAsync("/api/posts/"));
    }

    public async Task<PostDto> GetPostAsync(string id)
    {
        ApplyAuth();
        return await ReadAsync<PostDto>(await _http.GetAsync($"/api/posts/{id}"));
    }

    /// <summary>A startet einen Post zu einem Prompt und versiegelt seine Hälfte.</summary>
    public Task<PostDto> StartPostAsync(string prompt, string photoPath, string? caption)
        => UploadAsync("/api/posts/", photoPath, caption, prompt);

    /// <summary>B ergänzt seine Hälfte blind und versiegelt (löst den Reveal aus).</summary>
    public Task<PostDto> CompletePostAsync(string id, string photoPath, string? caption)
        => UploadAsync($"/api/posts/{id}/complete", photoPath, caption, prompt: null);

    private async Task<PostDto> UploadAsync(string url, string photoPath, string? caption, string? prompt)
    {
        ApplyAuth();

        using var content = new MultipartFormDataContent();
        await using var stream = File.OpenRead(photoPath);
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "photo", Path.GetFileName(photoPath));
        content.Add(new StringContent(caption ?? string.Empty), "caption");
        if (prompt is not null)
            content.Add(new StringContent(prompt), "prompt");

        var resp = await _http.PostAsync(url, content);
        return await ReadAsync<PostDto>(resp);
    }

    // ---------- Geräte / Push ----------

    /// <summary>
    /// Registriert das FCM-/APNs-Token dieses Geräts fürs serverseitige Push.
    /// Aufzurufen nach dem Login, sobald das native Token vorliegt (siehe PICME.md).
    /// </summary>
    public async Task RegisterDeviceAsync(string platform, string token)
    {
        ApplyAuth();
        var resp = await _http.PostAsJsonAsync("/api/devices", new RegisterDeviceRequest(platform, token), _json);
        await EnsureSuccessAsync(resp);
    }

    public async Task UnregisterDeviceAsync(string token)
    {
        ApplyAuth();
        var resp = await _http.DeleteAsync($"/api/devices/{token}");
        await EnsureSuccessAsync(resp);
    }

    // ---------- Notifications ----------

    public async Task<List<NotificationDto>> GetNotificationsAsync()
    {
        ApplyAuth();
        return await ReadAsync<List<NotificationDto>>(await _http.GetAsync("/api/notifications/"));
    }

    public async Task<int> GetUnreadCountAsync()
    {
        ApplyAuth();
        var result = await ReadAsync<UnreadCountResponse>(await _http.GetAsync("/api/notifications/unread-count"));
        return result.Count;
    }

    public async Task MarkNotificationReadAsync(string id)
    {
        ApplyAuth();
        var resp = await _http.PostAsync($"/api/notifications/{id}/read", null);
        await EnsureSuccessAsync(resp);
    }

    public async Task MarkAllNotificationsReadAsync()
    {
        ApplyAuth();
        var resp = await _http.PostAsync("/api/notifications/read-all", null);
        await EnsureSuccessAsync(resp);
    }

    // ---------- Helper ----------

    private async Task EnsureSuccessAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode)
            return;
        var body = await resp.Content.ReadAsStringAsync();
        throw new ApiException(ExtractMessage(body) ?? $"Serverfehler ({(int)resp.StatusCode}).");
    }

    private async Task<T> ReadAsync<T>(HttpResponseMessage resp)
    {
        var body = await resp.Content.ReadAsStringAsync();

        if (!resp.IsSuccessStatusCode)
            throw new ApiException(ExtractMessage(body) ?? $"Serverfehler ({(int)resp.StatusCode}).");

        var value = JsonSerializer.Deserialize<T>(body, _json);
        if (value is null)
            throw new ApiException("Leere Antwort vom Server.");
        return value;
    }

    private string? ExtractMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;
        try
        {
            var error = JsonSerializer.Deserialize<ApiError>(body, _json);
            return string.IsNullOrWhiteSpace(error?.Message) ? null : error!.Message;
        }
        catch
        {
            return null;
        }
    }
}
