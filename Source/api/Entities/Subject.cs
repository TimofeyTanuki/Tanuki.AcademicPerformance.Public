using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("subjects"), PrimaryKey(nameof(Id))]
public sealed class Subject
{
    [Column("id"), Required, Key]
    public uint Id { get; set; }

    [Column("name"), StringLength(128)]
    public string? Name { get; set; }

    public ICollection<AssignedSubject> AssignedSubjects { get; set; } = [];
    public ICollection<Lesson> Lessons { get; set; } = [];
    public ICollection<RetakeSchedule> RetakeSchedules { get; set; } = [];
}
