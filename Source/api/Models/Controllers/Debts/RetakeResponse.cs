namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;

public sealed record RetakeResponse
{
    public required uint Id { get; init; }
    public required uint UserId { get; init; }
    public string? UserName { get; init; }
    public string? UserEmail { get; init; }
    public required uint ScheduleId { get; init; }
    public uint SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public DateTime ScheduleTime { get; init; }
    public DateTime CreatedAt { get; init; }
    public required byte Status { get; init; }
    public string? StatusText { get; init; }
    public string? StudentComment { get; init; }
    public string? TeacherComment { get; init; }
    public string? Comment { get; init; }
}
