namespace Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Support;

public sealed record SupportChatMessageResponse
{
    public required ulong Id { get; init; }
    public uint? SenderId { get; init; }
    public required bool IsAssistant { get; init; }
    public required string Text { get; init; }
    public required DateTime CreatedAt { get; init; }
}
