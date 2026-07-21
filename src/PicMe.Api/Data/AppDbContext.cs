using Microsoft.EntityFrameworkCore;
using PicMe.Api.Models;

namespace PicMe.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Duo> Duos => Set<Duo>();
    public DbSet<Invite> Invites => Set<Invite>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<Invite>()
            .HasIndex(i => i.Code)
            .IsUnique();

        modelBuilder.Entity<Post>()
            .HasIndex(p => p.DuoId);

        modelBuilder.Entity<Notification>()
            .HasIndex(n => n.UserId);

        modelBuilder.Entity<DeviceToken>()
            .HasIndex(d => d.Token)
            .IsUnique();
    }
}
