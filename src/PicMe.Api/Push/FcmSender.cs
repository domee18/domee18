using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PicMe.Api.Push;

/// <summary>
/// Sendet Push über FCM HTTP v1 – vom eigenen Server, ohne Firebase-SDK.
/// Holt sich per Service-Account (JWT RS256 → OAuth2) ein Access-Token und ruft
/// damit den FCM-Endpunkt auf.
/// </summary>
public class FcmSender
{
    private readonly HttpClient _http = new();
    private readonly string _clientEmail;
    private readonly string _privateKeyPem;
    private readonly string _tokenUri;
    private readonly string _projectId;

    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _accessToken;
    private DateTime _accessTokenExpiryUtc;

    public FcmSender(FcmOptions options)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(options.ServiceAccountPath));
        var root = doc.RootElement;
        _clientEmail = root.GetProperty("client_email").GetString()!;
        _privateKeyPem = root.GetProperty("private_key").GetString()!;
        _projectId = root.GetProperty("project_id").GetString()!;
        _tokenUri = root.TryGetProperty("token_uri", out var uri)
            ? uri.GetString()!
            : "https://oauth2.googleapis.com/token";
    }

    public async Task SendAsync(string deviceToken, string title, string body, string postId)
    {
        var accessToken = await GetAccessTokenAsync();

        var payload = new
        {
            message = new
            {
                token = deviceToken,
                notification = new { title, body },
                data = new { postId }
            }
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {accessToken}");

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (_accessToken is not null && DateTime.UtcNow < _accessTokenExpiryUtc.AddMinutes(-1))
                return _accessToken;

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var header = new { alg = "RS256", typ = "JWT" };
            var claims = new
            {
                iss = _clientEmail,
                scope = "https://www.googleapis.com/auth/firebase.messaging",
                aud = _tokenUri,
                iat = now,
                exp = now + 3600
            };

            var signingInput =
                $"{Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(header)))}." +
                $"{Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(claims)))}";

            using var rsa = RSA.Create();
            rsa.ImportFromPem(_privateKeyPem);
            var signature = rsa.SignData(
                Encoding.UTF8.GetBytes(signingInput),
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            var assertion = $"{signingInput}.{Base64Url(signature)}";

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = assertion
            });

            using var response = await _http.PostAsync(_tokenUri, form);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();
            var expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();
            _accessTokenExpiryUtc = DateTime.UtcNow.AddSeconds(expiresIn);
            return _accessToken!;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
