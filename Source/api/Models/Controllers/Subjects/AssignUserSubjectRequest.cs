using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record AssignUserSubjectRequest
{
    [Required]
    public required uint UserId { get; init; }
}
