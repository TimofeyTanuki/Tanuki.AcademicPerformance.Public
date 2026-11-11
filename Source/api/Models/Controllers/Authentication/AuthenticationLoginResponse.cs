namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationLoginResponse
{
    public required string RefreshToken { get; init; }
    public required string AccessToken { get; init; }
    public DateTime? RefreshTokenExpiresAt { get; init; }
    public required DateTime AccessTokenExpiresAt { get; init; }
    public required AuthenticationMeResponse User { get; init; }
}
