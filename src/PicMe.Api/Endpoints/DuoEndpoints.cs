using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class DuoEndpoints
{
    public static void MapDuoEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api").WithTags("Duo").RequireAuthorization();

        // Profil + Partner-Status
        group.MapGet("/me", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var me = await db.Users.FindAsync(uid);
            if (me is null)
                return Results.Unauthorized();

            var duo = await db.FindDuoAsync(uid);
            string? partnerId = null, partnerName = null, duoId = null;

            if (duo is not null)
            {
                var pid = duo.User1Id == uid ? duo.User2Id : duo.User1Id;
                var partner = await db.Users.FindAsync(pid);
                partnerId = pid.ToString();
                partnerName = partner?.DisplayName;
                duoId = duo.Id.ToString();
            }

            return Results.Ok(new MeResponse(
                me.Id.ToString(), me.DisplayName, me.Email,
                duo is not null, partnerId, partnerName, duoId));
        });

        // Aktuelles Duo abrufen
        group.MapGet("/duo", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null)
                return Results.NotFound(new ApiError("Du hast noch keine:n Partner:in."));

            var pid = duo.User1Id == uid ? duo.User2Id : duo.User1Id;
            var partner = await db.Users.FindAsync(pid);

            return Results.Ok(new DuoResponse(
                duo.Id.ToString(), pid.ToString(), partner?.DisplayName ?? "?", duo.CreatedAt));
        });

        // Einladungscode erzeugen (oder bestehenden aktiven zurückgeben)
        group.MapPost("/invites", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();

            if (await db.FindDuoAsync(uid) is not null)
                return Results.BadRequest(new ApiError("Du hast bereits eine:n Partner:in."));

            var now = DateTime.UtcNow;
            var existing = await db.Invites.FirstOrDefaultAsync(
                i => i.InviterId == uid && i.AcceptedById == null && i.ExpiresAt > now);

            if (existing is not null)
                return Results.Ok(new InviteResponse(existing.Code, existing.ExpiresAt));

            var invite = new Invite
            {
                Code = await db.GenerateUniqueInviteCodeAsync(),
                InviterId = uid,
                ExpiresAt = now.AddDays(7)
            };
            db.Invites.Add(invite);
            await db.SaveChangesAsync();

            return Results.Ok(new InviteResponse(invite.Code, invite.ExpiresAt));
        });

        // Einladung einlösen -> Duo entsteht
        group.MapPost("/invites/accept", async (AcceptInviteRequest req, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();

            if (await db.FindDuoAsync(uid) is not null)
                return Results.BadRequest(new ApiError("Du hast bereits eine:n Partner:in."));

            var code = (req.Code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
                return Results.BadRequest(new ApiError("Bitte gib einen Code ein."));

            var invite = await db.Invites.FirstOrDefaultAsync(i => i.Code == code);
            if (invite is null || invite.AcceptedById is not null || invite.ExpiresAt < DateTime.UtcNow)
                return Results.BadRequest(new ApiError("Der Code ist ungültig oder abgelaufen."));

            if (invite.InviterId == uid)
                return Results.BadRequest(new ApiError("Du kannst deinen eigenen Code nicht einlösen."));

            if (await db.FindDuoAsync(invite.InviterId) is not null)
                return Results.BadRequest(new ApiError("Diese Person hat bereits eine:n Partner:in."));

            invite.AcceptedById = uid;
            invite.AcceptedAt = DateTime.UtcNow;

            var duo = new Duo { User1Id = invite.InviterId, User2Id = uid };
            db.Duos.Add(duo);
            await db.SaveChangesAsync();

            var inviter = await db.Users.FindAsync(invite.InviterId);
            return Results.Ok(new DuoResponse(
                duo.Id.ToString(), invite.InviterId.ToString(), inviter?.DisplayName ?? "?", duo.CreatedAt));
        });
    }
}
