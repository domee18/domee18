using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class PostEndpoints
{
    public static void MapPostEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/posts").WithTags("Posts").RequireAuthorization();

        // Liste aller Posts des Duos (neueste zuerst). Partner-Hälften bleiben bis
        // zum Reveal ausgeblendet – erzwungen zentral in EndpointHelpers.ToDto.
        group.MapGet("/", async (ClaimsPrincipal principal, HttpRequest request, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null)
                return Results.BadRequest(new ApiError("Du brauchst zuerst eine:n Partner:in."));

            var posts = await db.Posts
                .Where(p => p.DuoId == duo.Id)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var names = await db.LoadDuoNamesAsync(duo);
            var dtos = posts.Select(p => EndpointHelpers.ToDto(p, request, names, uid)).ToList();
            return Results.Ok(dtos);
        });

        // Einzelnen Post abrufen (ebenfalls durch die zentrale Abbildung).
        group.MapGet("/{id}", async (string id, ClaimsPrincipal principal, HttpRequest request, AppDbContext db) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null || !Guid.TryParse(id, out var postId))
                return Results.NotFound(new ApiError("Post nicht gefunden."));

            var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == postId && p.DuoId == duo.Id);
            if (post is null)
                return Results.NotFound(new ApiError("Post nicht gefunden."));

            var names = await db.LoadDuoNamesAsync(duo);
            return Results.Ok(EndpointHelpers.ToDto(post, request, names, uid));
        });

        // A startet einen Post zu einem Prompt und versiegelt seine Hälfte.
        // multipart/form-data: prompt, photo, caption
        group.MapPost("/", async (ClaimsPrincipal principal, HttpRequest request, AppDbContext db,
            IWebHostEnvironment env, Push.PushService push, CancellationToken ct) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null)
                return Results.BadRequest(new ApiError("Du brauchst zuerst eine:n Partner:in."));

            if (!request.HasFormContentType)
                return Results.BadRequest(new ApiError("Es wird multipart/form-data erwartet."));

            var form = await request.ReadFormAsync(ct);

            var prompt = form["prompt"].ToString().Trim();
            if (string.IsNullOrWhiteSpace(prompt))
                return Results.BadRequest(new ApiError("Bitte einen Prompt angeben."));

            var file = form.Files["photo"];
            if (file is null || file.Length == 0)
                return Results.BadRequest(new ApiError("Bitte deine Hälfte als Foto anhängen."));

            var post = new Post
            {
                DuoId = duo.Id,
                Prompt = prompt,
                InitiatorId = uid,
                InitiatorPhotoPath = await EndpointHelpers.SavePhotoAsync(file, env, ct),
                InitiatorCaption = form["caption"].ToString(),
                Status = PostStatus.AwaitingPartner
            };
            db.Posts.Add(post);

            var names = await db.LoadDuoNamesAsync(duo);
            var partnerId = duo.User1Id == uid ? duo.User2Id : duo.User1Id;
            var waitingMessage =
                $"{names.GetValueOrDefault(uid, "Jemand")} hat eine Hälfte versiegelt zu: „{prompt}\". Ergänze deine blind, um zu enthüllen.";
            db.AddNotification(partnerId, NotificationType.PartnerWaiting, post.Id, waitingMessage);

            await db.SaveChangesAsync(ct);

            await push.SendAsync(db, partnerId, "Eine Hälfte wartet auf dich", waitingMessage, post.Id);

            return Results.Ok(EndpointHelpers.ToDto(post, request, names, uid));
        });

        // B ergänzt seine Hälfte BLIND und versiegelt. Danach ist der Post revealed.
        // multipart/form-data: photo, caption
        group.MapPost("/{id}/complete", async (string id, ClaimsPrincipal principal, HttpRequest request,
            AppDbContext db, IWebHostEnvironment env, Push.PushService push, CancellationToken ct) =>
        {
            var uid = principal.GetUserId();
            var duo = await db.FindDuoAsync(uid);
            if (duo is null || !Guid.TryParse(id, out var postId))
                return Results.NotFound(new ApiError("Post nicht gefunden."));

            var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == postId && p.DuoId == duo.Id, ct);
            if (post is null)
                return Results.NotFound(new ApiError("Post nicht gefunden."));

            if (post.Status != PostStatus.AwaitingPartner || post.PartnerId is not null)
                return Results.BadRequest(new ApiError("Dieser Post ist bereits vollständig."));

            if (post.InitiatorId == uid)
                return Results.BadRequest(new ApiError("Du hast diesen Post gestartet – die zweite Hälfte kommt blind von deiner Partner:in."));

            if (!request.HasFormContentType)
                return Results.BadRequest(new ApiError("Es wird multipart/form-data erwartet."));

            var form = await request.ReadFormAsync(ct);
            var file = form.Files["photo"];
            if (file is null || file.Length == 0)
                return Results.BadRequest(new ApiError("Bitte deine Hälfte als Foto anhängen."));

            post.PartnerId = uid;
            post.PartnerPhotoPath = await EndpointHelpers.SavePhotoAsync(file, env, ct);
            post.PartnerCaption = form["caption"].ToString();
            post.RevealedAt = DateTime.UtcNow;
            post.Status = PostStatus.Revealed; // beide versiegelt -> gleichzeitiger Reveal

            var names = await db.LoadDuoNamesAsync(duo);
            var revealMessage =
                $"{names.GetValueOrDefault(uid, "Jemand")} hat ergänzt – euer Post zu „{post.Prompt}\" ist enthüllt.";
            db.AddNotification(post.InitiatorId, NotificationType.Revealed, post.Id, revealMessage);

            await db.SaveChangesAsync(ct);

            await push.SendAsync(db, post.InitiatorId, "Enthüllt 💜", revealMessage, post.Id);

            return Results.Ok(EndpointHelpers.ToDto(post, request, names, uid));
        });
    }
}
