using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

internal static class EndpointHelpers
{
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // ohne 0/O/1/I/L

    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(raw!);
    }

    public static async Task<Duo?> FindDuoAsync(this AppDbContext db, Guid userId)
        => await db.Duos.FirstOrDefaultAsync(d => d.User1Id == userId || d.User2Id == userId);

    public static async Task<string> GenerateUniqueInviteCodeAsync(this AppDbContext db)
    {
        while (true)
        {
            var code = GenerateCode(6);
            if (!await db.Invites.AnyAsync(i => i.Code == code))
                return code;
        }
    }

    private static string GenerateCode(int length)
    {
        var chars = new char[length];
        for (int i = 0; i < length; i++)
            chars[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        return new string(chars);
    }

    public static async Task<string> SavePhotoAsync(IFormFile file, IWebHostEnvironment env, CancellationToken ct)
    {
        var uploads = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".jpg";

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploads, fileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream, ct);
        return fileName;
    }

    public static string? PhotoUrl(HttpRequest request, string? fileName)
        => string.IsNullOrEmpty(fileName)
            ? null
            : $"{request.Scheme}://{request.Host}/uploads/{fileName}";

    public static async Task<Dictionary<Guid, string>> LoadDuoNamesAsync(this AppDbContext db, Duo duo)
    {
        var ids = new[] { duo.User1Id, duo.User2Id };
        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }

    /// <summary>Erzeugt eine Benachrichtigung für genau eine Empfänger:in (nicht gespeichert).</summary>
    public static void AddNotification(this AppDbContext db, Guid recipientId, NotificationType type, Guid postId, string message)
    {
        db.Notifications.Add(new Notification
        {
            UserId = recipientId,
            Type = type,
            PostId = postId,
            Message = message
        });
    }

    public static NotificationDto ToDto(Notification n)
        => new(n.Id.ToString(), n.Type, n.PostId.ToString(), n.Message, n.CreatedAt, n.IsRead);

    /// <summary>
    /// ZENTRALE ENFORCEMENT-STELLE der Kernregel: Die Partner-Hälfte (Foto + Text)
    /// wird ausschließlich dann ausgeliefert, wenn <paramref name="post"/> den Status
    /// <see cref="PostStatus.Revealed"/> hat. Jede API-Antwort, die einen Post enthält,
    /// MUSS durch diese Methode laufen. So kann Bs Hälfte niemals vor dem Reveal an A
    /// (und Bs Sicht auf As Hälfte niemals vor dem Reveal) gelangen.
    /// </summary>
    public static PostDto ToDto(Post post, HttpRequest request, IReadOnlyDictionary<Guid, string> names, Guid me)
    {
        var amInitiator = post.InitiatorId == me;
        var revealed = post.Status == PostStatus.Revealed;

        // Meine eigene Hälfte darf ich immer sehen.
        var myPhoto = amInitiator ? post.InitiatorPhotoPath : post.PartnerPhotoPath;
        var myCaption = amInitiator ? post.InitiatorCaption : post.PartnerCaption;

        // Die Partner-Hälfte NUR nach dem Reveal.
        var partnerPhoto = amInitiator ? post.PartnerPhotoPath : post.InitiatorPhotoPath;
        var partnerCaption = amInitiator ? post.PartnerCaption : post.InitiatorCaption;

        var partnerId = amInitiator ? post.PartnerId : post.InitiatorId;
        var partnerName = partnerId is { } pid ? names.GetValueOrDefault(pid, "?") : "?";

        return new PostDto(
            post.Id.ToString(),
            post.Status,
            post.Prompt,
            post.InitiatorId.ToString(),
            names.GetValueOrDefault(post.InitiatorId, "?"),
            partnerName,
            amInitiator,
            !amInitiator && post.Status == PostStatus.AwaitingPartner,
            PhotoUrl(request, myPhoto),
            myCaption,
            revealed ? PhotoUrl(request, partnerPhoto) : null,
            revealed ? partnerCaption : null,
            post.CreatedAt,
            post.RevealedAt);
    }
}
