using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Models.Providers.AppSettings;
using Tanuki.AcademicPerformance.WebAPI.Providers;

namespace Tanuki.AcademicPerformance.WebAPI.Services;

public sealed class LlmUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public sealed class LlmChatService(
    HttpClient httpClient,
    AppSettings appSettings,
    IHostEnvironment hostEnvironment,
    ILogger<LlmChatService> logger
) : ILlmChatService
{
    private const int MaxToolIterations = 3;

    private static string? _cachedSystemPrompt;
    private static readonly SemaphoreSlim SystemPromptLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<string> CompleteChatAsync(
        IReadOnlyList<LlmChatMessage> history,
        IReadOnlyList<LlmTool>? tools = null,
        string? userContext = null,
        CancellationToken cancellationToken = default)
    {
        Llm settings = appSettings.Llm;

        if (!settings.Enabled)
            throw new LlmUnavailableException("Интеграция с LLM отключена в настройках.");

        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
            throw new LlmUnavailableException("Не настроен адрес LLM-сервера (Settings:Llm:BaseUrl).");

        string systemPrompt = await LoadSystemPromptAsync(settings, cancellationToken);
        if (!string.IsNullOrWhiteSpace(userContext))
        {
            systemPrompt = $"{systemPrompt}\n\n{userContext.Trim()}";
        }

        List<ChatCompletionMessageDto> messages = new(history.Count + 1)
        {
            new ChatCompletionMessageDto { Role = "system", Content = systemPrompt }
        };

        foreach (LlmChatMessage item in history)
        {
            messages.Add(new ChatCompletionMessageDto { Role = item.Role, Content = item.Content });
        }

        List<ChatCompletionToolDto>? toolDtos = tools is { Count: > 0 }
            ? tools.Select(t => new ChatCompletionToolDto
            {
                Type = "function",
                Function = new ChatCompletionToolFunctionDto
                {
                    Name = t.Name,
                    Description = t.Description,
                    Parameters = t.Parameters
                }
            }).ToList()
            : null;

        Dictionary<string, LlmTool>? toolMap = tools is { Count: > 0 }
            ? tools.ToDictionary(t => t.Name, StringComparer.Ordinal)
            : null;

        string endpoint = ResolveCompletionEndpoint(settings.BaseUrl);
        int timeoutSeconds = settings.TimeoutSeconds > 0 ? settings.TimeoutSeconds : 60;
        using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        for (int iteration = 0; iteration <= MaxToolIterations; iteration++)
        {
            ChatCompletionRequestDto payload = new()
            {
                Model = settings.Model,
                Messages = messages,
                MaxTokens = settings.MaxTokens,
                Temperature = settings.Temperature,
                Stream = false,
                Tools = toolDtos,
                ToolChoice = toolDtos is not null ? "auto" : null
            };

            ChatCompletionResponseMessageDto responseMessage = await SendCompletionRequestAsync(
                endpoint,
                settings.ApiKey,
                payload,
                timeoutSeconds,
                timeoutCts.Token,
                cancellationToken
            );

            if (responseMessage.ToolCalls is { Count: > 0 } && toolMap is not null && iteration < MaxToolIterations)
            {
                messages.Add(new ChatCompletionMessageDto
                {
                    Role = "assistant",
                    Content = responseMessage.Content,
                    ToolCalls = responseMessage.ToolCalls
                });

                foreach (ChatCompletionToolCallDto toolCall in responseMessage.ToolCalls)
                {
                    string toolName = toolCall.Function?.Name ?? string.Empty;
                    string toolArgs = toolCall.Function?.Arguments ?? "{}";
                    string toolResult;

                    if (toolMap.TryGetValue(toolName, out LlmTool? tool))
                    {
                        try
                        {
                            toolResult = await tool.ExecuteAsync(toolArgs, timeoutCts.Token);
                        }
                        catch (Exception ex)
                        {
                            logger.LogWarning(ex, "Ошибка выполнения инструмента LLM '{ToolName}'.", toolName);
                            toolResult = JsonSerializer.Serialize(new { error = "Не удалось получить данные из базы." });
                        }
                    }
                    else
                    {
                        toolResult = JsonSerializer.Serialize(new { error = $"Неизвестный инструмент: {toolName}" });
                    }

                    messages.Add(new ChatCompletionMessageDto
                    {
                        Role = "tool",
                        ToolCallId = toolCall.Id,
                        Content = toolResult
                    });
                }

                continue;
            }

            string? content = responseMessage.Content?.Trim();
            if (string.IsNullOrEmpty(content))
            {
                logger.LogWarning("LLM вернула пустой ответ.");
                throw new LlmUnavailableException("Языковая модель вернула пустой ответ.");
            }

            return StripMarkdown(content);
        }

        throw new LlmUnavailableException("Превышено допустимое число вызовов инструментов языковой модели.");
    }

    private async Task<ChatCompletionResponseMessageDto> SendCompletionRequestAsync(
        string endpoint,
        string? apiKey,
        ChatCompletionRequestDto payload,
        int timeoutSeconds,
        CancellationToken linkedToken,
        CancellationToken callerToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, linkedToken);
        }
        catch (OperationCanceledException ex) when (!callerToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Превышено время ожидания ответа от LLM ({TimeoutSeconds} с).", timeoutSeconds);
            throw new LlmUnavailableException("Превышено время ожидания ответа от языковой модели.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Не удалось подключиться к LLM по адресу {Endpoint}.", endpoint);
            throw new LlmUnavailableException("Языковая модель недоступна. Убедитесь, что локальный LLM-сервер запущен.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync(callerToken);
                logger.LogWarning(
                    "LLM вернула ошибку {StatusCode}: {ErrorBody}",
                    (int)response.StatusCode,
                    errorBody.Length > 500 ? errorBody[..500] : errorBody
                );
                throw new LlmUnavailableException($"Ошибка языковой модели (HTTP {(int)response.StatusCode}).");
            }

            ChatCompletionResponseDto? completion;
            try
            {
                completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponseDto>(callerToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Не удалось разобрать ответ LLM.");
                throw new LlmUnavailableException("Получен некорректный ответ от языковой модели.", ex);
            }

            ChatCompletionResponseMessageDto? message = completion?.Choices?.FirstOrDefault()?.Message;
            if (message is null)
            {
                logger.LogWarning("LLM вернула пустой ответ.");
                throw new LlmUnavailableException("Языковая модель вернула пустой ответ.");
            }

            return message;
        }
    }

    private async Task<string> LoadSystemPromptAsync(Llm settings, CancellationToken cancellationToken)
    {
        if (_cachedSystemPrompt is not null)
            return _cachedSystemPrompt;

        await SystemPromptLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedSystemPrompt is not null)
                return _cachedSystemPrompt;

            string prompt = string.Empty;

            if (!string.IsNullOrWhiteSpace(settings.SystemPromptPath))
            {
                string? resolvedPath = ResolvePromptPath(settings.SystemPromptPath);
                if (resolvedPath is not null)
                {
                    string fileContent = (await File.ReadAllTextAsync(resolvedPath, cancellationToken)).Trim();
                    if (!string.IsNullOrEmpty(fileContent))
                        prompt = fileContent;
                }
                else
                {
                    logger.LogWarning(
                        "Файл системного промпта '{Path}' не найден. Используется резервный промпт.",
                        settings.SystemPromptPath
                    );
                }
            }

            if (string.IsNullOrEmpty(prompt) && !string.IsNullOrWhiteSpace(settings.SystemPrompt))
                prompt = settings.SystemPrompt.Trim();

            _cachedSystemPrompt = prompt;
            return _cachedSystemPrompt;
        }
        finally
        {
            SystemPromptLock.Release();
        }
    }

    private string? ResolvePromptPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath))
            return File.Exists(configuredPath) ? configuredPath : null;

        string contentRootCandidate = Path.Combine(hostEnvironment.ContentRootPath, configuredPath);
        if (File.Exists(contentRootCandidate))
            return contentRootCandidate;

        string baseDirCandidate = Path.Combine(AppContext.BaseDirectory, configuredPath);
        if (File.Exists(baseDirCandidate))
            return baseDirCandidate;

        return null;
    }

    private static string ResolveCompletionEndpoint(string baseUrl)
    {
        string trimmed = baseUrl.Trim().TrimEnd('/');
        return trimmed.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : $"{trimmed}/chat/completions";
    }

    private static string StripMarkdown(string input)
    {
        string result = input.Replace("\r\n", "\n");
        result = Regex.Replace(result, @"```[^\n]*\n?", string.Empty);
        result = Regex.Replace(result, @"`([^`\n]+)`", "$1");
        result = Regex.Replace(result, @"\[([^\]\n]+)\]\(([^)\n]+)\)", "$1 ($2)");
        result = Regex.Replace(result, @"\*\*([^\*\n]+)\*\*", "$1");
        result = Regex.Replace(result, @"__([^_\n]+)__", "$1");
        result = Regex.Replace(result, @"(?<!\S)\*([^\*\n]+)\*(?!\S)", "$1");
        result = Regex.Replace(result, @"(?m)^#{1,6}\s+", string.Empty);
        result = Regex.Replace(result, @"(?m)^>\s?", string.Empty);
        result = Regex.Replace(result, @"(?m)^\s*\|?[\s:\-]+\|[\s\|:\-]*$\n?", string.Empty);
        result = Regex.Replace(result, @"(?m)^\s*\|\s*(.*?)\s*\|\s*$", "$1");
        result = Regex.Replace(result, @"\s*\|\s*", ", ");
        return result.Trim();
    }

    private sealed class ChatCompletionRequestDto
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("messages")]
        public List<ChatCompletionMessageDto> Messages { get; set; } = [];

        [JsonPropertyName("max_tokens")]
        public int? MaxTokens { get; set; }

        [JsonPropertyName("temperature")]
        public double? Temperature { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; }

        [JsonPropertyName("tools")]
        public List<ChatCompletionToolDto>? Tools { get; set; }

        [JsonPropertyName("tool_choice")]
        public string? ToolChoice { get; set; }
    }

    private sealed class ChatCompletionMessageDto
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [JsonPropertyName("tool_calls")]
        public List<ChatCompletionToolCallDto>? ToolCalls { get; set; }

        [JsonPropertyName("tool_call_id")]
        public string? ToolCallId { get; set; }
    }

    private sealed class ChatCompletionToolDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = "function";

        [JsonPropertyName("function")]
        public ChatCompletionToolFunctionDto Function { get; set; } = null!;
    }

    private sealed class ChatCompletionToolFunctionDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        [JsonPropertyName("parameters")]
        public object Parameters { get; set; } = new();
    }

    private sealed class ChatCompletionToolCallDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = "function";

        [JsonPropertyName("function")]
        public ChatCompletionToolCallFunctionDto? Function { get; set; }
    }

    private sealed class ChatCompletionToolCallFunctionDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("arguments")]
        public string? Arguments { get; set; }
    }

    private sealed class ChatCompletionResponseDto
    {
        [JsonPropertyName("choices")]
        public List<ChatCompletionChoiceDto>? Choices { get; set; }
    }

    private sealed class ChatCompletionChoiceDto
    {
        [JsonPropertyName("message")]
        public ChatCompletionResponseMessageDto? Message { get; set; }
    }

    private sealed class ChatCompletionResponseMessageDto
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [JsonPropertyName("tool_calls")]
        public List<ChatCompletionToolCallDto>? ToolCalls { get; set; }
    }
}
