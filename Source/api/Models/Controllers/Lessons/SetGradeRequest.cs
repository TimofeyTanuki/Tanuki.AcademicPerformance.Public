using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

public sealed record SetGradeRequest
{
    [Required]
    public required uint StudentId { get; init; }

    [Required, Range(1, 5)]
    public required byte Value { get; init; }
}
