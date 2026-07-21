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

/// <summary>Ein geteilter Moment aus zwei Hälften.</summary>
public class Moment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DuoId { get; set; }

    public Guid InitiatorId { get; set; }
    public string? InitiatorPhotoPath { get; set; }
    public string? InitiatorCaption { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime DeadlineAt { get; set; }

    public Guid? CompleterId { get; set; }
    public string? CompleterPhotoPath { get; set; }
    public string? CompleterCaption { get; set; }
    public DateTime? CompletedAt { get; set; }

    public MomentStatus Status { get; set; } = MomentStatus.Pending;
}
