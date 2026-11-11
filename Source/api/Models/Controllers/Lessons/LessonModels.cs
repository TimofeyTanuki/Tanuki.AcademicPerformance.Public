using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record CreateLessonRequest
{
    [Required]
    public required uint SubjectId { get; init; }

    public bool IsDebtful { get; init; } = false;

    public DateTime? CreatedAt { get; init; }
}

public sealed record UpdateLessonRequest
{
    public bool IsDebtful { get; init; }
}

public sealed record SetGradeRequest
{
    [Required]
    public required uint StudentId { get; init; }

    [Required, Range(1, 5)]
    public required byte Value { get; init; }
}

public sealed record LessonResponse
{
    public required ulong Id { get; init; }
    public required uint SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public bool IsDebtful { get; init; }
    public DateTime CreatedAt { get; init; }
    public List<GradeResponse> Grades { get; init; } = [];
}

public sealed record GradeResponse
{
    public required uint StudentId { get; init; }
    public string? StudentName { get; init; }
    public required byte Value { get; init; }
}
