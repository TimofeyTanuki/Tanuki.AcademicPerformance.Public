namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record LessonResponse
{
    public required ulong Id { get; init; }
    public required uint SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public bool IsDebtful { get; init; }
    public DateTime CreatedAt { get; init; }
    public List<GradeResponse> Grades { get; init; } = [];
}
