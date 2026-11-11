using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("retake_schedules"), PrimaryKey(nameof(Id))]
public sealed class RetakeSchedule
{
    [Column("id"), Required, Key]
    public uint Id { get; set; }

    [Column("subject_id"), ForeignKey(nameof(Subject)), Required]
    public uint SubjectId { get; set; }

    [Column("time"), Required]
    public DateTime Time { get; set; }

    [Column("capacity"), Required]
    public ushort Capacity { get; set; }

    public Subject Subject { get; set; } = null!;
    public ICollection<Retake> Retakes { get; set; } = [];
}
