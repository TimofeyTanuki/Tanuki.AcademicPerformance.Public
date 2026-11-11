namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Authentication;

public sealed record AuthenticationMeResponse
{
    public required uint Id { get; init; }
    public required string Login { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Role { get; init; }
    public required DateTime CreatedAt { get; init; }
}
