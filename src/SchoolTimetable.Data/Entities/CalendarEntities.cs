namespace SchoolTimetable.Data.Entities;

public sealed class AcademicYear
{
    public int AcademicYearId { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Term> Terms { get; set; } = new List<Term>();
}

public sealed class SchoolDay
{
    public short DayId { get; set; }
    public string Name { get; set; } = null!;
    public short DayOrder { get; set; }
    public bool IsActive { get; set; }

    public ICollection<TimetableProfileDay> TimetableProfileDays { get; set; } = new List<TimetableProfileDay>();
}

public sealed class TimetableProfile
{
    public int ProfileId { get; set; }
    public string ProfileName { get; set; } = null!;
    public short DaysPerWeek { get; set; }
    public short PeriodsPerDay { get; set; }
    public short DailyTeacherBreaks { get; set; }
    public short MaxConsecutiveSubject { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Term> Terms { get; set; } = new List<Term>();
    public ICollection<TimetableProfileDay> Days { get; set; } = new List<TimetableProfileDay>();
    public ICollection<TimetableProfilePeriod> Periods { get; set; } = new List<TimetableProfilePeriod>();
}

public sealed class Term
{
    public int TermId { get; set; }
    public int AcademicYearId { get; set; }
    public int ProfileId { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public AcademicYear AcademicYear { get; set; } = null!;
    public TimetableProfile Profile { get; set; } = null!;
    public ICollection<TermTimeSlot> TimeSlots { get; set; } = new List<TermTimeSlot>();
    public ICollection<SectionSubjectRequirement> SectionSubjectRequirements { get; set; } = new List<SectionSubjectRequirement>();
    public ICollection<TeacherAvailability> TeacherAvailabilities { get; set; } = new List<TeacherAvailability>();
    public ICollection<Timetable> Timetables { get; set; } = new List<Timetable>();
}

public sealed class TimetableProfileDay
{
    public int ProfileDayId { get; set; }
    public int ProfileId { get; set; }
    public short DayId { get; set; }
    public short DayOrder { get; set; }
    public bool IsTeachingDay { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public TimetableProfile Profile { get; set; } = null!;
    public SchoolDay SchoolDay { get; set; } = null!;
    public ICollection<TermTimeSlot> TimeSlots { get; set; } = new List<TermTimeSlot>();
}

public sealed class TimetableProfilePeriod
{
    public int ProfilePeriodId { get; set; }
    public int ProfileId { get; set; }
    public short PeriodNumber { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Label { get; set; }
    public bool IsTeachingPeriod { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public TimetableProfile Profile { get; set; } = null!;
    public ICollection<TermTimeSlot> TimeSlots { get; set; } = new List<TermTimeSlot>();
}

public sealed class TermTimeSlot
{
    public long SlotId { get; set; }
    public int TermId { get; set; }
    public int ProfileId { get; set; }
    public int ProfileDayId { get; set; }
    public int ProfilePeriodId { get; set; }
    public short SlotOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Term Term { get; set; } = null!;
    public TimetableProfileDay ProfileDay { get; set; } = null!;
    public TimetableProfilePeriod ProfilePeriod { get; set; } = null!;
    public ICollection<TeacherAvailability> TeacherAvailabilities { get; set; } = new List<TeacherAvailability>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
    public ICollection<TimetableConflict> TimetableConflicts { get; set; } = new List<TimetableConflict>();
}
