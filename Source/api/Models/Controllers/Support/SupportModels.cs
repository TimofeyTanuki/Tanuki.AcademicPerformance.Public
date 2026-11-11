using System.ComponentModel.DataAnnotations;

namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Support;

public sealed record SupportChatRequest
{
    [Required, StringLength(256, MinimumLength = 1)]
    public required string Text { get; init; }
}

public sealed record SupportChatResponse
{
    public required string Response { get; init; }
}
