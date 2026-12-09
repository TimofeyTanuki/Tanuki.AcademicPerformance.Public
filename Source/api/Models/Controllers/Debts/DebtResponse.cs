namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;

public sealed record DebtResponse
{
    public required ulong Id { get; init; }
    public required uint SubjectId { get; init; }
    public string? SubjectName { get; init; }
    public required uint StudentId { get; init; }
    public string? StudentName { get; init; }
    public byte? CurrentGrade { get; init; }
    public DateTime CreatedAt { get; init; }
    public byte Status { get; init; }
}
