namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Users;

public sealed record UserResponse
{
    public required uint Id { get; init; }
    public required string Login { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Role { get; init; }
    public DateTime CreatedAt { get; init; }
}
