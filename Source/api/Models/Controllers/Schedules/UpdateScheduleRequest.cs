using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Schedules;

public sealed record UpdateScheduleRequest
{
    public DateTime? Time { get; init; }

    [Range(1, 1000)]
    public ushort? Capacity { get; init; }
}
