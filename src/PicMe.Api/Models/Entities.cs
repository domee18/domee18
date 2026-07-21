using PicMe.Shared;

namespace PicMe.Api.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Verbindet genau zwei Nutzer dauerhaft zu einem Paar.</summary>
public class Duo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid User1Id { get; set; }
    public Guid User2Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Einladung, mit der eine zweite Person ein Duo betritt.</summary>
public class Invite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public Guid InviterId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public Guid? AcceptedById { get; set; }
    public DateTime? AcceptedAt { get; set; }
}

/// <summary>
/// Ein Post aus zwei blind erstellten Hälften.
/// A (Initiator) versiegelt beim Erstellen; B (Partner) ergänzt blind.
/// Sobald B versiegelt, wechselt der Status auf <see cref="PostStatus.Revealed"/>.
/// </summary>
public class Post
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DuoId { get; set; }

    public string Prompt { get; set; } = string.Empty;

    // Hälfte A (Initiator) – wird beim Erstellen versiegelt.
    public Guid InitiatorId { get; set; }
    public string? InitiatorPhotoPath { get; set; }
    public string? InitiatorCaption { get; set; }

    // Hälfte B (Partner) – wird blind ergänzt.
    public Guid? PartnerId { get; set; }
    public string? PartnerPhotoPath { get; set; }
    public string? PartnerCaption { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RevealedAt { get; set; }

    public PostStatus Status { get; set; } = PostStatus.AwaitingPartner;
}

/// <summary>Ein für Push registriertes Gerät (APNs- oder FCM-Token) einer Person.</summary>
public class DeviceToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Platform { get; set; } = string.Empty; // "ios" | "android"
    public string Token { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Eine an genau eine Person gerichtete Benachrichtigung.</summary>
public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }          // Empfänger:in
    public NotificationType Type { get; set; }
    public Guid PostId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
