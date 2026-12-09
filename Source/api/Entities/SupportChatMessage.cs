using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IndexAttribute = Microsoft.EntityFrameworkCore.IndexAttribute;

namespace Tanuki.AcademicPerformance.WebAPI.Entities;

[Table("support_chat_messages"), PrimaryKey(nameof(Id)), Index(nameof(UserId), nameof(Id))]
public sealed class SupportChatMessage
{
    public const int MaxLength = 4096;

    [Column("id"), Required, Key]
    public ulong Id { get; set; }

    [Column("user_id"), ForeignKey(nameof(User)), Required]
    public uint UserId { get; set; }

    [Column("sender_id"), ForeignKey(nameof(Sender))]
    public uint? SenderId { get; set; }

    [Column("text"), Required, StringLength(MaxLength)]
    public string Text { get; set; } = null!;

    [Column("created_at"), Required]
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public User? Sender { get; set; }
}
