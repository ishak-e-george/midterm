using Microsoft.EntityFrameworkCore;
using SchoolTimetable.Data;
using SchoolTimetable.Scheduling.Abstractions;

namespace SchoolTimetable.Scheduling.Internal;

internal sealed class TimetableSnapshotLoader(SchoolTimetableDbContext dbContext)
{
    public async Task<TimetableSnapshot> LoadAsync(
        TimetableGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var term = await dbContext.Terms
            .AsNoTracking()
            .Where(x => x.TermId == request.TermId)
            .Select(x => new { x.TermId, x.Name, x.ProfileId })
            .SingleAsync(cancellationToken);

        var metrics = await dbContext.TermProfileMetrics
            .AsNoTracking()
            .SingleAsync(x => x.TermId == request.TermId, cancellationToken);

        var slots = await dbContext.TermActiveSlots
            .AsNoTracking()
            .Where(x => x.TermId == request.TermId)
            .OrderBy(x => x.SlotOrder)
            .Select(x => new SlotSnapshot
            {
                SlotId = x.SlotId,
                SlotOrder = x.SlotOrder,
                ProfileDayId = x.ProfileDayId,
                DayOrder = x.DayOrder,
                DayId = x.DayId,
                DayName = x.DayName,
                ProfilePeriodId = x.ProfilePeriodId,
                PeriodNumber = x.PeriodNumber
            })
            .ToListAsync(cancellationToken);

        var sections = await dbContext.Sections
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SectionCode)
            .Select(x => new SectionSnapshot
            {
                SectionId = x.SectionId,
                SectionCode = x.SectionCode
            })
            .ToListAsync(cancellationToken);

        var subjects = await dbContext.Subjects
            .AsNoTracking()
            .Where(x => x.IsActive)
            .Select(x => new SubjectSnapshot
            {
                SubjectId = x.SubjectId,
                SubjectCode = x.SubjectCode,
                SubjectName = x.SubjectName,
                PriorityLevel = x.PriorityLevel,
                IsMajorSubject = x.IsMajorSubject,
                AllowDoublePeriod = x.AllowDoublePeriod,
                MaxDailyPeriods = x.MaxDailyPeriods
            })
            .ToListAsync(cancellationToken);

        var requirements = await dbContext.SectionSubjectRequirements
            .AsNoTracking()
            .Where(x => x.TermId == request.TermId && x.IsRequired)
            .Select(x => new RequirementSnapshot
            {
                SectionId = x.SectionId,
                SubjectId = x.SubjectId,
                WeeklyPeriodsRequired = x.WeeklyPeriodsRequired,
                MinBlockSize = x.MinBlockSize,
                MaxBlockSize = x.MaxBlockSize,
                AllowDoublePeriod = x.AllowDoublePeriod,
                PriorityWeight = x.PriorityWeight,
                IsRequired = x.IsRequired
            })
            .ToListAsync(cancellationToken);

        var teachers = await dbContext.Teachers
            .AsNoTracking()
            .Where(x => x.IsActive)
            .Select(x => new TeacherSnapshot
            {
                TeacherId = x.TeacherId,
                TeacherCode = x.TeacherCode,
                FullName = x.FullName,
                ContractMaxPeriodsPerWeek = x.ContractMaxPeriodsPerWeek,
                MaxPeriodsPerDayOverride = x.MaxPeriodsPerDayOverride,
                MaxPeriodsPerWeekOverride = x.MaxPeriodsPerWeekOverride
            })
            .ToDictionaryAsync(x => x.TeacherId, cancellationToken);

        var teacherSubjects = await dbContext.TeacherSubjects
            .AsNoTracking()
            .Where(x => x.CanTeach)
            .Select(x => new { x.TeacherId, x.SubjectId })
            .ToListAsync(cancellationToken);

        var availability = await dbContext.TeacherAvailabilities
            .AsNoTracking()
            .Where(x => x.TermId == request.TermId)
            .Select(x => new { x.TeacherId, x.SlotId, x.Status })
            .ToListAsync(cancellationToken);

        var lockedEntries = request.LockedSourceTimetableId.HasValue
            ? await dbContext.TimetableEntries
                .AsNoTracking()
                .Where(x => x.TimetableId == request.LockedSourceTimetableId.Value && x.IsLocked && x.EntryType == "Lesson")
                .Select(x => new LockedEntrySnapshot
                {
                    SectionId = x.SectionId,
                    SlotId = x.SlotId,
                    SubjectId = x.SubjectId!.Value,
                    TeacherId = x.TeacherId!.Value,
                    EntryType = x.EntryType,
                    BlockId = x.BlockId,
                    IsLocked = x.IsLocked
                })
                .ToListAsync(cancellationToken)
            : [];

        return new TimetableSnapshot
        {
            TermId = term.TermId,
            TermName = term.Name,
            ProfileId = term.ProfileId,
            WeeklySlots = checked((int)metrics.WeeklySlots),
            TeacherDailyCapacity = metrics.TeacherDailyCapacity,
            TeacherWeeklyCapacity = checked((int)metrics.TeacherWeeklyCapacity),
            MaxConsecutiveSubject = metrics.MaxConsecutiveSubject,
            Sections = sections,
            Subjects = subjects,
            Requirements = requirements,
            Teachers = teachers,
            Slots = slots,
            TeachersBySubject = teacherSubjects
                .GroupBy(x => x.SubjectId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<int>)g.Select(x => x.TeacherId).Distinct().ToList()),
            AvailabilityByTeacher = availability
                .GroupBy(x => x.TeacherId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyDictionary<long, AvailabilityStatus>)g.ToDictionary(
                        x => x.SlotId,
                        x => ParseAvailability(x.Status))),
            LockedEntries = lockedEntries
        };
    }

    private static AvailabilityStatus ParseAvailability(string status) =>
        status switch
        {
            "Available" => AvailabilityStatus.Available,
            "Unavailable" => AvailabilityStatus.Unavailable,
            "Must_Be_Free" => AvailabilityStatus.MustBeFree,
            "Preferred_Free" => AvailabilityStatus.PreferredFree,
            _ => AvailabilityStatus.Unavailable
        };
}
