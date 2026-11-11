using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Subjects;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/subjects"), Authorize]
public sealed class Subjects(DatabaseContext databaseContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        IQueryable<Subject> query = databaseContext.Subjects
            .AsNoTracking()
            .Include(x => x.AssignedSubjects)
                .ThenInclude(x => x.User);

        if (user.Role != UserRole.Administrator)
        {
            query = query.Where(s => s.AssignedSubjects.Any(a => a.UserId == user.Id));
        }

        List<SubjectResponse> subjects = await query
            .OrderBy(x => x.Name)
            .Select(x => new SubjectResponse
            {
                Id = x.Id,
                Name = x.Name,
                Teachers = x.AssignedSubjects
                    .Where(a => a.User.Role == UserRole.Teacher || a.User.Role == UserRole.Administrator)
                    .Select(a => new UserSummaryResponse
                    {
                        Id = a.User.Id,
                        Login = a.User.Login,
                        FirstName = a.User.FirstName,
                        LastName = a.User.LastName,
                        Role = a.User.Role.ToString()
                    })
                    .ToList(),
                Students = x.AssignedSubjects
                    .Where(a => a.User.Role == UserRole.Student && (user.Role != UserRole.Student || a.UserId == user.Id))
                    .Select(a => new UserSummaryResponse
                    {
                        Id = a.User.Id,
                        Login = a.User.Login,
                        FirstName = a.User.FirstName,
                        LastName = a.User.LastName,
                        Role = a.User.Role.ToString()
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(subjects);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById([FromRoute] uint id)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        Subject? subject = await databaseContext.Subjects
            .AsNoTracking()
            .Include(x => x.AssignedSubjects)
                .ThenInclude(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (subject is null)
            return NotFound(new { error = "Дисциплина не найдена." });

        if (user.Role != UserRole.Administrator && !subject.AssignedSubjects.Any(a => a.UserId == user.Id))
        {
            return Forbid();
        }

        return Ok(new SubjectResponse
        {
            Id = subject.Id,
            Name = subject.Name,
            Teachers = subject.AssignedSubjects
                .Where(a => a.User.Role == UserRole.Teacher || a.User.Role == UserRole.Administrator)
                .Select(a => new UserSummaryResponse
                {
                    Id = a.User.Id,
                    Login = a.User.Login,
                    FirstName = a.User.FirstName,
                    LastName = a.User.LastName,
                    Role = a.User.Role.ToString()
                })
                .ToList(),
            Students = subject.AssignedSubjects
                .Where(a => a.User.Role == UserRole.Student && (user.Role != UserRole.Student || a.UserId == user.Id))
                .Select(a => new UserSummaryResponse
                {
                    Id = a.User.Id,
                    Login = a.User.Login,
                    FirstName = a.User.FirstName,
                    LastName = a.User.LastName,
                    Role = a.User.Role.ToString()
                })
                .ToList()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubjectRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        Subject subject = new()
        {
            Name = request.Name.Trim()
        };

        databaseContext.Subjects.Add(subject);
        await databaseContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = subject.Id }, new SubjectResponse
        {
            Id = subject.Id,
            Name = subject.Name
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update([FromRoute] uint id, [FromBody] UpdateSubjectRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        Subject? subject = await databaseContext.Subjects.FirstOrDefaultAsync(x => x.Id == id);

        if (subject is null)
            return NotFound(new { error = "Дисциплина не найдена." });

        subject.Name = request.Name.Trim();
        await databaseContext.SaveChangesAsync();

        return Ok(new SubjectResponse
        {
            Id = subject.Id,
            Name = subject.Name
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete([FromRoute] uint id)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        Subject? subject = await databaseContext.Subjects.FirstOrDefaultAsync(x => x.Id == id);

        if (subject is null)
            return NotFound(new { error = "Дисциплина не найдена." });

        databaseContext.Subjects.Remove(subject);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id:int}/teachers")]
    public async Task<IActionResult> AssignTeacher([FromRoute] uint id, [FromBody] AssignTeacherRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        Subject? subject = await databaseContext.Subjects.FirstOrDefaultAsync(x => x.Id == id);
        if (subject is null)
            return NotFound(new { error = "Дисциплина не найдена." });

        User? teacher = await databaseContext.Users.FirstOrDefaultAsync(x => x.Id == request.TeacherId);
        if (teacher is null)
            return NotFound(new { error = "Преподаватель не найден." });

        if (teacher.Role != UserRole.Teacher && teacher.Role != UserRole.Administrator)
            return BadRequest(new { error = "Пользователь не имеет роли преподавателя или администратора." });

        bool alreadyAssigned = await databaseContext.AssignedSubjects
            .AnyAsync(x => x.SubjectId == id && x.UserId == request.TeacherId);

        if (alreadyAssigned)
            return Conflict(new { error = "Преподаватель уже назначен на эту дисциплину." });

        AssignedSubject assignment = new()
        {
            SubjectId = id,
            UserId = request.TeacherId
        };

        databaseContext.AssignedSubjects.Add(assignment);
        await databaseContext.SaveChangesAsync();

        return Ok(new { message = "Преподаватель успешно назначен." });
    }

    [HttpDelete("{id:int}/teachers/{teacherId:int}")]
    public async Task<IActionResult> UnassignTeacher([FromRoute] uint id, [FromRoute] uint teacherId)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        AssignedSubject? assignment = await databaseContext.AssignedSubjects
            .FirstOrDefaultAsync(x => x.SubjectId == id && x.UserId == teacherId);

        if (assignment is null)
            return NotFound(new { error = "Связь преподавателя и дисциплины не найдена." });

        databaseContext.AssignedSubjects.Remove(assignment);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("{id:int}/students")]
    public async Task<IActionResult> AssignStudent([FromRoute] uint id, [FromBody] AssignUserSubjectRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        Subject? subject = await databaseContext.Subjects.FirstOrDefaultAsync(x => x.Id == id);
        if (subject is null)
            return NotFound(new { error = "Дисциплина не найдена." });

        User? student = await databaseContext.Users.FirstOrDefaultAsync(x => x.Id == request.UserId);
        if (student is null)
            return NotFound(new { error = "Студент не найден." });

        bool alreadyAssigned = await databaseContext.AssignedSubjects
            .AnyAsync(x => x.SubjectId == id && x.UserId == request.UserId);

        if (alreadyAssigned)
            return Conflict(new { error = "Студент уже привязан к этой дисциплине." });

        AssignedSubject assignment = new()
        {
            SubjectId = id,
            UserId = request.UserId
        };

        databaseContext.AssignedSubjects.Add(assignment);
        await databaseContext.SaveChangesAsync();

        return Ok(new { message = "Студент успешно привязан к дисциплине." });
    }

    [HttpDelete("{id:int}/students/{studentId:int}")]
    public async Task<IActionResult> UnassignStudent([FromRoute] uint id, [FromRoute] uint studentId)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role != UserRole.Administrator)
            return Forbid();

        AssignedSubject? assignment = await databaseContext.AssignedSubjects
            .FirstOrDefaultAsync(x => x.SubjectId == id && x.UserId == studentId);

        if (assignment is null)
            return NotFound(new { error = "Связь студента и дисциплины не найдена." });

        databaseContext.AssignedSubjects.Remove(assignment);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }
}
