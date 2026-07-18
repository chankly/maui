---
name: jwt-refresh-token-rotation
description: How to implement JWT access + refresh token rotation in ASP.NET Core: entity, service, repository, Mediator command/handler that revokes old tokens and issues new ones, with validator checking token existence and IsActive.
source: auto-skill
extracted_at: '2026-07-06T14:37:15.491Z'
---

# JWT + Refresh Token Rotation in ASP.NET Core

## Problem

You need a secure token-based authentication system where the user logs in with Google (or any external provider), receives a short-lived JWT access token, and a long-lived refresh token that can be rotated (old one revoked, new one issued) without requiring the user to re-authenticate.

## Solution

### 1. RefreshToken domain entity

The entity tracks token state with computed properties for `IsActive` — a token is active only when not revoked AND not expired.

```csharp
namespace Domain.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public string Token { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByToken { get; set; }

    // Computed properties
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc;
    public bool IsActive => !IsRevoked && !IsExpired;
}
```

**Key points:**
- `IsActive` is computed — EF Core ignores it in migrations.
- `ReplacedByToken` stores the next token's value for audit trail.
- Navigation property `User` is needed for the refresh endpoint to build a new access token without a separate DB query.

### 2. Add RefreshToken collection to User entity

```csharp
public class User
{
    private readonly List<RefreshToken> _refreshTokens = new();

    // ... other properties ...

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();
}
```

### 3. EF Core configuration

```csharp
modelBuilder.Entity<RefreshToken>(entity =>
{
    entity.HasKey(x => x.Id);

    entity.Property(x => x.Token)
        .IsRequired()
        .HasMaxLength(500);

    entity.HasIndex(x => x.Token)
        .IsUnique();                        // prevent token collision

    entity.HasOne(x => x.User)
        .WithMany(x => x.RefreshTokens)     // User.RefreshTokens → RefreshToken.User
        .HasForeignKey(x => x.UserId)
        .OnDelete(DeleteBehavior.Cascade);  // delete tokens when user is deleted
});
```

Also add `DbSet<RefreshToken> RefreshTokens` to `AppDbContext`.

### 4. Configuration options

```csharp
public sealed class RefreshTokenOptions
{
    public const string SectionName = "RefreshTokenOptions";

    public int ExpirationDays { get; set; } = 30;      // how long the token lives
    public int TokenSizeInBytes { get; set; } = 64;     // cryptographic random bytes
}
```

```json
{
  "RefreshTokenOptions": {
    "ExpirationDays": 30,
    "TokenSizeInBytes": 64
  }
}
```

### 5. IJwtTokenService — generate both token types

```csharp
public interface IJwtTokenService
{
    string GenerateToken(Guid userId, string email);                  // access token
    RefreshTokenGenerationResult GenerateRefreshToken();               // refresh token
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _jwtOptions;
    private readonly RefreshTokenOptions _refreshTokenOptions;

    public JwtTokenService(IOptions<ApplicationOptions> applicationOptions)
    {
        _jwtOptions = applicationOptions.Value.JwtOptions!;
        _refreshTokenOptions = applicationOptions.Value.RefreshTokenOptions!;
    }

    public string GenerateToken(Guid userId, string email)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public RefreshTokenGenerationResult GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(_refreshTokenOptions.TokenSizeInBytes);
        var token = Convert.ToBase64String(randomBytes);

        var createdAtUtc = DateTime.UtcNow;
        var expiresAtUtc = createdAtUtc.AddDays(_refreshTokenOptions.ExpirationDays);

        return new RefreshTokenGenerationResult
        {
            Token = token,
            CreatedAtUtc = createdAtUtc,
            ExpiresAtUtc = expiresAtUtc
        };
    }
}

public sealed class RefreshTokenGenerationResult
{
    public string Token { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}
```

**Key points:**
- `JwtOptions` and `RefreshTokenOptions` are nested within `ApplicationOptions` (single config section).
- Access token uses `JwtRegisteredClaimNames.Sub` for the user ID — the controller reads it via `ClaimTypes.NameIdentifier`.
- Refresh token is a cryptographically random Base64 string (64 bytes = 88 chars).
- Both token lifetimes are configurable via `appsettings.json`.

### 6. Login flow — persist refresh token

When the user logs in via Google, generate BOTH tokens and persist the refresh token:

```csharp
// In ProcessGoogleLoginCommandHandler:
// 1. Find or create user
// 2. Generate access + refresh tokens
// 3. Persist refresh token to DB

var accessToken = _jwtTokenService.GenerateToken(user.Id, user.Email);
var refreshTokenResult = _jwtTokenService.GenerateRefreshToken();

var refreshToken = new RefreshToken
{
    Id = Guid.NewGuid(),
    UserId = user.Id,
    Token = refreshTokenResult.Token,
    CreatedAtUtc = refreshTokenResult.CreatedAtUtc,
    ExpiresAtUtc = refreshTokenResult.ExpiresAtUtc
};

await _refreshTokenRepository.AddAsync(refreshToken, ct);
await _refreshTokenRepository.SaveChangesAsync(ct);

return new AuthenticatedResponse(
    accessToken,
    refreshTokenResult.Token,
    jwtOptions.ExpirationMinutes * 60,
    userResponse);
```

