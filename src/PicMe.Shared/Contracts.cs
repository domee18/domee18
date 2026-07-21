namespace PicMe.Shared;

/// <summary>Status eines geteilten Moments ("geht nur zu zweit").</summary>
public enum MomentStatus
{
    /// <summary>Erste Hälfte da, wartet auf die zweite Hälfte der Partner:in.</summary>
    Pending = 0,

    /// <summary>Beide Hälften vorhanden – der Moment ist vollständig ("uns").</summary>
    Completed = 1,

    /// <summary>Zeitfenster abgelaufen, ohne dass die zweite Hälfte ergänzt wurde.</summary>
    Expired = 2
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

// ---------- Moments ----------

/// <summary>Ein geteilter Split-Screen-Moment aus zwei Hälften.</summary>
public record MomentDto(
    string Id,
    MomentStatus Status,
    string InitiatorId,
    string InitiatorName,
    string? InitiatorPhotoUrl,
    string? InitiatorCaption,
    DateTime CreatedAt,
    DateTime DeadlineAt,
    string? CompleterId,
    string? CompleterName,
    string? CompleterPhotoUrl,
    string? CompleterCaption,
    DateTime? CompletedAt,
    /// <summary>True, wenn gerade ICH die zweite Hälfte ergänzen darf.</summary>
    bool IsWaitingForMe);

/// <summary>Einheitliches Fehlerformat der API.</summary>
public record ApiError(string Message);
