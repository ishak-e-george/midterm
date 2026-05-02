using SchoolTimetable.Scheduling.Abstractions;

namespace SchoolTimetable.Scheduling.Internal;

internal sealed class SubjectBlock
{
    public required int SectionId { get; init; }
    public required int SubjectId { get; init; }
    public required int BlockSize { get; init; }
    public required short PriorityWeight { get; init; }
    public required short SubjectPriorityLevel { get; init; }
    public required bool IsMajorSubject { get; init; }
    public required int TeacherScarcity { get; init; }
    public required int DifficultyScore { get; init; }
    public PlacementRejectReason? LastRejectionReason { get; set; }
}

public enum PlacementRejectReason
{
    None,
    SectionSlotBusy,
    TeacherBusy,
    TeacherUnavailable,
    TeacherDailyLimit,
    TeacherWeeklyLimit,
    SameSubjectRule,
    LockedSlot
}

internal sealed class PlacementCandidate
{
    public required int TeacherId { get; init; }
    public required IReadOnlyList<SlotSnapshot> Slots { get; init; }
    public required int Score { get; init; }
}

internal sealed class PlacementDecision
{
    public required SubjectBlock Block { get; init; }
    public required int TeacherId { get; init; }
    public required IReadOnlyList<SlotSnapshot> Slots { get; init; }
    public required string BlockId { get; init; }
}

internal sealed class ConflictRecord
{
    public required string ConflictCode { get; init; }
    public required string Severity { get; init; }
    public required string Description { get; init; }
    public int? SectionId { get; init; }
    public int? TeacherId { get; init; }
    public int? SubjectId { get; init; }
    public long? SlotId { get; init; }
}
