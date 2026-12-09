using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;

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
