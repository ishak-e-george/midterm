using SchoolTimetable.Scheduling.Abstractions;

namespace SchoolTimetable.Scheduling.Internal;

internal static class SnapshotValidator
{
    public static IReadOnlyList<string> Validate(TimetableSnapshot snapshot)
    {
        var warnings = new List<string>();

        foreach (var sectionGroup in snapshot.Requirements.GroupBy(x => x.SectionId))
        {
            var total = sectionGroup.Sum(x => x.WeeklyPeriodsRequired);
            if (total > snapshot.WeeklySlots)
            {
                warnings.Add($"Section {sectionGroup.Key} requires {total} weekly periods but profile capacity is {snapshot.WeeklySlots}.");
            }
        }

        foreach (var subjectId in snapshot.Requirements.Select(x => x.SubjectId).Distinct())
        {
            if (!snapshot.TeachersBySubject.TryGetValue(subjectId, out var teachers) || teachers.Count == 0)
            {
                warnings.Add($"Subject {subjectId} has no qualified teachers.");
            }
        }

        foreach (var teacher in snapshot.Teachers.Values)
        {
            if (!snapshot.AvailabilityByTeacher.TryGetValue(teacher.TeacherId, out var availability) || availability.Count == 0)
            {
                warnings.Add($"Teacher {teacher.TeacherCode} has no availability rows for term {snapshot.TermId}.");
            }
        }

        return warnings;
    }
}
