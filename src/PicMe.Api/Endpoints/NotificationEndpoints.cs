using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notifications").RequireAuthorization();

        // Alle Benachrichtigungen der anfragenden Person (neueste zuerst).
        group.MapGet("/", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var items = await db.Notifications
                .Where(n => n.UserId == uid)
                .OrderByDescending(n => n.CreatedAt)
                .Take(100)
                .ToListAsync();

            return Results.Ok(items.Select(EndpointHelpers.ToDto).ToList());
        });

        // Anzahl ungelesener Benachrichtigungen (für das Glocken-Badge).
        group.MapGet("/unread-count", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var count = await db.Notifications.CountAsync(n => n.UserId == uid && !n.IsRead);
            return Results.Ok(new UnreadCountResponse(count));
        });

        // Einzelne als gelesen markieren.
        group.MapPost("/{id}/read", async (string id, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            if (!Guid.TryParse(id, out var nid))
                return Results.NotFound(new ApiError("Benachrichtigung nicht gefunden."));

            var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == nid && x.UserId == uid);
            if (n is null)
                return Results.NotFound(new ApiError("Benachrichtigung nicht gefunden."));

            n.IsRead = true;
            await db.SaveChangesAsync();
            return Results.Ok(EndpointHelpers.ToDto(n));
        });

        // Alle als gelesen markieren.
        group.MapPost("/read-all", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var unread = await db.Notifications.Where(n => n.UserId == uid && !n.IsRead).ToListAsync();
            foreach (var n in unread)
                n.IsRead = true;
            await db.SaveChangesAsync();
            return Results.Ok(new UnreadCountResponse(0));
        });
    }
}
