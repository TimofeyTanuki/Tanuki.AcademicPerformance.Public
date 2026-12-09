namespace Tanuki.AcademicPerformance.WebAPI.API;

public sealed record LlmChatMessage(string Role, string Content);

public sealed record LlmTool(
    string Name,
    string Description,
    object Parameters,
    Func<string, CancellationToken, Task<string>> ExecuteAsync
);

public interface ILlmChatService
{
    Task<string> CompleteChatAsync(
        IReadOnlyList<LlmChatMessage> history,
        IReadOnlyList<LlmTool>? tools = null,
        string? userContext = null,
        CancellationToken cancellationToken = default
    );
}
