using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Lessons;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/lessons"), Authorize]
public sealed class Lessons(DatabaseContext databaseContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] uint? subjectId = null)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        IQueryable<Lesson> query = databaseContext.Lessons
            .AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.Grades)
                .ThenInclude(x => x.Student);

        if (user.Role == UserRole.Teacher)
        {
            List<uint> assignedSubjectIds = await databaseContext.AssignedSubjects
                .Where(a => a.UserId == user.Id)
                .Select(a => a.SubjectId)
                .ToListAsync();

            query = query.Where(l => assignedSubjectIds.Contains(l.SubjectId));
        }
        else if (user.Role == UserRole.Student)
        {
            List<uint> enrolledSubjectIds = await databaseContext.AssignedSubjects
                .Where(a => a.UserId == user.Id)
                .Select(a => a.SubjectId)
                .ToListAsync();

            query = query.Where(l => enrolledSubjectIds.Contains(l.SubjectId));
        }

        if (subjectId.HasValue)
            query = query.Where(x => x.SubjectId == subjectId.Value);

        List<LessonResponse> lessons = await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new LessonResponse
            {
                Id = x.Id,
                SubjectId = x.SubjectId,
                SubjectName = x.Subject.Name,
                IsDebtful = x.IsDebtful,
                CreatedAt = x.CreatedAt,
                Grades = x.Grades
                    .Where(g => user.Role != UserRole.Student || g.StudentId == user.Id)
                    .Select(g => new GradeResponse
                    {
                        StudentId = g.StudentId,
                        StudentName = $"{g.Student.LastName} {g.Student.FirstName}".Trim(),
                        Value = g.Value
                    }).ToList()
            })
            .ToListAsync();

        return Ok(lessons);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById([FromRoute] ulong id)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        Lesson? lesson = await databaseContext.Lessons
            .AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.Grades)
                .ThenInclude(x => x.Student)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lesson is null)
            return NotFound(new { error = "Занятие не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(a => a.UserId == user.Id && a.SubjectId == lesson.SubjectId);

            if (!isAssigned)
                return Forbid();
        }
        else if (user.Role == UserRole.Student)
        {
            bool isEnrolled = await databaseContext.AssignedSubjects
                .AnyAsync(a => a.UserId == user.Id && a.SubjectId == lesson.SubjectId);

            if (!isEnrolled)
                return Forbid();
        }

        return Ok(new LessonResponse
        {
            Id = lesson.Id,
            SubjectId = lesson.SubjectId,
            SubjectName = lesson.Subject.Name,
            IsDebtful = lesson.IsDebtful,
            CreatedAt = lesson.CreatedAt,
            Grades = [.. lesson.Grades
                .Where(g => user.Role != UserRole.Student || g.StudentId == user.Id)
                .Select(g => new GradeResponse
                {
                    StudentId = g.StudentId,
                    StudentName = $"{g.Student.LastName} {g.Student.FirstName}".Trim(),
                    Value = g.Value
                })]
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLessonRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == request.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        bool subjectExists = await databaseContext.Subjects.AnyAsync(x => x.Id == request.SubjectId);
        if (!subjectExists)
            return NotFound(new { error = "Дисциплина не найдена." });

        Lesson lesson = new()
        {
            SubjectId = request.SubjectId,
            IsDebtful = request.IsDebtful,
            CreatedAt = request.CreatedAt ?? DateTime.UtcNow
        };

        databaseContext.Lessons.Add(lesson);
        await databaseContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = lesson.Id }, new LessonResponse
        {
            Id = lesson.Id,
            SubjectId = lesson.SubjectId,
            IsDebtful = lesson.IsDebtful,
            CreatedAt = lesson.CreatedAt
        });
    }

    [HttpPatch("{id:long}")]
    public async Task<IActionResult> Update([FromRoute] ulong id, [FromBody] UpdateLessonRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        Lesson? lesson = await databaseContext.Lessons.FirstOrDefaultAsync(x => x.Id == id);
        if (lesson is null)
            return NotFound(new { error = "Занятие не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == lesson.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        lesson.IsDebtful = request.IsDebtful;
        await databaseContext.SaveChangesAsync();

        return Ok(new LessonResponse
        {
            Id = lesson.Id,
            SubjectId = lesson.SubjectId,
            IsDebtful = lesson.IsDebtful,
            CreatedAt = lesson.CreatedAt
        });
    }

    [HttpPut("{id:long}/grades")]
    public async Task<IActionResult> SetGrade([FromRoute] ulong id, [FromBody] SetGradeRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        Lesson? lesson = await databaseContext.Lessons.FirstOrDefaultAsync(x => x.Id == id);
        if (lesson is null)
            return NotFound(new { error = "Занятие не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == lesson.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        User? student = await databaseContext.Users.FirstOrDefaultAsync(x => x.Id == request.StudentId);
        if (student is null)
            return NotFound(new { error = "Студент не найден." });

        Grade? grade = await databaseContext.Grades
            .FirstOrDefaultAsync(x => x.LessonId == id && x.StudentId == request.StudentId);

        if (grade is null)
        {
            grade = new Grade
            {
                LessonId = id,
                StudentId = request.StudentId,
                Value = request.Value
            };
            databaseContext.Grades.Add(grade);
        }
        else
        {
            grade.Value = request.Value;
        }

        await databaseContext.SaveChangesAsync();

        return Ok(new GradeResponse
        {
            StudentId = student.Id,
            StudentName = $"{student.LastName} {student.FirstName}".Trim(),
            Value = grade.Value
        });
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete([FromRoute] ulong id)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        Lesson? lesson = await databaseContext.Lessons
            .Include(x => x.Grades)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lesson is null)
            return NotFound(new { error = "Занятие не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == lesson.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        databaseContext.Lessons.Remove(lesson);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }
}
