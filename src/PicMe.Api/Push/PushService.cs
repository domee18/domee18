using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PicMe.Api.Data;

namespace PicMe.Api.Push;

/// <summary>
/// Orchestriert den Versand: lädt die Geräte-Tokens der Empfänger:in und schickt
/// je nach Plattform über APNs oder FCM. Ist nur aktiv, wenn per Konfiguration
/// eingeschaltet UND die jeweiligen Schlüssel vorhanden sind – sonst No-Op.
/// </summary>
public class PushService
{
    private readonly ApnsSender? _apns;
    private readonly FcmSender? _fcm;
    private readonly ILogger<PushService> _logger;

    public PushService(IOptions<PushOptions> options, ILogger<PushService> logger)
    {
        _logger = logger;
        var opt = options.Value;

        if (opt.Enabled && opt.Apns.Enabled && File.Exists(opt.Apns.KeyPath))
        {
            try { _apns = new ApnsSender(opt.Apns); }
            catch (Exception ex) { _logger.LogError(ex, "APNs konnte nicht initialisiert werden."); }
        }

        if (opt.Enabled && opt.Fcm.Enabled && File.Exists(opt.Fcm.ServiceAccountPath))
        {
            try { _fcm = new FcmSender(opt.Fcm); }
            catch (Exception ex) { _logger.LogError(ex, "FCM konnte nicht initialisiert werden."); }
        }

        _logger.LogInformation("Push aktiv: APNs={Apns}, FCM={Fcm}", _apns is not null, _fcm is not null);
    }

    public bool IsEnabled => _apns is not null || _fcm is not null;

    /// <summary>Best-effort-Versand an alle Geräte der Person. Fehler brechen nie die API-Anfrage.</summary>
    public async Task SendAsync(AppDbContext db, Guid userId, string title, string body, Guid postId)
    {
        if (!IsEnabled)
            return;

        var tokens = await db.DeviceTokens.Where(t => t.UserId == userId).ToListAsync();
        foreach (var token in tokens)
        {
            try
            {
                if (token.Platform == "ios" && _apns is not null)
                    await _apns.SendAsync(token.Token, title, body, postId.ToString());
                else if (token.Platform == "android" && _fcm is not null)
                    await _fcm.SendAsync(token.Token, title, body, postId.ToString());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Push an {Platform}-Gerät fehlgeschlagen.", token.Platform);
            }
        }
    }
}
