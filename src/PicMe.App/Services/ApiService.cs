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

    // ---------- Moments ----------

    public async Task<List<MomentDto>> GetMomentsAsync()
    {
        ApplyAuth();
        return await ReadAsync<List<MomentDto>>(await _http.GetAsync("/api/moments/"));
    }

    public async Task<MomentDto> GetMomentAsync(string id)
    {
        ApplyAuth();
        return await ReadAsync<MomentDto>(await _http.GetAsync($"/api/moments/{id}"));
    }

    public Task<MomentDto> StartMomentAsync(string photoPath, string? caption)
        => UploadAsync("/api/moments/", photoPath, caption);

    public Task<MomentDto> CompleteMomentAsync(string id, string photoPath, string? caption)
        => UploadAsync($"/api/moments/{id}/complete", photoPath, caption);

    private async Task<MomentDto> UploadAsync(string url, string photoPath, string? caption)
    {
        ApplyAuth();

        using var content = new MultipartFormDataContent();
        await using var stream = File.OpenRead(photoPath);
        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        content.Add(fileContent, "photo", Path.GetFileName(photoPath));
        content.Add(new StringContent(caption ?? string.Empty), "caption");

        var resp = await _http.PostAsync(url, content);
        return await ReadAsync<MomentDto>(resp);
    }

    // ---------- Helper ----------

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
