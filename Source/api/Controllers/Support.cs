using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Support;
using Tanuki.AcademicPerformance.WebAPI.Providers;
using Tanuki.AcademicPerformance.WebAPI.Services;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/support"), Authorize]
public sealed class Support(
    DatabaseContext databaseContext,
    ILlmChatService llmChatService,
    AppSettings appSettings
) : ControllerBase
{
    private const int MaxHistoryMessages = 30;
    private const int MaxUserMessageLength = 256;

    [HttpGet("chat")]
    public async Task<IActionResult> GetHistory()
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        List<SupportChatMessage> recentMessages = await databaseContext.SupportChatMessages
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.Id)
            .Take(MaxHistoryMessages)
            .ToListAsync(HttpContext.RequestAborted);

        recentMessages.Reverse();

        List<SupportChatMessageResponse> result = [.. recentMessages
            .Select(x => new SupportChatMessageResponse
            {
                Id = x.Id,
                SenderId = x.SenderId,
                IsAssistant = x.SenderId is null,
                Text = x.Text,
                CreatedAt = x.CreatedAt
            })];

        return Ok(result);
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] SupportChatRequest request)
    {
        if (request is null)
            return BadRequest();

        string userText = request.Text.Trim();
        if (string.IsNullOrEmpty(userText) || userText.Length > MaxUserMessageLength)
            return BadRequest();

        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        SupportChatMessage? lastMessage = await databaseContext.SupportChatMessages
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (lastMessage is not null && lastMessage.SenderId == user.Id)
        {
            int timeoutSeconds = appSettings.Llm.TimeoutSeconds > 0 ? appSettings.Llm.TimeoutSeconds : 60;
            if (DateTime.UtcNow - lastMessage.CreatedAt < TimeSpan.FromSeconds(timeoutSeconds))
            {
                return Conflict(new { error = "Дождитесь ответа на предыдущее сообщение." });
            }
        }

        List<SupportChatMessage> recentMessages = await databaseContext.SupportChatMessages
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.Id)
            .Take(MaxHistoryMessages - 1)
            .ToListAsync(HttpContext.RequestAborted);

        recentMessages.Reverse();

        SupportChatMessage userMessage = new()
        {
            UserId = user.Id,
            SenderId = user.Id,
            Text = userText,
            CreatedAt = DateTime.UtcNow
        };

        databaseContext.SupportChatMessages.Add(userMessage);
        await databaseContext.SaveChangesAsync(HttpContext.RequestAborted);

        List<LlmChatMessage> llmHistory = new(recentMessages.Count + 1);
        foreach (SupportChatMessage message in recentMessages)
        {
            llmHistory.Add(new LlmChatMessage(
                message.SenderId.HasValue ? "user" : "assistant",
                message.Text
            ));
        }

        llmHistory.Add(new LlmChatMessage("user", userText));

        IReadOnlyList<LlmTool> tools =
        [
            new LlmTool(
                Name: "get_user_debts",
                Description: "Получить список всех академических задолженностей (долгов) текущего пользователя из базы данных.",
                Parameters: new
                {
                    type = "object",
                    properties = new { },
                    required = Array.Empty<string>()
                },
                ExecuteAsync: (_, ct) => GetUserDebtsJsonAsync(user, ct)
            )
        ];

        string roleLabel = user.Role switch
        {
            UserRole.Administrator => "Администратор",
            UserRole.Teacher => "Преподаватель",
            _ => "Студент"
        };
        string userContext = $"Контекст текущего пользователя: роль — {roleLabel}.";

        string assistantText;
        try
        {
            assistantText = await llmChatService.CompleteChatAsync(llmHistory, tools, userContext, HttpContext.RequestAborted);
        }
        catch (LlmUnavailableException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }

        if (assistantText.Length > SupportChatMessage.MaxLength)
            assistantText = assistantText[..SupportChatMessage.MaxLength];

        SupportChatMessage assistantMessage = new()
        {
            UserId = user.Id,
            SenderId = null,
            Text = assistantText,
            CreatedAt = DateTime.UtcNow
        };

        databaseContext.SupportChatMessages.Add(assistantMessage);
        await databaseContext.SaveChangesAsync(HttpContext.RequestAborted);

        return Ok(new SupportChatResponse { Response = assistantText });
    }

    private async Task<string> GetUserDebtsJsonAsync(User currentUser, CancellationToken cancellationToken)
    {
        IQueryable<Lesson> query = databaseContext.Lessons
            .AsNoTracking()
            .Where(x => x.IsDebtful)
            .Include(x => x.Subject)
            .Include(x => x.Grades)
                .ThenInclude(x => x.Student);

        if (currentUser.Role == UserRole.Student)
        {
            List<uint> studentSubjectIds = await databaseContext.AssignedSubjects
                .AsNoTracking()
                .Where(x => x.UserId == currentUser.Id)
                .Select(x => x.SubjectId)
                .ToListAsync(cancellationToken);

            query = query.Where(l =>
                studentSubjectIds.Contains(l.SubjectId) &&
                (!l.Grades.Any(g => g.StudentId == currentUser.Id) ||
                 l.Grades.Any(g => g.StudentId == currentUser.Id && g.Value < 3))
            );

            List<Lesson> lessons = await query
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            var debts = lessons.Select(l =>
            {
                Grade? grade = l.Grades.FirstOrDefault(g => g.StudentId == currentUser.Id);
                return new
                {
                    lessonId = l.Id,
                    subject = l.Subject.Name ?? $"Предмет #{l.SubjectId}",
                    date = l.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    grade = grade?.Value
                };
            }).ToList();

            return JsonSerializer.Serialize(new
            {
                role = "student",
                count = debts.Count,
                debts
            });
        }
        else
        {
            if (currentUser.Role == UserRole.Teacher)
            {
                List<uint> teacherSubjectIds = await databaseContext.AssignedSubjects
                    .AsNoTracking()
                    .Where(x => x.UserId == currentUser.Id)
                    .Select(x => x.SubjectId)
                    .ToListAsync(cancellationToken);

                query = query.Where(l => teacherSubjectIds.Contains(l.SubjectId));
            }

            List<Lesson> lessons = await query
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            var debts = lessons
                .SelectMany(l => l.Grades
                    .Where(g => g.Value < 3)
                    .Select(g => new
                    {
                        lessonId = l.Id,
                        subject = l.Subject.Name ?? $"Предмет #{l.SubjectId}",
                        student = $"{g.Student.LastName} {g.Student.FirstName}".Trim(),
                        date = l.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                        grade = g.Value
                    }))
                .Take(50)
                .ToList();

            return JsonSerializer.Serialize(new
            {
                role = currentUser.Role.ToString().ToLowerInvariant(),
                count = debts.Count,
                debts
            });
        }
    }
}
