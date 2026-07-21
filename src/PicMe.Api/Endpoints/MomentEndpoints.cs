using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class MomentEndpoints
{
    public static void MapMomentEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/moments").WithTags("Moments").RequireAuthorization();

        // Feed: alle Momente des Duos (neueste zuerst)
        group.MapGet("/", async (ClaimsPrincipal principal, HttpRequest request, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null)
                return Results.BadRequest(new ApiError("Du brauchst zuerst eine:n Partner:in."));

            await db.ExpireStaleMomentsAsync(duo.Id);

            var moments = await db.Moments
                .Where(m => m.DuoId == duo.Id)
                .OrderByDescending(m => m.CreatedAt)
                .ToListAsync();

            var names = await db.LoadDuoNamesAsync(duo);
            var dtos = moments.Select(m => EndpointHelpers.ToDto(m, request, names, uid)).ToList();
            return Results.Ok(dtos);
        });

        // Einzelnen Moment abrufen
        group.MapGet("/{id}", async (string id, ClaimsPrincipal principal, HttpRequest request, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null || !Guid.TryParse(id, out var momentId))
                return Results.NotFound(new ApiError("Moment nicht gefunden."));

            await db.ExpireStaleMomentsAsync(duo.Id);

            var moment = await db.Moments.FirstOrDefaultAsync(m => m.Id == momentId && m.DuoId == duo.Id);
            if (moment is null)
                return Results.NotFound(new ApiError("Moment nicht gefunden."));

            var names = await db.LoadDuoNamesAsync(duo);
            return Results.Ok(EndpointHelpers.ToDto(moment, request, names, uid));
        });

        // Ersten Halbmoment starten (multipart: photo, caption)
        group.MapPost("/", async (ClaimsPrincipal principal, HttpRequest request, AppDbContext db,
            IWebHostEnvironment env, IConfiguration config, CancellationToken ct) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null)
                return Results.BadRequest(new ApiError("Du brauchst zuerst eine:n Partner:in."));

            if (!request.HasFormContentType)
                return Results.BadRequest(new ApiError("Es wird multipart/form-data erwartet."));

            var form = await request.ReadFormAsync(ct);
            var file = form.Files["photo"];
            if (file is null || file.Length == 0)
                return Results.BadRequest(new ApiError("Bitte ein Foto anhängen."));

            await db.ExpireStaleMomentsAsync(duo.Id);
            if (await db.Moments.AnyAsync(m => m.DuoId == duo.Id && m.Status == MomentStatus.Pending, ct))
                return Results.BadRequest(new ApiError("Es läuft bereits ein offener Moment. Erst muss die zweite Hälfte kommen."));

            var fileName = await EndpointHelpers.SavePhotoAsync(file, env, ct);
            var windowHours = config.GetValue("Moments:WindowHours", 24);

            var moment = new Moment
            {
                DuoId = duo.Id,
                InitiatorId = uid,
                InitiatorPhotoPath = fileName,
                InitiatorCaption = form["caption"].ToString(),
                DeadlineAt = DateTime.UtcNow.AddHours(windowHours)
            };
            db.Moments.Add(moment);
            await db.SaveChangesAsync(ct);

            var names = await db.LoadDuoNamesAsync(duo);
            return Results.Ok(EndpointHelpers.ToDto(moment, request, names, uid));
        });

        // Zweite Hälfte ergänzen (multipart: photo, caption)
        group.MapPost("/{id}/complete", async (string id, ClaimsPrincipal principal, HttpRequest request,
            AppDbContext db, IWebHostEnvironment env, CancellationToken ct) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null || !Guid.TryParse(id, out var momentId))
                return Results.NotFound(new ApiError("Moment nicht gefunden."));

            var moment = await db.Moments.FirstOrDefaultAsync(m => m.Id == momentId && m.DuoId == duo.Id, ct);
            if (moment is null)
                return Results.NotFound(new ApiError("Moment nicht gefunden."));

            if (moment.Status != MomentStatus.Pending)
                return Results.BadRequest(new ApiError("Dieser Moment ist nicht mehr offen."));

            if (DateTime.UtcNow > moment.DeadlineAt)
            {
                moment.Status = MomentStatus.Expired;
                await db.SaveChangesAsync(ct);
                return Results.BadRequest(new ApiError("Das Zeitfenster ist leider abgelaufen."));
            }

            if (moment.InitiatorId == uid)
                return Results.BadRequest(new ApiError("Du hast diesen Moment gestartet – die zweite Hälfte kommt von deiner Partner:in."));

            if (!request.HasFormContentType)
                return Results.BadRequest(new ApiError("Es wird multipart/form-data erwartet."));

            var form = await request.ReadFormAsync(ct);
            var file = form.Files["photo"];
            if (file is null || file.Length == 0)
                return Results.BadRequest(new ApiError("Bitte ein Foto anhängen."));

            moment.CompleterId = uid;
            moment.CompleterPhotoPath = await EndpointHelpers.SavePhotoAsync(file, env, ct);
            moment.CompleterCaption = form["caption"].ToString();
            moment.CompletedAt = DateTime.UtcNow;
            moment.Status = MomentStatus.Completed;
            await db.SaveChangesAsync(ct);

            var names = await db.LoadDuoNamesAsync(duo);
            return Results.Ok(EndpointHelpers.ToDto(moment, request, names, uid));
        });
    }
}
