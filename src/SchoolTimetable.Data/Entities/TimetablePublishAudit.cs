using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolTimetable.Data.Entities;

[Table("timetable_publish_audit")]
public class TimetablePublishAudit
{
    [Key]
    [Column("audit_id")]
    public int AuditId { get; set; }

    [Column("timetable_id")]
    public int TimetableId { get; set; }

    [Column("term_id")]
    public int TermId { get; set; }

    [Column("action_type")]
    [MaxLength(20)]
    public string ActionType { get; set; } = null!;

    [Column("action_by")]
    public int? ActionBy { get; set; }

    [Column("action_at")]
    public DateTimeOffset ActionAt { get; set; } = DateTimeOffset.UtcNow;

    [Column("notes")]
    public string? Notes { get; set; }

    public Timetable? Timetable { get; set; }
    public Term? Term { get; set; }
}