### 7. Refresh token rotation endpoint — revoke old, issue new

#### IRefreshTokenRepository

```csharp
public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default);
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct = default);
    void Update(RefreshToken refreshToken);
    Task SaveChangesAsync(CancellationToken ct = default);
}
```

Implementation includes `.Include(rt => rt.User)` so the handler can access user data for the new access token without a separate query.

#### CreateTokenFromRefreshTokenCommand + Handler

```csharp
// Command
public record CreateTokenFromRefreshTokenCommand : IRequest<Result<AuthenticatedResponse>>
{
    public string RefreshToken { get; init; }
}

// Handler
public async ValueTask<Result<AuthenticatedResponse>> Handle(
    CreateTokenFromRefreshTokenCommand request,
    CancellationToken cancellationToken)
{
    var existingRefreshToken = await RefreshTokenRepository
        .GetByTokenAsync(request.RefreshToken, cancellationToken)
        ?? throw new InvalidOperationException("Token not found.");

    var user = existingRefreshToken.User;

    // Generate new access token
    var newAccessToken = JwtTokenService.GenerateToken(user.Id, user.Email);

    // Generate new refresh token (rotation)
    var generatedRefreshToken = JwtTokenService.GenerateRefreshToken();

    var newRefreshToken = new RefreshToken
    {
        Id = Guid.NewGuid(),
        UserId = user.Id,
        Token = generatedRefreshToken.Token,
        CreatedAtUtc = generatedRefreshToken.CreatedAtUtc,
        ExpiresAtUtc = generatedRefreshToken.ExpiresAtUtc
    };

    // Revoke old token
    existingRefreshToken.RevokedAtUtc = DateTime.UtcNow;
    existingRefreshToken.ReplacedByToken = newRefreshToken.Token;

    await RefreshTokenRepository.AddAsync(newRefreshToken, cancellationToken);
    await RefreshTokenRepository.SaveChangesAsync(cancellationToken);

    return Result.Success(new AuthenticatedResponse(
        newAccessToken,
        generatedRefreshToken.Token,
        expirationInSeconds,
        userResponse));
}
```

#### Validator — check token exists and is active

```csharp
public class CreateTokenFromRefreshTokenCommandValidator
    : AbstractValidator<CreateTokenFromRefreshTokenCommand>
{
    public CreateTokenFromRefreshTokenCommandValidator(IRefreshTokenRepository repository)
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty()
            .WithMessage("Refresh token is required.")
            .MustAsync(async (refreshToken, cancellationToken) =>
            {
                var existing = await repository.GetByTokenAsync(refreshToken, cancellationToken);
                return existing is not null && existing.IsActive;
            })
            .WithMessage("Refresh token is invalid or expired.");
    }
}
```

**Key points:**
- Single DB query checks both existence AND active state.
- `MustAsync` runs in the pipeline's `ValidationBehavior` — returns 400 before the handler runs.
- After validation passes, the handler uses `existingRefreshToken!` (null-forgiving) because existence is guaranteed.

### 8. Wire the refresh endpoint in the controller

```csharp
[HttpPost("api/auth/refresh")]
[AllowAnonymous]
public async Task<IActionResult> RefreshToken(
    [FromBody] RefreshTokenRequest request,
    CancellationToken cancellationToken)
{
    var command = new CreateTokenFromRefreshTokenCommand(request.RefreshToken);
    var result = await _mediator.Send(command, cancellationToken);

    if (result.IsSuccess)
        return Ok(result.Value);

    return Unauthorized(result.Error);
}
```

### 9. AuthenticatedResponse — the DTO returned to the client

```csharp
public record AuthenticatedResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,      // seconds
    UserResponse User
);

public record UserResponse(
    Guid UserId,
    string Email,
    string Name,
    bool IsNew
);
```

**Note:** `ExpiresIn` is in seconds so mobile clients don't need to parse JWT claims.

## Full auth flow

```
1. POST /auth/google/login
   → Browser redirects to Google → Google redirects back
   → Backend creates/finds user
   → Generates access token (60min) + refresh token (30d)
   → Persists refresh token
   → Returns { accessToken, refreshToken, expiresIn, user }

2. POST /api/auth/refresh  { refreshToken }
   → Validator checks token exists + IsActive
   → Handler revokes old token, issues new pair
   → Returns { accessToken, refreshToken, expiresIn, user }

3. Client stores both tokens
   → Access token in memory/header
   → Refresh token in secure storage
   → On 401, automatically tries refresh
```

## Key design decisions

| Decision | Rationale |
|---|---|
| `IsActive` is a computed property | No column in DB — always derived from `RevokedAtUtc` and `ExpiresAtUtc` |
| Token is Base64 of random bytes | No JWT parsing needed — simpler and smaller than JWT-as-refresh-token |
| Rotation by default | Old token is revoked when a new one is issued — limits damage if token is stolen |
| `ReplacedByToken` stores the next value | Enables audit trail — can detect token reuse (old token submitted after rotation) |
| `IRefreshTokenRepository.GetByTokenAsync` includes User | Avoids second DB query in the handler for the user data needed to build a new access token |
| Validity in validator, not handler | Produces clean 400 with structured errors via ValidationBehavior pipeline |
