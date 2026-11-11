using System.ComponentModel.DataAnnotations;
using Tanuki.AcademicPerformance.WebAPI.Entities;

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

public sealed record CreateRetakeRequest
{
    [Required]
    public required ulong DebtId { get; init; }

    [Required]
    public required uint ScheduleId { get; init; }

    [StringLength(256)]
    public string? Comment { get; init; }

    [StringLength(256)]
    public string? StudentComment { get; init; }
}

public sealed record CreateRetakeResponse
{
    public required uint RequestId { get; init; }
    public required byte Status { get; init; }
}

public sealed record UpdateRetakeStatusRequest
{
    [Required]
    public required RetakeStatus Status { get; init; }

    [StringLength(256)]
    public string? Comment { get; init; }

    [StringLength(256)]
    public string? TeacherComment { get; init; }
}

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
