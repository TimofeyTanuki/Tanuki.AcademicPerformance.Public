using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record AssignTeacherRequest
{
    [Required]
    public required uint TeacherId { get; init; }
}
