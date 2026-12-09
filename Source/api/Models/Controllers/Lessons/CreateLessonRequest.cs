using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record CreateLessonRequest
{
    [Required]
    public required uint SubjectId { get; init; }

    public bool IsDebtful { get; init; } = false;

    public DateTime? CreatedAt { get; init; }
}
