using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tanuki.AcademicPerformance.WebAPI.API;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Debts;
using Tanuki.AcademicPerformance.WebAPI.Models.Services;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/debts"), Authorize]
public sealed class Debts(
    DatabaseContext databaseContext,
    IEmailPublisher emailPublisher,
    ILogger<Debts> logger
) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetDebts([FromQuery] uint? subjectId = null, [FromQuery] byte? status = null)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        IQueryable<Lesson> query = databaseContext.Lessons
            .AsNoTracking()
            .Where(x => x.IsDebtful)
            .Include(x => x.Subject)
            .Include(x => x.Grades)
                .ThenInclude(x => x.Student);

        if (subjectId.HasValue)
            query = query.Where(x => x.SubjectId == subjectId.Value);

        if (currentUser.Role == UserRole.Student)
        {
            List<uint> studentSubjectIds = await databaseContext.AssignedSubjects
                .Where(x => x.UserId == currentUser.Id)
                .Select(x => x.SubjectId)
                .ToListAsync();

            query = query.Where(l =>
                studentSubjectIds.Contains(l.SubjectId) &&
                (!l.Grades.Any(g => g.StudentId == currentUser.Id) ||
                 l.Grades.Any(g => g.StudentId == currentUser.Id && g.Value < 3))
            );
        }
        else if (currentUser.Role == UserRole.Teacher)
        {

            List<uint> teacherSubjectIds = await databaseContext.AssignedSubjects
                .Where(x => x.UserId == currentUser.Id)
                .Select(x => x.SubjectId)
                .ToListAsync();

            query = query.Where(l => teacherSubjectIds.Contains(l.SubjectId));
        }

        List<Lesson> lessons = await query.ToListAsync();
        List<DebtResponse> debts = [];

        foreach (Lesson lesson in lessons)
        {
            if (currentUser.Role == UserRole.Student)
            {
                Grade? grade = lesson.Grades.FirstOrDefault(g => g.StudentId == currentUser.Id);
                byte debtStatus = (byte)(grade is not null && grade.Value >= 3 ? 1 : 0);

                if (!status.HasValue || status.Value == debtStatus)
                {
                    debts.Add(new DebtResponse
                    {
                        Id = lesson.Id,
                        SubjectId = lesson.SubjectId,
                        SubjectName = lesson.Subject.Name,
                        StudentId = currentUser.Id,
                        StudentName = $"{currentUser.LastName} {currentUser.FirstName}".Trim(),
                        CurrentGrade = grade?.Value,
                        CreatedAt = lesson.CreatedAt,
                        Status = debtStatus
                    });
                }
            }
            else
            {
                foreach (Grade grade in lesson.Grades.Where(g => g.Value < 3))
                {
                    byte debtStatus = 0;
                    if (!status.HasValue || status.Value == debtStatus)
                    {
                        debts.Add(new DebtResponse
                        {
                            Id = lesson.Id,
                            SubjectId = lesson.SubjectId,
                            SubjectName = lesson.Subject.Name,
                            StudentId = grade.StudentId,
                            StudentName = $"{grade.Student.LastName} {grade.Student.FirstName}".Trim(),
                            CurrentGrade = grade.Value,
                            CreatedAt = lesson.CreatedAt,
                            Status = debtStatus
                        });
                    }
                }
            }
        }

        return Ok(new { debts });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetDebtById([FromRoute] ulong id)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        Lesson? lesson = await databaseContext.Lessons
            .AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.Grades)
                .ThenInclude(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsDebtful);

        if (lesson is null)
            return NotFound(new { error = "Задолженность не найдена." });

        if (currentUser.Role == UserRole.Student)
        {
            Grade? grade = lesson.Grades.FirstOrDefault(g => g.StudentId == currentUser.Id);
            byte debtStatus = (byte)(grade is not null && grade.Value >= 3 ? 1 : 0);

            return Ok(new DebtResponse
            {
                Id = lesson.Id,
                SubjectId = lesson.SubjectId,
                SubjectName = lesson.Subject.Name,
                StudentId = currentUser.Id,
                StudentName = $"{currentUser.LastName} {currentUser.FirstName}".Trim(),
                CurrentGrade = grade?.Value,
                CreatedAt = lesson.CreatedAt,
                Status = debtStatus
            });
        }

        if (currentUser.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == currentUser.Id && x.SubjectId == lesson.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        return Ok(new
        {
            id = lesson.Id,
            subjectId = lesson.SubjectId,
            subjectName = lesson.Subject.Name,
            createdAt = lesson.CreatedAt,
            status = (byte)0
        });
    }

    [HttpPost("retakes")]
    public async Task<IActionResult> CreateRetake([FromBody] CreateRetakeRequest request)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        Lesson? lesson = await databaseContext.Lessons
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.DebtId && x.IsDebtful);

        if (lesson is null)
            return StatusCode(403, new { error = "Задолженность не существует или нет доступа." });

        RetakeSchedule? schedule = await databaseContext.RetakeSchedules
            .Include(x => x.Subject)
            .Include(x => x.Retakes)
            .FirstOrDefaultAsync(x => x.Id == request.ScheduleId);

        if (schedule is null)
            return NotFound(new { error = "Место в расписании не существует." });

        if (schedule.SubjectId != lesson.SubjectId)
            return BadRequest(new { error = "Выбранное расписание не относится к предмету данной задолженности." });

        int activeEnrolled = schedule.Retakes.Count(r => r.Status != RetakeStatus.Cancelled && r.Status != RetakeStatus.Rejected);
        if (activeEnrolled >= schedule.Capacity)
            return NotFound(new { error = "Место в расписании уже занято." });

        bool alreadyEnrolled = await databaseContext.Retakes.AnyAsync(x =>
            x.UserId == currentUser.Id &&
            x.ScheduleId == request.ScheduleId &&
            x.Status != RetakeStatus.Cancelled &&
            x.Status != RetakeStatus.Rejected
        );

        if (alreadyEnrolled)
            return Conflict(new { error = "Заявка на сдачу долга в это время уже существует." });

        string? studentComment = !string.IsNullOrWhiteSpace(request.StudentComment)
            ? request.StudentComment
            : request.Comment;

        Retake retake = new()
        {
            UserId = currentUser.Id,
            ScheduleId = request.ScheduleId,
            CreatedAt = DateTime.UtcNow,
            Status = RetakeStatus.Pending,
            StudentComment = studentComment,
            TeacherComment = null
        };

        databaseContext.Retakes.Add(retake);
        await databaseContext.SaveChangesAsync();

        try
        {
            string studentDisplayName = $"{currentUser.LastName} {currentUser.FirstName}".Trim();
            if (string.IsNullOrWhiteSpace(studentDisplayName))
                studentDisplayName = currentUser.Login;

            string lessonDateFormatted = lesson.CreatedAt.ToString("dd.MM.yyyy HH:mm");
            string retakeTimeFormatted = schedule.Time.ToString("dd.MM.yyyy HH:mm");

            List<string> teacherLogins = await databaseContext.AssignedSubjects
                .Where(x => x.SubjectId == schedule.SubjectId && x.User.Role == UserRole.Teacher)
                .Select(x => x.User.Login)
                .Distinct()
                .ToListAsync();

            foreach (string teacherLogin in teacherLogins)
            {
                await emailPublisher.PublishAsync(new EmailMessage
                {
                    To = teacherLogin,
                    Subject = $"Новая запись на пересдачу: {schedule.Subject.Name}",
                    Body = $"""
                        <p>Здравствуйте!</p>
                        <p>Студент записался на пересдачу задолженности:</p>
                        <ul>
                            <li><b>Студент:</b> {studentDisplayName}</li>
                            <li><b>Почта студента:</b> {currentUser.Login}</li>
                            <li><b>Предмет:</b> {schedule.Subject.Name}</li>
                            <li><b>Занятие (задание):</b> {lessonDateFormatted}</li>
                            <li><b>Время пересдачи:</b> {retakeTimeFormatted}</li>
                        </ul>
                        {(!string.IsNullOrWhiteSpace(studentComment) ? $"<p><b>Комментарий студента:</b> {studentComment}</p>" : "")}
                        """
                });
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось поставить email уведомление в очередь RabbitMQ.");
        }

        return StatusCode(201, new CreateRetakeResponse
        {
            RequestId = retake.Id,
            Status = (byte)retake.Status
        });
    }

    [HttpGet("retakes")]
    public async Task<IActionResult> GetRetakes([FromQuery] uint? scheduleId = null, [FromQuery] RetakeStatus? status = null)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        IQueryable<Retake> query = databaseContext.Retakes
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Schedule)
                .ThenInclude(s => s.Subject);

        if (scheduleId.HasValue)
            query = query.Where(x => x.ScheduleId == scheduleId.Value);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        if (currentUser.Role == UserRole.Student)
        {
            query = query.Where(x => x.UserId == currentUser.Id);
        }
        else if (currentUser.Role == UserRole.Teacher)
        {
            List<uint> teacherSubjectIds = await databaseContext.AssignedSubjects
                .Where(x => x.UserId == currentUser.Id)
                .Select(x => x.SubjectId)
                .ToListAsync();

            query = query.Where(x => teacherSubjectIds.Contains(x.Schedule.SubjectId));
        }

        List<RetakeResponse> retakes = await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new RetakeResponse
            {
                Id = x.Id,
                UserId = x.UserId,
                UserName = $"{x.User.LastName} {x.User.FirstName}".Trim(),
                UserEmail = x.User.Login,
                ScheduleId = x.ScheduleId,
                SubjectId = x.Schedule.SubjectId,
                SubjectName = x.Schedule.Subject.Name,
                ScheduleTime = x.Schedule.Time,
                CreatedAt = x.CreatedAt,
                Status = (byte)x.Status,
                StatusText = x.Status.ToString(),
                StudentComment = x.StudentComment,
                TeacherComment = x.TeacherComment,
                Comment = x.StudentComment ?? x.TeacherComment
            })
            .ToListAsync();

        return Ok(retakes);
    }

    [HttpPatch("retakes/{id:int}/status")]
    public async Task<IActionResult> UpdateRetakeStatus([FromRoute] uint id, [FromBody] UpdateRetakeStatusRequest request)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        if (currentUser.Role == UserRole.Student)
            return Forbid();

        Retake? retake = await databaseContext.Retakes
            .Include(x => x.User)
            .Include(x => x.Schedule)
                .ThenInclude(s => s.Subject)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (retake is null)
            return NotFound(new { error = "Заявка на пересдачу не найдена." });

        if (currentUser.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == currentUser.Id && x.SubjectId == retake.Schedule.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        retake.Status = request.Status;
        string? teacherComment = !string.IsNullOrWhiteSpace(request.TeacherComment)
            ? request.TeacherComment
            : request.Comment;

        if (!string.IsNullOrWhiteSpace(teacherComment))
            retake.TeacherComment = teacherComment;

        await databaseContext.SaveChangesAsync();

        try
        {
            string statusDescription = request.Status switch
            {
                RetakeStatus.Approved => "подтверждена",
                RetakeStatus.Rejected => "отклонена",
                RetakeStatus.Cancelled => "отменена",
                _ => request.Status.ToString()
            };

            await emailPublisher.PublishAsync(new EmailMessage
            {
                To = retake.User.Login,
                Subject = $"Статус записи на пересдачу: {statusDescription}",
                Body = $"""
                    <p>Здравствуйте, {retake.User.FirstName}!</p>
                    <p>Статус вашей заявки на пересдачу по предмету <b>{retake.Schedule.Subject.Name}</b> (дата пересдачи: <b>{retake.Schedule.Time:dd.MM.yyyy HH:mm}</b>) изменён на: <b>{statusDescription}</b>.</p>
                    {(!string.IsNullOrEmpty(teacherComment) ? $"<p><b>Комментарий преподавателя:</b> {teacherComment}</p>" : "")}
                    """
            });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось поставить email уведомление в очередь RabbitMQ.");
        }

        return Ok(new
        {
            id = retake.Id,
            status = (byte)retake.Status,
            statusText = retake.Status.ToString()
        });
    }

    [HttpDelete("retakes/{id:int}")]
    public async Task<IActionResult> CancelRetake([FromRoute] uint id)
    {
        User? currentUser = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (currentUser is null)
            return Unauthorized();

        Retake? retake = await databaseContext.Retakes
            .Include(x => x.User)
            .Include(x => x.Schedule)
                .ThenInclude(s => s.Subject)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (retake is null)
            return NotFound(new { error = "Заявка на пересдачу не найдена." });

        if (currentUser.Role == UserRole.Student && retake.UserId != currentUser.Id)
            return Forbid();

        if (currentUser.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == currentUser.Id && x.SubjectId == retake.Schedule.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        if (retake.Status == RetakeStatus.Cancelled)
            return StatusCode(410, new { error = "Заявка уже отменена." });

        if (currentUser.Role == UserRole.Student && retake.Schedule.Time - DateTime.UtcNow < TimeSpan.FromHours(24))
            return StatusCode(423, new { error = "Запрещено отменять запись менее, чем за 24 часа до назначенного времени." });

        retake.Status = RetakeStatus.Cancelled;
        await databaseContext.SaveChangesAsync();

        try
        {
            string studentDisplayName = $"{retake.User.LastName} {retake.User.FirstName}".Trim();
            if (string.IsNullOrWhiteSpace(studentDisplayName))
                studentDisplayName = retake.User.Login;

            List<string> teacherLogins = await databaseContext.AssignedSubjects
                .Where(x => x.SubjectId == retake.Schedule.SubjectId && x.User.Role == UserRole.Teacher)
                .Select(x => x.User.Login)
                .Distinct()
                .ToListAsync();

            string initiatorInfo = currentUser.Role == UserRole.Student
                ? "студентом"
                : (currentUser.Role == UserRole.Teacher ? "преподавателем" : "администратором");

            foreach (string teacherLogin in teacherLogins)
            {
                await emailPublisher.PublishAsync(new EmailMessage
                {
                    To = teacherLogin,
                    Subject = $"Отмена записи на пересдачу: {retake.Schedule.Subject.Name}",
                    Body = $"""
                        <p>Здравствуйте!</p>
                        <p>Запись на пересдачу была отменена ({initiatorInfo}):</p>
                        <ul>
                            <li><b>Студент:</b> {studentDisplayName}</li>
                            <li><b>Почта студента:</b> {retake.User.Login}</li>
                            <li><b>Предмет:</b> {retake.Schedule.Subject.Name}</li>
                            <li><b>Время пересдачи:</b> {retake.Schedule.Time:dd.MM.yyyy HH:mm}</li>
                        </ul>
                        """
                });
            }

            if (currentUser.Role != UserRole.Student)
            {
                await emailPublisher.PublishAsync(new EmailMessage
                {
                    To = retake.User.Login,
                    Subject = "Статус записи на пересдачу: отменена",
                    Body = $"""
                        <p>Здравствуйте, {retake.User.FirstName}!</p>
                        <p>Ваша запись на пересдачу по предмету <b>{retake.Schedule.Subject.Name}</b> на дату <b>{retake.Schedule.Time:dd.MM.yyyy HH:mm}</b> была отменена преподавателем или администратором.</p>
                        """
                });
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось поставить email уведомление в очередь RabbitMQ.");
        }

        return NoContent();
    }
}
