---
name: efcore-sqlite-dbcontext-setup
description: How to create an EF Core AppDbContext with SQLite for domain entities that use private setters, private backing fields, and composite keys, then register it in Program.cs.
source: auto-skill
extracted_at: '2026-07-04T15:11:34.255Z'
---

# EF Core SQLite DbContext Setup for Clean DDD Entities

## Problem

You have domain entities designed with DDD principles (private setters, private backing fields for collections, no dedicated Id for child entities) and need to configure EF Core with SQLite while respecting those constraints. The standard "scaffold from database" approach won't work because the entities aren't designed for EF Core first.

## Solution

### 1. Add the connection string to `appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=HSoft.Boardgame.db"
  }
}
```

### 2. Create the `AppDbContext`

Place it in a `Persistence/` folder under the API project.

```csharp
public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<GameSessionParticipant> GameSessionParticipants => Set<GameSessionParticipant>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUser(modelBuilder);
        ConfigureGameSession(modelBuilder);
        ConfigureGameSessionParticipant(modelBuilder);
    }
    // ... configuration methods
}
```

### 3. Entity configurations to handle

#### Entity with private setters (no `Id` navigation property on child)

```csharp
modelBuilder.Entity<User>(entity =>
{
    entity.ToTable("Users");
    entity.HasKey(u => u.Id);
    entity.Property(u => u.GoogleSubjectId).IsRequired().HasMaxLength(500);
    entity.Property(u => u.Email).IsRequired().HasMaxLength(256);
    entity.Property(u => u.DisplayName).HasMaxLength(256);
    entity.Property(u => u.Nick).HasMaxLength(50);
    entity.Property(u => u.PhotoUrl).HasMaxLength(2048);
    entity.HasIndex(u => u.GoogleSubjectId).IsUnique();
});
```

**Key points:**
- EF Core can write to private setters by convention — no special config needed.
- Use `HasIndex(...).IsUnique()` for unique business keys like `GoogleSubjectId`.

#### Entity with a private backing field for a child collection

```csharp
modelBuilder.Entity<GameSession>(entity =>
{
    entity.ToTable("GameSessions");
    entity.HasKey(g => g.Id);
    entity.Property(g => g.Title).IsRequired().HasMaxLength(200);
    entity.Property(g => g.Description).HasMaxLength(2000);

    // Tell EF Core to write to the private `_participants` field
    entity.Navigation(g => g.Participants)
          .UsePropertyAccessMode(PropertyAccessMode.Field);

    // One-to-many with cascade delete
    entity.HasMany(g => g.Participants)
          .WithOne()
          .HasForeignKey(p => p.GameSessionId)
          .OnDelete(DeleteBehavior.Cascade);

    // FK to the creator User (restrict to avoid cascade cycles)
    entity.HasOne(g => g.CreatedByUser)
          .WithMany()
          .HasForeignKey(g => g.CreatedByUserId)
          .OnDelete(DeleteBehavior.Restrict);
});
```

**Key points:**
- `UsePropertyAccessMode(PropertyAccessMode.Field)` tells EF Core to write directly to the backing field (`_participants`) instead of the read-only property (`Participants`).
- `HasMany(...).WithOne()` with no navigation on the other side — the child has `GameSessionId` FK but no `GameSession` navigation property.
- Use `DeleteBehavior.Restrict` for FKs referencing `User` to avoid multiple cascade paths with SQLite.

#### Child entity with no `Id` property (composite PK)

```csharp
modelBuilder.Entity<GameSessionParticipant>(entity =>
{
    entity.ToTable("GameSessionParticipants");

    // Composite PK ensures uniqueness of (GameSessionId, UserId)
    entity.HasKey(p => new { p.GameSessionId, p.UserId });

    entity.Property(p => p.JoinedAtUtc).IsRequired();

    entity.HasOne(p => p.User)
          .WithMany()
          .HasForeignKey(p => p.UserId)
          .OnDelete(DeleteBehavior.Restrict);
});
```

**Key points:**
- Composite PK `(GameSessionId, UserId)` doubles as the unique constraint — no separate index needed.
- EF Core requires a parameterless constructor (can be `private`) for the entity.

### 4. Register in `Program.cs`

```csharp
using Microsoft.EntityFrameworkCore;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
```

The `Microsoft.EntityFrameworkCore.Sqlite` NuGet package must be installed (provides `UseSqlite`).

### 5. Important EF Core conventions that "just work"

| Domain entity feature | EF Core convention |
|---|---|
| Private property setters | EF Core discovers and uses them automatically |
| Private parameterless constructor | EF Core creates instances via this constructor |
| Backing field `_participants` for property `Participants` | Discovered by convention (underscore prefix) |
| `List<T>` field with `IReadOnlyCollection<T>` public property | EF Core writes to the mutable list |

## How to verify

```bash
# Build
dotnet build

# Create a migration (requires dotnet-ef tool)
dotnet ef migrations add InitialCreate
dotnet ef database update

# Check the generated SQL for correctness
dotnet ef migrations script
```
