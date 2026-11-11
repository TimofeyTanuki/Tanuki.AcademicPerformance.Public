namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationRevokeRequest
{
    public required string RefreshToken { get; init; }
}
