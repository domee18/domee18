namespace PicMe.Shared;

/// <summary>Status eines Posts ("existiert nur zu zweit").</summary>
public enum PostStatus
{
    /// <summary>A hat seine Hälfte versiegelt. Wartet darauf, dass B blind ergänzt.</summary>
    AwaitingPartner = 0,

    /// <summary>Beide Hälften versiegelt – das Ganze ist beiden gleichzeitig enthüllt.</summary>
    Revealed = 1
}

// ---------- Auth ----------

public record RegisterRequest(string DisplayName, string Email, string Password);

public record LoginRequest(string Email, string Password);

public record AuthResponse(string Token, string UserId, string DisplayName);

/// <summary>Profil des angemeldeten Nutzers inkl. Partner-Status.</summary>
public record MeResponse(
    string UserId,
    string DisplayName,
    string Email,
    bool HasPartner,
    string? PartnerId,
    string? PartnerName,
    string? DuoId);

// ---------- Pairing / Duo ----------

public record InviteResponse(string Code, DateTime ExpiresAt);

public record AcceptInviteRequest(string Code);

public record DuoResponse(string DuoId, string PartnerId, string PartnerName, DateTime Since);

// ---------- Posts ----------

/// <summary>
/// Ein Post aus zwei blind erstellten Hälften. Die Felder sind IMMER relativ zur
/// anfragenden Person aufgebaut ("Meine" vs. "Partner"). Die Partner-Hälfte ist
/// vor dem Reveal serverseitig null – erzwungen an genau einer Stelle
/// (<c>EndpointHelpers.ToDto</c>). Es gibt kein Vorladen.
/// </summary>
public record PostDto(
    string Id,
    PostStatus Status,
    string Prompt,
    string InitiatorId,
    string InitiatorName,
    string PartnerName,

    /// <summary>True, wenn die anfragende Person den Post gestartet hat.</summary>
    bool IsMine,

    /// <summary>True, wenn gerade ICH meine (blinde) Hälfte noch versiegeln muss.</summary>
    bool IsWaitingForMe,

    /// <summary>Meine eigene Hälfte – für mich immer sichtbar (sofern vorhanden).</summary>
    string? MyPhotoUrl,
    string? MyCaption,

    /// <summary>Die Partner-Hälfte – NUR gesetzt, wenn <see cref="Status"/> == Revealed.</summary>
    string? PartnerPhotoUrl,
    string? PartnerCaption,

    DateTime CreatedAt,
    DateTime? RevealedAt);

// ---------- Notifications ----------

public enum NotificationType
{
    /// <summary>Für B: A hat eine Hälfte versiegelt und wartet auf die blinde Ergänzung.</summary>
    PartnerWaiting = 0,

    /// <summary>Für A: B hat ergänzt – der Post ist jetzt enthüllt.</summary>
    Revealed = 1
}

public record NotificationDto(
    string Id,
    NotificationType Type,
    string PostId,
    string Message,
    DateTime CreatedAt,
    bool IsRead);

public record UnreadCountResponse(int Count);

// ---------- Geräte / Push ----------

/// <summary>Registriert ein Gerät für Push. Platform: "ios" oder "android".</summary>
public record RegisterDeviceRequest(string Platform, string Token);

/// <summary>Einheitliches Fehlerformat der API.</summary>
public record ApiError(string Message);
