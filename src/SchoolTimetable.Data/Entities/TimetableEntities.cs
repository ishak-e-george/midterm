namespace SchoolTimetable.Data.Entities;

public sealed class Timetable
{
    public int TimetableId { get; set; }
    public int TermId { get; set; }
    public string Name { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? GenerationNotes { get; set; }
    public int? Score { get; set; }
    public int? CreatedBy { get; set; }
    public int? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public ICollection<TimetableEntry> Entries { get; set; } = new List<TimetableEntry>();
    public ICollection<TimetableConflict> Conflicts { get; set; } = new List<TimetableConflict>();
}

public sealed class TimetableEntry
{
    public long EntryId { get; set; }
    public int TimetableId { get; set; }
    public int TermId { get; set; }
    public int SectionId { get; set; }
    public long SlotId { get; set; }
    public int? SubjectId { get; set; }
    public int? TeacherId { get; set; }
    public int? RoomId { get; set; }
    public string? BlockId { get; set; }
    public string EntryType { get; set; } = null!;
    public bool IsLocked { get; set; }
    public int? LockedByUserId { get; set; }
    public DateTimeOffset? LockedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Timetable Timetable { get; set; } = null!;
    public Section Section { get; set; } = null!;
    public TermTimeSlot Slot { get; set; } = null!;
    public Subject? Subject { get; set; }
    public Teacher? Teacher { get; set; }
}

public sealed class TimetableConstraint
{
    public int ConstraintId { get; set; }
    public string ConstraintCode { get; set; } = null!;
    public string ConstraintName { get; set; } = null!;
    public string ConstraintType { get; set; } = null!;
    public string? ConstraintValue { get; set; }
    public int PenaltyPoints { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class TimetableConflict
{
    public long ConflictId { get; set; }
    public int TimetableId { get; set; }
    public int TermId { get; set; }
    public string ConflictCode { get; set; } = null!;
    public string Severity { get; set; } = null!;
    public string Description { get; set; } = null!;
    public int? SectionId { get; set; }
    public int? TeacherId { get; set; }
    public int? SubjectId { get; set; }
    public long? SlotId { get; set; }
    public long? EntryId1 { get; set; }
    public long? EntryId2 { get; set; }
    public bool IsResolved { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public int? ResolvedBy { get; set; }
    public DateTimeOffset DetectedAt { get; set; }

    public Timetable Timetable { get; set; } = null!;
    public Section? Section { get; set; }
    public Teacher? Teacher { get; set; }
    public Subject? Subject { get; set; }
    public TermTimeSlot? Slot { get; set; }
    public TimetableEntry? Entry1 { get; set; }
    public TimetableEntry? Entry2 { get; set; }
}

public sealed class TermProfileMetrics
{
    public int TermId { get; set; }
    public int ProfileId { get; set; }
    public string ProfileName { get; set; } = null!;
    public short ConfiguredDaysPerWeek { get; set; }
    public short ConfiguredPeriodsPerDay { get; set; }
    public long TeachingDaysCount { get; set; }
    public long TeachingPeriodsPerDay { get; set; }
    public long WeeklySlots { get; set; }
    public int TeacherDailyCapacity { get; set; }
    public long TeacherWeeklyCapacity { get; set; }
    public short DailyTeacherBreaks { get; set; }
    public short MaxConsecutiveSubject { get; set; }
}

public sealed class TermActiveSlot
{
    public int TermId { get; set; }
    public long SlotId { get; set; }
    public short SlotOrder { get; set; }
    public int ProfileId { get; set; }
    public int ProfileDayId { get; set; }
    public short DayOrder { get; set; }
    public short DayId { get; set; }
    public string DayName { get; set; } = null!;
    public int ProfilePeriodId { get; set; }
    public short PeriodNumber { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? PeriodLabel { get; set; }
}
