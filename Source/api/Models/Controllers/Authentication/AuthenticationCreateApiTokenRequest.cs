namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed class AuthenticationCreateApiTokenRequest
{
    public int? ExpiresInDays { get; set; }
}

public sealed class AuthenticationCreateApiTokenResponse
{
    public ulong Id { get; set; }
    public required string RefreshToken { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
