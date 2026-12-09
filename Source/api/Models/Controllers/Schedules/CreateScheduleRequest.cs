using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Schedules;

public sealed record CreateScheduleRequest
{
    [Required]
    public required uint SubjectId { get; init; }

    [Required]
    public required DateTime Time { get; init; }

    [Required, Range(1, 1000)]
    public required ushort Capacity { get; init; }
}
