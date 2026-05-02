namespace SchoolTimetable.Scheduling.Abstractions;

public sealed class TimetableGenerationRequest
{
    public required int TermId { get; init; }
    public string TimetableName { get; init; } = "Generated Timetable";
    public int? LockedSourceTimetableId { get; init; }
    public int? CreatedBy { get; init; }
}

public sealed class TimetableGenerationResult
{
    public required int TimetableId { get; init; }
    public required int Score { get; init; }
    public required int PlacedEntryCount { get; init; }
    public required int ConflictCount { get; init; }
    public required IReadOnlyList<string> Warnings { get; init; }
}

public interface ITimetableGenerationService
{
    Task<TimetableGenerationResult> GenerateAsync(
        TimetableGenerationRequest request,
        CancellationToken cancellationToken = default);
}
