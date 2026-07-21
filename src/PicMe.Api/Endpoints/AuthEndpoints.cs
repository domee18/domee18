using Microsoft.EntityFrameworkCore;
using PicMe.Api.Data;
using PicMe.Api.Models;
using PicMe.Api.Services;
using PicMe.Shared;

namespace PicMe.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest req, AppDbContext db, TokenService tokens) =>
        {
            if (string.IsNullOrWhiteSpace(req.DisplayName) ||
                string.IsNullOrWhiteSpace(req.Email) ||
                string.IsNullOrWhiteSpace(req.Password))
            {
                return Results.BadRequest(new ApiError("Name, E-Mail und Passwort sind erforderlich."));
            }

            if (req.Password.Length < 6)
                return Results.BadRequest(new ApiError("Das Passwort muss mindestens 6 Zeichen haben."));

            var email = req.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Results.BadRequest(new ApiError("Diese E-Mail ist bereits registriert."));

            var user = new User
            {
                DisplayName = req.DisplayName.Trim(),
                Email = email,
                PasswordHash = PasswordHasher.Hash(req.Password)
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return Results.Ok(new AuthResponse(tokens.Create(user), user.Id.ToString(), user.DisplayName));
        });

        group.MapPost("/login", async (LoginRequest req, AppDbContext db, TokenService tokens) =>
        {
            var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user is null || !PasswordHasher.Verify(req.Password ?? string.Empty, user.PasswordHash))
                return Results.BadRequest(new ApiError("E-Mail oder Passwort ist falsch."));

            return Results.Ok(new AuthResponse(tokens.Create(user), user.Id.ToString(), user.DisplayName));
        });
    }
}
