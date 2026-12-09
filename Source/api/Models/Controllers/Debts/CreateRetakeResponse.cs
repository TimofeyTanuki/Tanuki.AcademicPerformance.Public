namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;

public sealed record CreateRetakeResponse
{
    public required uint RequestId { get; init; }
    public required byte Status { get; init; }
}
