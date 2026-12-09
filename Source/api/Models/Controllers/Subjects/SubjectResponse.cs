namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record SubjectResponse
{
    public required uint Id { get; init; }
    public string? Name { get; init; }
    public List<UserSummaryResponse> Teachers { get; init; } = [];
    public List<UserSummaryResponse> Students { get; init; } = [];
}
