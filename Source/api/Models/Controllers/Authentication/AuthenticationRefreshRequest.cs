namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationRefreshRequest
{
    public required string RefreshToken { get; init; }
}
