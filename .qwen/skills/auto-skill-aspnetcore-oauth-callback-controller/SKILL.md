---
name: aspnetcore-oauth-callback-controller
description: How to add a controller endpoint at the Google OAuth callback URL in ASP.NET Core without conflicting with the middleware's automatic CallbackPath handler.
source: auto-skill
extracted_at: '2026-07-04T16:25:16.661Z'
---

# ASP.NET Core OAuth: Custom Callback Controller Endpoint

## Problem

You want to add a controller action at `/auth/google/callback` to handle the post-Google-authentication landing (e.g., read claims, return JSON). However, the Google OAuth middleware's `CallbackPath` is already set to that same path, so the middleware intercepts the request before it reaches the controller.

## Solution

Decouple the middleware's internal OAuth callback path from the application's landing endpoint.

1. **In `Program.cs`**, change the middleware's `CallbackPath` to a different, reserved path (e.g., `/signin-google`). The middleware will process the token exchange there automatically.

    ```csharp
    .AddGoogle("Google", options =>
    {
        options.ClientId = googleAuth.ClientId;
        options.ClientSecret = googleAuth.ClientSecret;
        options.CallbackPath = "/signin-google"; // was "/auth/google/callback"
        // ...
    });
    ```

2. **Create the controller** at the desired public path (e.g., `auth/google/callback`) and mark it with `[Authorize]` so it only runs after a successful authentication.

    ```csharp
    [ApiController]
    [Route("auth/google")]
    public class AuthController : ControllerBase
    {
        [HttpGet("login")]
        public IActionResult Login()
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = "/auth/google/callback"
            };
            return Challenge(properties, "Google");
        }

        [HttpGet("callback")]
        [Authorize]
        public IActionResult Callback()
        {
            var user = HttpContext.User;
            return Ok(new
            {
                UserId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                Email = user.FindFirst(ClaimTypes.Email)?.Value,
                Name = user.FindFirst(ClaimTypes.Name)?.Value,
            });
        }
    }
    ```

## How it works

1. User hits `/auth/google/login` → `Challenge("Google")` redirects to Google's consent screen.
2. Google redirects to `/signin-google` — the middleware processes the authorization code, exchanges it for tokens, and establishes the user identity via cookie.
3. The middleware's internal `RemoteAuthenticationHandler` then redirects to the `RedirectUri` (in this case `/auth/google/callback`).
4. The controller's `Callback` action runs — now `HttpContext.User` is populated with the authenticated user's claims.

## Why this works

The middleware only intercepts its own `CallbackPath` (`/signin-google`). The public-facing `/auth/google/callback` is free for the controller to handle. The middleware handles the redirect to your controller after successful authentication.

## Beyond claims: persisting the user

In a real application, the callback endpoint usually needs to find or create a local user record. Here is the pattern for a DDD-style backend:

### 1. Add a factory method to your `User` domain entity

The entity uses private setters (for EF Core + DDD). Add a static factory so application code can create instances:

```csharp
public class User
{
    // private setters, private parameterless constructor for EF Core...

    public static User Create(
        Guid id,
        string googleSubjectId,
        string email,
        string? displayName,
        string? photoUrl,
        DateTime utcNow)
    {
        return new User
        {
            Id = id,
            GoogleSubjectId = googleSubjectId,
            Email = email,
            DisplayName = displayName,
            PhotoUrl = photoUrl,
            CreatedAtUtc = utcNow,
            LastLoginAtUtc = utcNow,
            IsActive = true
        };
    }

    public void RegisterLogin(DateTime utcNow) => LastLoginAtUtc = utcNow;
}
```

### 2. Inject `IUserRepository` into the controller

```csharp
public class AuthController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public AuthController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }
}
```

### 3. Implement the find-or-create pattern in the callback

```csharp
[HttpGet("google/callback")]
[Authorize]
public async Task<IActionResult> GoogleCallback(CancellationToken cancellationToken)
{
    var principal = HttpContext.User;

    var googleSubjectId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    var email = principal.FindFirstValue(ClaimTypes.Email);
    var displayName = principal.FindFirstValue(ClaimTypes.Name);

    if (string.IsNullOrWhiteSpace(googleSubjectId) || string.IsNullOrWhiteSpace(email))
        return BadRequest("Missing Google authentication data.");

    var existingUser = await _userRepository.GetByGoogleSubjectIdAsync(googleSubjectId, cancellationToken);

    if (existingUser is not null)
    {
        existingUser.RegisterLogin(DateTime.UtcNow);
        _userRepository.Update(existingUser);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return Ok(new UserResponse
        {
            UserId = existingUser.Id,
            Email = existingUser.Email,
            Name = existingUser.DisplayName ?? existingUser.Email,
            IsNew = false
        });
    }

    // ⚠ Fully qualify Domain.Entities.User to avoid conflict with HttpContext.User (ClaimsPrincipal)
    var newUser = Domain.Entities.User.Create(
        Guid.NewGuid(),
        googleSubjectId,
        email,
        displayName,
        photoUrl: principal.FindFirstValue("picture"),
        DateTime.UtcNow);

    await _userRepository.AddAsync(newUser, cancellationToken);
    await _userRepository.SaveChangesAsync(cancellationToken);

    return Ok(new UserResponse
    {
        UserId = newUser.Id,
        Email = newUser.Email,
        Name = newUser.DisplayName ?? newUser.Email,
        IsNew = true
    });
}
```

### Common pitfalls

| Pitfall | Fix |
|---|---|
| **Naming collision**: `User.Create(...)` resolves to `ClaimsPrincipal.Create()` instead of `Domain.Entities.User.Create(...)` | Use fully qualified name `Domain.Entities.User.Create(...)` |
| **Repository has no Save method**: AddAsync only adds to the change tracker | Add `Task SaveChangesAsync(CancellationToken)` to the repository interface |
| **Null claims**: Google may not return all claims | Check `FindFirstValue(...)` for null and provide sensible defaults (e.g., fall back to email as display name) |
