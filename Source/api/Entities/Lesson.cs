using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("lessons"), PrimaryKey(nameof(Id))]
public sealed class Lesson
{
    [Column("id"), Required, Key]
    public ulong Id { get; set; }

    [Column("subject_id"), ForeignKey(nameof(Subject)), Required]
    public uint SubjectId { get; set; }

    [Column("is_debtful"), Required]
    public bool IsDebtful { get; set; }

    [Column("created_at"), Required]
    public DateTime CreatedAt { get; set; }

    public Subject Subject { get; set; } = null!;
    public ICollection<Grade> Grades { get; set; } = [];
}
