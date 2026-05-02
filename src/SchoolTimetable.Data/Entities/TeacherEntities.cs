namespace SchoolTimetable.Data.Entities;

public sealed class Teacher
{
    public int TeacherId { get; set; }
    public string TeacherCode { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string EmploymentType { get; set; } = null!;
    public short ContractMaxPeriodsPerWeek { get; set; }
    public short? MaxPeriodsPerDayOverride { get; set; }
    public short? MaxPeriodsPerWeekOverride { get; set; }
    public bool IsActive { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<TeacherField> TeacherFields { get; set; } = new List<TeacherField>();
    public ICollection<TeacherSubject> TeacherSubjects { get; set; } = new List<TeacherSubject>();
    public ICollection<TeacherAvailability> TeacherAvailabilities { get; set; } = new List<TeacherAvailability>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
    public ICollection<TimetableConflict> TimetableConflicts { get; set; } = new List<TimetableConflict>();
}

public sealed class TeacherField
{
    public int TeacherId { get; set; }
    public int FieldId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Teacher Teacher { get; set; } = null!;
    public SubjectField Field { get; set; } = null!;
}

public sealed class TeacherSubject
{
    public int TeacherId { get; set; }
    public int SubjectId { get; set; }
    public bool CanTeach { get; set; }
    public short PriorityPreference { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Teacher Teacher { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
}

public sealed class TeacherAvailability
{
    public long AvailabilityId { get; set; }
    public int TermId { get; set; }
    public int TeacherId { get; set; }
    public long SlotId { get; set; }
    public string Status { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public TermTimeSlot Slot { get; set; } = null!;
}
