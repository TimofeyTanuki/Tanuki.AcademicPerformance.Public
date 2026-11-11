using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tanuki.AcademicPerformance.WebAPI.Data;
using Tanuki.AcademicPerformance.WebAPI.Entities;
using Tanuki.AcademicPerformance.WebAPI.Extensions;
using Tanuki.AcademicPerformance.WebAPI.Models.Controllers.Schedules;

namespace Tanuki.AcademicPerformance.WebAPI.Controllers;

[ApiController, Route("api/schedules"), Authorize]
public sealed class Schedules(DatabaseContext databaseContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] uint? subjectId = null)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        IQueryable<RetakeSchedule> query = databaseContext.RetakeSchedules
            .AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.Retakes);

        if (user.Role != UserRole.Administrator)
        {
            List<uint> assignedSubjectIds = await databaseContext.AssignedSubjects
                .Where(a => a.UserId == user.Id)
                .Select(a => a.SubjectId)
                .ToListAsync();

            query = query.Where(s => assignedSubjectIds.Contains(s.SubjectId));
        }

        if (subjectId.HasValue)
            query = query.Where(x => x.SubjectId == subjectId.Value);

        List<ScheduleResponse> schedules = await query
            .OrderBy(x => x.Time)
            .Select(x => new ScheduleResponse
            {
                Id = x.Id,
                SubjectId = x.SubjectId,
                SubjectName = x.Subject.Name,
                Time = x.Time,
                Capacity = x.Capacity,
                EnrolledCount = x.Retakes.Count(r => r.Status != RetakeStatus.Cancelled && r.Status != RetakeStatus.Rejected),
                RemainingCapacity = Math.Max(0, x.Capacity - x.Retakes.Count(r => r.Status != RetakeStatus.Cancelled && r.Status != RetakeStatus.Rejected))
            })
            .ToListAsync();

        return Ok(schedules);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById([FromRoute] uint id)
    {
        RetakeSchedule? schedule = await databaseContext.RetakeSchedules
            .AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.Retakes)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (schedule is null)
            return NotFound(new { error = "Расписание пересдачи не найдено." });

        int enrolled = schedule.Retakes.Count(r => r.Status != RetakeStatus.Cancelled && r.Status != RetakeStatus.Rejected);

        return Ok(new ScheduleResponse
        {
            Id = schedule.Id,
            SubjectId = schedule.SubjectId,
            SubjectName = schedule.Subject.Name,
            Time = schedule.Time,
            Capacity = schedule.Capacity,
            EnrolledCount = enrolled,
            RemainingCapacity = Math.Max(0, schedule.Capacity - enrolled)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScheduleRequest request)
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

        RetakeSchedule schedule = new()
        {
            SubjectId = request.SubjectId,
            Time = request.Time,
            Capacity = request.Capacity
        };

        databaseContext.RetakeSchedules.Add(schedule);
        await databaseContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = schedule.Id }, new ScheduleResponse
        {
            Id = schedule.Id,
            SubjectId = schedule.SubjectId,
            Time = schedule.Time,
            Capacity = schedule.Capacity,
            EnrolledCount = 0,
            RemainingCapacity = schedule.Capacity
        });
    }

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update([FromRoute] uint id, [FromBody] UpdateScheduleRequest request)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        RetakeSchedule? schedule = await databaseContext.RetakeSchedules
            .Include(x => x.Retakes)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (schedule is null)
            return NotFound(new { error = "Расписание пересдачи не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == schedule.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        if (request.Time.HasValue)
            schedule.Time = request.Time.Value;

        if (request.Capacity.HasValue)
            schedule.Capacity = request.Capacity.Value;

        await databaseContext.SaveChangesAsync();

        int enrolled = schedule.Retakes.Count(r => r.Status != RetakeStatus.Cancelled && r.Status != RetakeStatus.Rejected);

        return Ok(new ScheduleResponse
        {
            Id = schedule.Id,
            SubjectId = schedule.SubjectId,
            Time = schedule.Time,
            Capacity = schedule.Capacity,
            EnrolledCount = enrolled,
            RemainingCapacity = Math.Max(0, schedule.Capacity - enrolled)
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete([FromRoute] uint id)
    {
        User? user = await this.GetAutorizedUser(databaseContext.Users.AsNoTracking());

        if (user is null)
            return Unauthorized();

        if (user.Role == UserRole.Student)
            return Forbid();

        RetakeSchedule? schedule = await databaseContext.RetakeSchedules.FirstOrDefaultAsync(x => x.Id == id);
        if (schedule is null)
            return NotFound(new { error = "Расписание пересдачи не найдено." });

        if (user.Role == UserRole.Teacher)
        {
            bool isAssigned = await databaseContext.AssignedSubjects
                .AnyAsync(x => x.UserId == user.Id && x.SubjectId == schedule.SubjectId);

            if (!isAssigned)
                return Forbid();
        }

        databaseContext.RetakeSchedules.Remove(schedule);
        await databaseContext.SaveChangesAsync();

        return NoContent();
    }
}
