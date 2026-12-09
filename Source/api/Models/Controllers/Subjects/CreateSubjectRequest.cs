using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

public sealed record CreateSubjectRequest
{
    [Required, StringLength(128, MinimumLength = 1)]
    public required string Name { get; init; }
}
