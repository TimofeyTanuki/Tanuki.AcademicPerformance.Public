namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationGoogleLoginRequest
{
    public required string IdToken { get; init; }
}
