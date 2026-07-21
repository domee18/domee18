using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class DeviceEndpoints
{
    public static void MapDeviceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/devices").WithTags("Devices").RequireAuthorization();

        // Gerät für Push registrieren (Upsert je Token).
        group.MapPost("/", async (RegisterDeviceRequest req, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var platform = (req.Platform ?? string.Empty).Trim().ToLowerInvariant();

            if (platform is not ("ios" or "android"))
                return Results.BadRequest(new ApiError("Platform muss \"ios\" oder \"android\" sein."));
            if (string.IsNullOrWhiteSpace(req.Token))
                return Results.BadRequest(new ApiError("Kein Token übermittelt."));

            var existing = await db.DeviceTokens.FirstOrDefaultAsync(t => t.Token == req.Token);
            if (existing is null)
            {
                db.DeviceTokens.Add(new DeviceToken { UserId = uid, Platform = platform, Token = req.Token });
            }
            else
            {
                existing.UserId = uid;
                existing.Platform = platform;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
            return Results.Ok();
        });

        // Gerät abmelden (z. B. beim Logout).
        group.MapDelete("/{token}", async (string token, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var existing = await db.DeviceTokens.FirstOrDefaultAsync(t => t.Token == token && t.UserId == uid);
            if (existing is not null)
            {
                db.DeviceTokens.Remove(existing);
                await db.SaveChangesAsync();
            }
            return Results.Ok();
        });
    }
}
