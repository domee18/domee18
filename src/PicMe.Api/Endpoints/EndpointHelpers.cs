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

    /// <summary>Markiert überfällige, noch offene Momente eines Duos als abgelaufen.</summary>
    public static async Task ExpireStaleMomentsAsync(this AppDbContext db, Guid duoId)
    {
        var now = DateTime.UtcNow;
        var stale = await db.Moments
            .Where(m => m.DuoId == duoId && m.Status == MomentStatus.Pending && m.DeadlineAt < now)
            .ToListAsync();

        if (stale.Count == 0)
            return;

        foreach (var moment in stale)
            moment.Status = MomentStatus.Expired;

        await db.SaveChangesAsync();
    }

    public static MomentDto ToDto(Moment m, HttpRequest request, IReadOnlyDictionary<Guid, string> names, Guid me)
        => new(
            m.Id.ToString(),
            m.Status,
            m.InitiatorId.ToString(),
            names.GetValueOrDefault(m.InitiatorId, "?"),
            PhotoUrl(request, m.InitiatorPhotoPath),
            m.InitiatorCaption,
            m.CreatedAt,
            m.DeadlineAt,
            m.CompleterId?.ToString(),
            m.CompleterId is { } cid ? names.GetValueOrDefault(cid, "?") : null,
            PhotoUrl(request, m.CompleterPhotoPath),
            m.CompleterCaption,
            m.CompletedAt,
            m.Status == MomentStatus.Pending && m.InitiatorId != me);

    public static async Task<Dictionary<Guid, string>> LoadDuoNamesAsync(this AppDbContext db, Duo duo)
    {
        var ids = new[] { duo.User1Id, duo.User2Id };
        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }
}
