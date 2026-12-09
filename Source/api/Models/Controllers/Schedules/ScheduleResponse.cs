namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Schedules;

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
