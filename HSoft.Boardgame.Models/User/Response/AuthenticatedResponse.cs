namespace HSoft.Boardgame.Models.User.Response;

public record AuthenticatedResponse(string AccessToken, string RefreshToken, int ExpiresIn, UserResponse User);

public record UserResponse(Guid UserId, string Email, string Name, bool IsNew);