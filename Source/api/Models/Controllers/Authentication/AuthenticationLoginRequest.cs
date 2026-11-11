namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationLoginRequest
{
    public required string Login { get; init; }
    public required string Password { get; init; }
    public string? OneTimePassword { get; init; }
}
