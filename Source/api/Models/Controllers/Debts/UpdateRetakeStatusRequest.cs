using System.ComponentModel.DataAnnotations;
using Tanuki.AcademicPerformance.WebAPI.Entities;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;

public sealed record UpdateRetakeStatusRequest
{
    [Required]
    public required RetakeStatus Status { get; init; }

    [StringLength(256)]
    public string? Comment { get; init; }

    [StringLength(256)]
    public string? TeacherComment { get; init; }
}
