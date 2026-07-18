using HSoft.Boardgame.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HSoft.Boardgame.Api.Persistence;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<GameSessionParticipant> GameSessionParticipants => Set<GameSessionParticipant>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUser(modelBuilder);
        ConfigureGameSession(modelBuilder);
        ConfigureGameSessionParticipant(modelBuilder);
        ConfigureRefreshToken(modelBuilder);
    }

    private static void ConfigureRefreshToken(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Token)
                .IsRequired()
                .HasMaxLength(500);

            entity.HasIndex(x => x.Token)
                .IsUnique();

            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(u => u.Id);

            entity.Property(u => u.GoogleSubjectId)
                  .IsRequired()
                  .HasMaxLength(500);

            entity.Property(u => u.Email)
                  .IsRequired()
                  .HasMaxLength(256);

            entity.Property(u => u.DisplayName)
                  .HasMaxLength(256);   

            entity.Property(u => u.PhotoUrl)
                  .HasMaxLength(2048);

            entity.HasIndex(u => u.GoogleSubjectId)
                  .IsUnique();
        });
    }

    private static void ConfigureGameSession(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameSession>(entity =>
        {
            entity.ToTable("GameSessions");

            entity.HasKey(g => g.Id);

            entity.Property(g => g.Title)
                  .IsRequired()
                  .HasMaxLength(200);

            entity.Property(g => g.Description)
                  .HasMaxLength(2000);

            entity.Property(g => g.ScheduledAtUtc)
                  .IsRequired();

            entity.Property(g => g.MaxPlayers)
                  .IsRequired();

            entity.Property(g => g.CreatedAtUtc)
                  .IsRequired();

            // Backing field for private list
            entity.Navigation(g => g.Participants)
                  .UsePropertyAccessMode(PropertyAccessMode.Field);

            // Each GameSession has many Participants
            entity.HasMany(g => g.Participants)
                  .WithOne()
                  .HasForeignKey(p => p.GameSessionId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Navigation to the creator User
            entity.HasOne(g => g.CreatedByUser)
                  .WithMany()
                  .HasForeignKey(g => g.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureGameSessionParticipant(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GameSessionParticipant>(entity =>
        {
            entity.ToTable("GameSessionParticipants");

            // Composite primary key ensures unique (GameSessionId, UserId)
            entity.HasKey(p => new { p.GameSessionId, p.UserId });

            entity.Property(p => p.JoinedAtUtc)
                  .IsRequired();

            // Navigation to the User
            entity.HasOne(p => p.User)
                  .WithMany()
                  .HasForeignKey(p => p.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
