namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record UserSummaryResponse
{
    public required uint Id { get; init; }
    public required string Login { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Role { get; init; }
}
