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

public sealed record UpdateScheduleRequest
{
    public DateTime? Time { get; init; }

    [Range(1, 1000)]
    public ushort? Capacity { get; init; }
}

public sealed record ScheduleResponse
{
    public required uint Id { get; init; }
    public required uint SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public required DateTime Time { get; init; }
    public required ushort Capacity { get; init; }
    public required int EnrolledCount { get; init; }
    public required int RemainingCapacity { get; init; }
}
