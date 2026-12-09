namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record GradeResponse
{
    public required uint StudentId { get; init; }
    public string? StudentName { get; init; }
    public required byte Value { get; init; }
}
