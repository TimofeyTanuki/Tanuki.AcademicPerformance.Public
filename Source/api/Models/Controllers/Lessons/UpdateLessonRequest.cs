namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record UpdateLessonRequest
{
    public bool IsDebtful { get; init; }
}
