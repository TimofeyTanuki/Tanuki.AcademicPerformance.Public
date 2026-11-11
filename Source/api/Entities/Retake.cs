using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("retakes"), PrimaryKey(nameof(Id))]
public sealed class Retake
{
    [Column("id"), Required, Key]
    public uint Id { get; set; }

    [Column("user_id"), ForeignKey(nameof(User)), Required]
    public uint UserId { get; set; }

    [Column("schedule_id"), ForeignKey(nameof(Schedule)), Required]
    public uint ScheduleId { get; set; }

    [Column("created_at"), Required]
    public DateTime CreatedAt { get; set; }

    [Column("status"), Required]
    public RetakeStatus Status { get; set; } = RetakeStatus.Pending;

    [Column("student_comment"), StringLength(256)]
    public string? StudentComment { get; set; }

    [Column("teacher_comment"), StringLength(256)]
    public string? TeacherComment { get; set; }

    public User User { get; set; } = null!;
    public RetakeSchedule Schedule { get; set; } = null!;
}
