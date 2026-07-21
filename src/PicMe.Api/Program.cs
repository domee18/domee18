using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PicMe.Api.Data;
using PicMe.Api.Endpoints;
using PicMe.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Datenbank (SQLite) ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// --- Dienste ---
builder.Services.AddScoped<TokenService>();

// --- Push (APNs direkt + FCM HTTP v1, ohne Fremd-SDK) ---
builder.Services.Configure<PicMe.Api.Push.PushOptions>(builder.Configuration.GetSection("Push"));
builder.Services.AddSingleton<PicMe.Api.Push.PushService>();

// --- Authentifizierung (JWT) ---
var jwt = builder.Configuration.GetSection("Jwt");
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// --- Swagger (Test-UI) ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// --- Datenbank anlegen & Upload-Ordner sicherstellen ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

var env = app.Environment;
if (string.IsNullOrEmpty(env.WebRootPath))
{
    var webRoot = Path.Combine(env.ContentRootPath, "wwwroot");
    Directory.CreateDirectory(webRoot);
}
Directory.CreateDirectory(Path.Combine(env.WebRootPath!, "uploads"));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Hochgeladene Fotos statisch ausliefern (wwwroot/uploads/...)
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// --- Endpoints ---
app.MapGet("/", () => Results.Ok(new { service = "PicMe API", status = "ok" }));
app.MapAuthEndpoints();
app.MapDuoEndpoints();
app.MapPostEndpoints();
app.MapPromptEndpoints();
app.MapNotificationEndpoints();
app.MapDeviceEndpoints();

app.Run();
