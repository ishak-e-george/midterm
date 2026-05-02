namespace SchoolTimetable.Scheduling.Abstractions;

public sealed class TimetableSnapshot
{
    public required int TermId { get; init; }
    public required string TermName { get; init; }
    public required int ProfileId { get; init; }
    public required int WeeklySlots { get; init; }
    public required int TeacherDailyCapacity { get; init; }
    public required int TeacherWeeklyCapacity { get; init; }
    public required int MaxConsecutiveSubject { get; init; }
    public required IReadOnlyList<SectionSnapshot> Sections { get; init; }
    public required IReadOnlyList<SubjectSnapshot> Subjects { get; init; }
    public required IReadOnlyList<RequirementSnapshot> Requirements { get; init; }
    public required IReadOnlyDictionary<int, TeacherSnapshot> Teachers { get; init; }
    public required IReadOnlyList<SlotSnapshot> Slots { get; init; }
    public required IReadOnlyDictionary<int, IReadOnlyList<int>> TeachersBySubject { get; init; }
    public required IReadOnlyDictionary<int, IReadOnlyDictionary<long, AvailabilityStatus>> AvailabilityByTeacher { get; init; }
    public required IReadOnlyList<LockedEntrySnapshot> LockedEntries { get; init; }
}

public sealed class SectionSnapshot
{
    public required int SectionId { get; init; }
    public required string SectionCode { get; init; }
}

public sealed class SubjectSnapshot
{
    public required int SubjectId { get; init; }
    public required string SubjectCode { get; init; }
    public required string SubjectName { get; init; }
    public required short PriorityLevel { get; init; }
    public required bool IsMajorSubject { get; init; }
    public required bool AllowDoublePeriod { get; init; }
    public required short MaxDailyPeriods { get; init; }
}

public sealed class RequirementSnapshot
{
    public required int SectionId { get; init; }
    public required int SubjectId { get; init; }
    public required short WeeklyPeriodsRequired { get; init; }
    public required short MinBlockSize { get; init; }
    public required short MaxBlockSize { get; init; }
    public required bool AllowDoublePeriod { get; init; }
    public required short PriorityWeight { get; init; }
    public required bool IsRequired { get; init; }
}

public sealed class TeacherSnapshot
{
    public required int TeacherId { get; init; }
    public required string TeacherCode { get; init; }
    public required string FullName { get; init; }
    public required short ContractMaxPeriodsPerWeek { get; init; }
    public required short? MaxPeriodsPerDayOverride { get; init; }
    public required short? MaxPeriodsPerWeekOverride { get; init; }
}

public sealed class SlotSnapshot
{
    public required long SlotId { get; init; }
    public required short SlotOrder { get; init; }
    public required int ProfileDayId { get; init; }
    public required short DayOrder { get; init; }
    public required short DayId { get; init; }
    public required string DayName { get; init; }
    public required int ProfilePeriodId { get; init; }
    public required short PeriodNumber { get; init; }
}

public sealed class LockedEntrySnapshot
{
    public required int SectionId { get; init; }
    public required long SlotId { get; init; }
    public required int SubjectId { get; init; }
    public required int TeacherId { get; init; }
    public required string EntryType { get; init; }
    public required string? BlockId { get; init; }
    public required bool IsLocked { get; init; }
}

public enum AvailabilityStatus
{
    Available = 1,
    Unavailable = 2,
    MustBeFree = 3,
    PreferredFree = 4
}
