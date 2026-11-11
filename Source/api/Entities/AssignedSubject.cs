using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IndexAttribute = Microsoft.EntityFrameworkCore.IndexAttribute;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("assigned_subjects"), Index(nameof(UserId), nameof(SubjectId), IsUnique = true)]
public sealed class AssignedSubject
{
    [Column("user_id"), ForeignKey(nameof(User)), Required]
    public uint UserId { get; set; }

    [Column("subject_id"), ForeignKey(nameof(Subject)), Required]
    public uint SubjectId { get; set; }

    public User User { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
}
