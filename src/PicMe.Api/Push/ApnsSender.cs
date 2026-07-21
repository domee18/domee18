using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PicMe.Api.Push;

/// <summary>
/// Sendet Push direkt an APNs (HTTP/2) – ohne Firebase.
/// Authentifizierung per JWT (ES256), signiert mit dem .p8-Auth-Key.
/// </summary>
public class ApnsSender
{
    private readonly HttpClient _http = new();
    private readonly string _keyId;
    private readonly string _teamId;
    private readonly string _bundleId;
    private readonly string _privateKeyPem;
    private readonly string _host;

    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _jwt;
    private DateTime _jwtIssuedUtc;

    public ApnsSender(ApnsOptions options)
    {
        _privateKeyPem = File.ReadAllText(options.KeyPath);
        _keyId = options.KeyId;
        _teamId = options.TeamId;
        _bundleId = options.BundleId;
        _host = options.UseSandbox
            ? "https://api.sandbox.push.apple.com"
            : "https://api.push.apple.com";
    }

    public async Task SendAsync(string deviceToken, string title, string body, string postId)
    {
        var jwt = await GetJwtAsync();

        var payload = new
        {
            aps = new { alert = new { title, body }, sound = "default" },
            postId
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_host}/3/device/{deviceToken}")
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("authorization", $"bearer {jwt}");
        request.Headers.TryAddWithoutValidation("apns-topic", _bundleId);
        request.Headers.TryAddWithoutValidation("apns-push-type", "alert");
        request.Headers.TryAddWithoutValidation("apns-priority", "10");

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    private async Task<string> GetJwtAsync()
    {
        await _lock.WaitAsync();
        try
        {
            // APNs-Token ist ~1 h gültig; wir erneuern nach 50 Minuten.
            if (_jwt is not null && DateTime.UtcNow - _jwtIssuedUtc < TimeSpan.FromMinutes(50))
                return _jwt;

            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var header = new { alg = "ES256", kid = _keyId };
            var claims = new { iss = _teamId, iat = now };

            var signingInput =
                $"{Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(header)))}." +
                $"{Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(claims)))}";

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(_privateKeyPem);
            var signature = ecdsa.SignData(
                Encoding.UTF8.GetBytes(signingInput),
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363);

            _jwt = $"{signingInput}.{Base64Url(signature)}";
            _jwtIssuedUtc = DateTime.UtcNow;
            return _jwt;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
