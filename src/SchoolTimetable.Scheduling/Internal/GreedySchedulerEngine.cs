using SchoolTimetable.Data.Entities;
using SchoolTimetable.Scheduling.Abstractions;

namespace SchoolTimetable.Scheduling.Internal;

internal sealed class GreedySchedulerEngine
{
    private readonly TimetableSnapshot _snapshot;
    private readonly Dictionary<int, SubjectSnapshot> _subjectsById;
    private readonly Dictionary<long, SlotSnapshot> _slotsById;
    private readonly Dictionary<int, List<SlotSnapshot>> _slotsByDay;
    private readonly Dictionary<int, HashSet<long>> _sectionBusySlots = [];
    private readonly Dictionary<int, HashSet<long>> _teacherBusySlots = [];
    private readonly Dictionary<(int TeacherId, int ProfileDayId), int> _teacherDailyLoad = [];
    private readonly Dictionary<int, int> _teacherWeeklyLoad = [];
    private readonly Dictionary<(int SectionId, int SubjectId, int ProfileDayId), int> _sectionSubjectDailyCount = [];
    private readonly List<ConflictRecord> _conflicts = [];
    private int _blockCounter;

    public GreedySchedulerEngine(TimetableSnapshot snapshot)
    {
        _snapshot = snapshot;
        _subjectsById = snapshot.Subjects.ToDictionary(x => x.SubjectId);
        _slotsById = snapshot.Slots.ToDictionary(x => x.SlotId);
        _slotsByDay = snapshot.Slots.GroupBy(x => x.ProfileDayId).ToDictionary(x => x.Key, x => x.OrderBy(y => y.PeriodNumber).ToList());
    }

    public IReadOnlyList<ConflictRecord> Conflicts => _conflicts;

    public IReadOnlyList<TimetableEntry> GenerateEntries(int timetableId)
    {
        var entries = new List<TimetableEntry>();
        var unplacedBlocks = new List<SubjectBlock>();
        ApplyLockedEntries(entries, timetableId);

        var blocks = BuildBlocks();
        foreach (var block in blocks)
        {
            var placement = FindBestPlacement(block);
            if (placement is null)
            {
                unplacedBlocks.Add(block);
                continue;
            }

            CommitPlacement(placement, entries, timetableId);
        }

        RepairUnplacedBlocks(unplacedBlocks, entries, timetableId);

        foreach (var block in unplacedBlocks)
        {
            var reasonSuffix = block.LastRejectionReason.HasValue ? $" Reason: {block.LastRejectionReason.Value}." : "";
            _conflicts.Add(new ConflictRecord
            {
                ConflictCode = "UNPLACED_BLOCK",
                Severity = "Hard",
                Description = $"Could not place section {block.SectionId} subject {block.SubjectId} block size {block.BlockSize}.{reasonSuffix}",
                SectionId = block.SectionId,
                SubjectId = block.SubjectId
            });
        }

        return entries;
    }

    private void ApplyLockedEntries(List<TimetableEntry> entries, int timetableId)
    {
        foreach (var locked in _snapshot.LockedEntries)
        {
            MarkBusy(locked.SectionId, locked.TeacherId, locked.SubjectId, locked.SlotId);
            entries.Add(new TimetableEntry
            {
                TimetableId = timetableId,
                TermId = _snapshot.TermId,
                SectionId = locked.SectionId,
                SlotId = locked.SlotId,
                SubjectId = locked.SubjectId,
                TeacherId = locked.TeacherId,
                EntryType = locked.EntryType,
                BlockId = locked.BlockId,
                IsLocked = true,
                LockedAt = DateTimeOffset.UtcNow
            });
        }
    }

    private List<SubjectBlock> BuildBlocks()
    {
        var blocks = new List<SubjectBlock>();
        foreach (var requirement in _snapshot.Requirements)
        {
            var subject = _subjectsById[requirement.SubjectId];
            var teacherScarcity = _snapshot.TeachersBySubject.TryGetValue(requirement.SubjectId, out var teachers)
                ? teachers.Count
                : 0;

            var availableSlotsCount = _snapshot.Slots.Count(slot =>
                teachers != null && teachers.Any(tid => IsTeacherAvailable(tid, slot.SlotId)));

            foreach (var blockSize in SplitIntoBlocks(requirement))
            {
                blocks.Add(new SubjectBlock
                {
                    SectionId = requirement.SectionId,
                    SubjectId = requirement.SubjectId,
                    BlockSize = blockSize,
                    PriorityWeight = requirement.PriorityWeight,
                    SubjectPriorityLevel = subject.PriorityLevel,
                    IsMajorSubject = subject.IsMajorSubject,
                    TeacherScarcity = teacherScarcity,
                    DifficultyScore = CalculateDifficulty(requirement, subject, teacherScarcity, blockSize, availableSlotsCount)
                });
            }
        }

        var sortedBlocks = blocks
            .OrderByDescending(x => x.DifficultyScore)
            .ThenByDescending(x => x.BlockSize)
            .ThenBy(x => x.SubjectPriorityLevel)
            .ToList();

        return sortedBlocks;
    }

    private static IEnumerable<int> SplitIntoBlocks(RequirementSnapshot requirement)
    {
        var remaining = requirement.WeeklyPeriodsRequired;
        var maxBlock = requirement.AllowDoublePeriod ? requirement.MaxBlockSize : (short)1;
        while (remaining > 0)
        {
            var next = Math.Min(remaining, maxBlock);
            if (!requirement.AllowDoublePeriod)
            {
                next = 1;
            }

            yield return next;
            remaining -= (short)next;
        }
    }

    private int CalculateDifficulty(
        RequirementSnapshot requirement,
        SubjectSnapshot subject,
        int teacherScarcity,
        int blockSize,
        int availableSlotsCount)
    {
        var scarcityPenalty = teacherScarcity == 0 ? 500 : 100 / teacherScarcity;
        var majorBonus = subject.IsMajorSubject ? 40 : 0;
        var sizeBonus = blockSize == 2 ? 25 : 10;
        var availableRatio = _snapshot.Slots.Count == 0 ? 0 : (double)availableSlotsCount / _snapshot.Slots.Count;
        var slotsPenalty = (int)((1.0 - availableRatio) * 300);

        return requirement.PriorityWeight * 20
               + (4 - subject.PriorityLevel) * 30
               + scarcityPenalty
               + majorBonus
               + sizeBonus
               + slotsPenalty;
    }

    private PlacementDecision? FindBestPlacement(SubjectBlock block)
    {
        if (!_snapshot.TeachersBySubject.TryGetValue(block.SubjectId, out var teacherIds))
        {
            return null;
        }

        return FindBestPlacement(block, teacherIds);
    }

    private PlacementDecision? FindBestPlacement(SubjectBlock block, IReadOnlyList<int> teacherIds)
    {
        PlacementCandidate? best = null;
        var rejectionReasons = new Dictionary<PlacementRejectReason, int>();

        foreach (var teacherId in teacherIds)
        {
            foreach (var candidateSlots in EnumerateCandidateSlots(block.BlockSize))
            {
                if (!CanPlace(block, teacherId, candidateSlots, out var reason))
                {
                    rejectionReasons[reason] = rejectionReasons.GetValueOrDefault(reason) + 1;
                    continue;
                }

                var score = ScorePlacement(block, teacherId, candidateSlots);
                if (best is null || score > best.Score)
                {
                    best = new PlacementCandidate
                    {
                        TeacherId = teacherId,
                        Slots = candidateSlots,
                        Score = score
                    };
                }
            }
        }

        if (best is null)
        {
            block.LastRejectionReason = rejectionReasons.OrderByDescending(x => x.Value).Select(x => x.Key).FirstOrDefault();
            return null;
        }

        _blockCounter++;
        return new PlacementDecision
        {
            Block = block,
            TeacherId = best.TeacherId,
            Slots = best.Slots,
            BlockId = $"BLK-{_blockCounter:D5}"
        };
    }

    private IEnumerable<IReadOnlyList<SlotSnapshot>> EnumerateCandidateSlots(int blockSize)
    {
        foreach (var daySlots in _slotsByDay.Values)
        {
            for (var index = 0; index <= daySlots.Count - blockSize; index++)
            {
                var segment = daySlots.Skip(index).Take(blockSize).ToList();
                if (segment.Count != blockSize)
                {
                    continue;
                }

                var consecutive = true;
                for (var i = 1; i < segment.Count; i++)
                {
                    if (segment[i].PeriodNumber != segment[i - 1].PeriodNumber + 1)
                    {
                        consecutive = false;
                        break;
                    }
                }

                if (consecutive)
                {
                    yield return segment;
                }
            }
        }
    }

    private bool CanPlace(SubjectBlock block, int teacherId, IReadOnlyList<SlotSnapshot> slots, out PlacementRejectReason reason)
    {
        var teacher = _snapshot.Teachers[teacherId];
        foreach (var slot in slots)
        {
            if (IsSectionBusy(block.SectionId, slot.SlotId))
            {
                reason = PlacementRejectReason.SectionSlotBusy;
                return false;
            }
            if (IsTeacherBusy(teacherId, slot.SlotId))
            {
                reason = PlacementRejectReason.TeacherBusy;
                return false;
            }

            if (!IsTeacherAvailable(teacherId, slot.SlotId))
            {
                reason = PlacementRejectReason.TeacherUnavailable;
                return false;
            }

            var dailyLoad = _teacherDailyLoad.GetValueOrDefault((teacherId, slot.ProfileDayId));
            var teacherDailyMax = teacher.MaxPeriodsPerDayOverride ?? (short)_snapshot.TeacherDailyCapacity;
            if (dailyLoad + 1 > teacherDailyMax)
            {
                reason = PlacementRejectReason.TeacherDailyLimit;
                return false;
            }
        }

        var teacherWeeklyMax = teacher.MaxPeriodsPerWeekOverride
                               ?? Math.Min(teacher.ContractMaxPeriodsPerWeek, (short)_snapshot.TeacherWeeklyCapacity);
        if (_teacherWeeklyLoad.GetValueOrDefault(teacherId) + slots.Count > teacherWeeklyMax)
        {
            reason = PlacementRejectReason.TeacherWeeklyLimit;
            return false;
        }

        var dayId = slots[0].ProfileDayId;
        var existingSameDayCount = _sectionSubjectDailyCount.GetValueOrDefault((block.SectionId, block.SubjectId, dayId));
        var subject = _subjectsById[block.SubjectId];
        if (existingSameDayCount + slots.Count > subject.MaxDailyPeriods)
        {
            reason = PlacementRejectReason.SameSubjectRule;
            return false;
        }

        reason = PlacementRejectReason.None;
        return true;
    }

    private int ScorePlacement(SubjectBlock block, int teacherId, IReadOnlyList<SlotSnapshot> slots)
    {
        var subject = _subjectsById[block.SubjectId];
        var teacher = _snapshot.Teachers[teacherId];
        var score = 0;

        score += block.DifficultyScore;
        score += block.IsMajorSubject
            ? slots.Sum(x => x.PeriodNumber <= 3 ? 18 : -8)
            : slots.Sum(x => x.PeriodNumber >= 5 ? 10 : 0);

        score += 30 - _teacherWeeklyLoad.GetValueOrDefault(teacherId);
        score += teacher.MaxPeriodsPerWeekOverride is null ? 5 : 0;

        foreach (var slot in slots)
        {
            var availability = GetAvailability(teacherId, slot.SlotId);
            if (availability == AvailabilityStatus.PreferredFree)
            {
                score -= 25;
            }

            var dailyLoad = _teacherDailyLoad.GetValueOrDefault((teacherId, slot.ProfileDayId));
            score += Math.Max(0, 8 - dailyLoad);
            score += Math.Max(0, 6 - slot.PeriodNumber);
        }

        score += subject.PriorityLevel switch
        {
            1 => 30,
            2 => 15,
            _ => 5
        };

        return score;
    }

    private void RepairUnplacedBlocks(List<SubjectBlock> unplacedBlocks, List<TimetableEntry> entries, int timetableId)
    {
        for (var index = unplacedBlocks.Count - 1; index >= 0; index--)
        {
            var block = unplacedBlocks[index];
            if (block.BlockSize != 1)
            {
                continue;
            }

            if (!_snapshot.TeachersBySubject.TryGetValue(block.SubjectId, out var teacherIds))
            {
                continue;
            }

            var directPlacement = FindBestPlacement(block, teacherIds);
            if (directPlacement is not null)
            {
                CommitPlacement(directPlacement, entries, timetableId);
                unplacedBlocks.RemoveAt(index);
                continue;
            }

            if (TryRepairByRelocation(block, teacherIds, entries, timetableId))
            {
                unplacedBlocks.RemoveAt(index);
                continue;
            }

            if (TryRepairBySectionBacktracking(block, teacherIds, entries, timetableId))
            {
                unplacedBlocks.RemoveAt(index);
            }
        }
    }

    private bool TryRepairBySectionBacktracking(
        SubjectBlock unplacedBlock,
        IReadOnlyList<int> teacherIds,
        List<TimetableEntry> entries,
        int timetableId)
    {
        var movableEntries = entries
            .Where(x => x.SectionId == unplacedBlock.SectionId && IsMovableSingleEntry(x, entries, allowMajor: true))
            .Where(x => teacherIds.Any(tid => IsTeacherAvailable(tid, x.SlotId) && !IsTeacherBusy(tid, x.SlotId)))
            .OrderByDescending(x => _subjectsById[x.SubjectId!.Value].PriorityLevel)
            .ThenByDescending(x => _subjectsById[x.SubjectId!.Value].IsMajorSubject ? 0 : 1)
            .ToList();

        foreach (var entryToRemove in movableEntries)
        {
            var originalSlotId = entryToRemove.SlotId;
            RemoveBusy(entryToRemove.SectionId, entryToRemove.TeacherId!.Value, entryToRemove.SubjectId!.Value, originalSlotId);
            entries.Remove(entryToRemove);

            var directPlacement = FindBestPlacement(unplacedBlock, teacherIds);
            if (directPlacement is not null)
            {
                CommitPlacement(directPlacement, entries, timetableId);

                var repBlock = CreateSingleBlockForExistingEntry(entryToRemove);
                var repTeacherIds = _snapshot.TeachersBySubject[repBlock.SubjectId];
                var repPlacement = FindBestPlacement(repBlock, repTeacherIds);

                if (repPlacement is not null)
                {
                    CommitPlacement(repPlacement, entries, timetableId);
                    return true;
                }

                if (TryRepairByRelocation(repBlock, repTeacherIds, entries, timetableId))
                {
                    return true;
                }


                var placedNewBlock = entries.Last();
                RemoveBusy(placedNewBlock.SectionId, placedNewBlock.TeacherId!.Value, placedNewBlock.SubjectId!.Value, placedNewBlock.SlotId);
                entries.Remove(placedNewBlock);
            }

            entryToRemove.SlotId = originalSlotId;
            MarkBusy(entryToRemove.SectionId, entryToRemove.TeacherId!.Value, entryToRemove.SubjectId!.Value, originalSlotId);
            entries.Add(entryToRemove);
        }

        return false;
    }

    private bool TryRepairByRelocation(
        SubjectBlock block,
        IReadOnlyList<int> teacherIds,
        List<TimetableEntry> entries,
        int timetableId)
    {
        foreach (var teacherId in teacherIds)
        {
            foreach (var slot in _snapshot.Slots.OrderBy(x => x.PeriodNumber >= 5 ? 0 : 1).ThenBy(x => x.SlotOrder))
            {
                if (!IsTeacherAvailable(teacherId, slot.SlotId))
                {
                    continue;
                }

                var blockers = entries
                    .Where(x => x.SlotId == slot.SlotId && (x.SectionId == block.SectionId || x.TeacherId == teacherId))
                    .ToList();

                if (blockers.Count == 0)
                {
                    continue; // FindBestPlacement should have found it
                }

                if (blockers.Count > 1)
                {
                    continue; // Too complex to move two things at once
                }

                var blocker = blockers[0];
                if (!IsMovableSingleEntry(blocker, entries, allowMajor: true))
                {
                    continue;
                }

                if (TryRelocateEntry(blocker, entries) || TryRelocateEntryByChain(blocker, entries))
                {
                    var placement = new PlacementDecision
                    {
                        Block = block,
                        TeacherId = teacherId,
                        Slots = [slot],
                        BlockId = $"BLK-{++_blockCounter:D5}"
                    };

                    CommitPlacement(placement, entries, timetableId);
                    return true;
                }
            }
        }

        return false;
    }

    private bool TryRelocateEntryByChain(TimetableEntry primaryEntry, List<TimetableEntry> entries)
    {
        if (primaryEntry.SubjectId is null || primaryEntry.TeacherId is null)
        {
            return false;
        }

        var emptySlots = GetEmptySlotsForSection(primaryEntry.SectionId, entries)
            .OrderByDescending(x => x.PeriodNumber)
            .ThenBy(x => x.SlotOrder)
            .ToList();

        if (emptySlots.Count == 0)
        {
            return false;
        }

        var primaryOriginalSlotId = primaryEntry.SlotId;
        var movableCandidates = entries
            .Where(x => x.SectionId == primaryEntry.SectionId
                        && x.EntryId != primaryEntry.EntryId
                        && x.SlotId != primaryOriginalSlotId
                        && IsMovableSingleEntry(x, entries, allowMajor: true))
            .ToList();

        foreach (var emptySlot in emptySlots)
        {
            foreach (var secondaryEntry in movableCandidates)
            {
                if (secondaryEntry.SubjectId is null || secondaryEntry.TeacherId is null)
                {
                    continue;
                }

                var secondaryOriginalSlotId = secondaryEntry.SlotId;
                RemoveBusy(primaryEntry.SectionId, primaryEntry.TeacherId.Value, primaryEntry.SubjectId.Value, primaryOriginalSlotId);
                RemoveBusy(secondaryEntry.SectionId, secondaryEntry.TeacherId.Value, secondaryEntry.SubjectId.Value, secondaryOriginalSlotId);

                try
                {
                    var secondaryBlock = CreateSingleBlockForExistingEntry(secondaryEntry);
                    if (!CanPlace(secondaryBlock, secondaryEntry.TeacherId.Value, [emptySlot], out _))
                    {
                        continue;
                    }

                    var primaryBlock = CreateSingleBlockForExistingEntry(primaryEntry);
                    var targetSlot = _slotsById[secondaryOriginalSlotId];
                    if (!CanPlace(primaryBlock, primaryEntry.TeacherId.Value, [targetSlot], out _))
                    {
                        continue;
                    }

                    secondaryEntry.SlotId = emptySlot.SlotId;
                    MarkBusy(secondaryEntry.SectionId, secondaryEntry.TeacherId.Value, secondaryEntry.SubjectId.Value, emptySlot.SlotId);

                    primaryEntry.SlotId = secondaryOriginalSlotId;
                    MarkBusy(primaryEntry.SectionId, primaryEntry.TeacherId.Value, primaryEntry.SubjectId.Value, secondaryOriginalSlotId);
                    return true;
                }
                finally
                {
                    EnsureEntryBusyState(primaryEntry, primaryOriginalSlotId);
                    EnsureEntryBusyState(secondaryEntry, secondaryOriginalSlotId);
                }
            }
        }

        return false;
    }

    private SubjectBlock CreateSingleBlockForExistingEntry(TimetableEntry entry)
    {
        var subject = _subjectsById[entry.SubjectId!.Value];
        return new SubjectBlock
        {
            SectionId = entry.SectionId,
            SubjectId = entry.SubjectId.Value,
            BlockSize = 1,
            PriorityWeight = 1,
            SubjectPriorityLevel = subject.PriorityLevel,
            IsMajorSubject = subject.IsMajorSubject,
            TeacherScarcity = 1,
            DifficultyScore = 0
        };
    }

    private bool TryRelocateEntry(TimetableEntry entry, List<TimetableEntry> entries)
    {
        if (entry.SubjectId is null || entry.TeacherId is null)
        {
            return false;
        }

        var subject = _subjectsById[entry.SubjectId.Value];
        var block = new SubjectBlock
        {
            SectionId = entry.SectionId,
            SubjectId = entry.SubjectId.Value,
            BlockSize = 1,
            PriorityWeight = 1,
            SubjectPriorityLevel = subject.PriorityLevel,
            IsMajorSubject = subject.IsMajorSubject,
            TeacherScarcity = 1,
            DifficultyScore = 0
        };

        var originalSlotId = entry.SlotId;
        RemoveBusy(entry.SectionId, entry.TeacherId.Value, entry.SubjectId.Value, originalSlotId);

        try
        {
            foreach (var slot in _snapshot.Slots.OrderByDescending(x => x.PeriodNumber).ThenBy(x => x.SlotOrder))
            {
                if (slot.SlotId == originalSlotId)
                {
                    continue;
                }

                if (IsSectionBusy(entry.SectionId, slot.SlotId))
                {
                    continue;
                }

                if (!CanPlace(block, entry.TeacherId.Value, [slot], out _))
                {
                    continue;
                }

                entry.SlotId = slot.SlotId;
                MarkBusy(entry.SectionId, entry.TeacherId.Value, entry.SubjectId.Value, slot.SlotId);
                return true;
            }
        }
        finally
        {
            EnsureEntryBusyState(entry, originalSlotId);
        }

        return false;
    }

    private bool IsMovableSingleEntry(TimetableEntry entry, List<TimetableEntry> entries, bool allowMajor = false)
    {
        if (entry.IsLocked || entry.EntryType != "Lesson" || entry.SubjectId is null)
        {
            return false;
        }

        if (!allowMajor)
        {
            var subject = _subjectsById[entry.SubjectId.Value];
            if (subject.IsMajorSubject)
            {
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(entry.BlockId))
        {
            return true;
        }

        return entries.Count(x => x.BlockId == entry.BlockId) == 1;
    }

    private IEnumerable<SlotSnapshot> GetEmptySlotsForSection(int sectionId, List<TimetableEntry> entries)
    {
        var occupiedSlotIds = entries
            .Where(x => x.SectionId == sectionId)
            .Select(x => x.SlotId)
            .ToHashSet();

        return _snapshot.Slots.Where(x => !occupiedSlotIds.Contains(x.SlotId));
    }

    private void CommitPlacement(PlacementDecision placement, List<TimetableEntry> entries, int timetableId)
    {
        foreach (var slot in placement.Slots)
        {
            MarkBusy(placement.Block.SectionId, placement.TeacherId, placement.Block.SubjectId, slot.SlotId);
            entries.Add(new TimetableEntry
            {
                TimetableId = timetableId,
                TermId = _snapshot.TermId,
                SectionId = placement.Block.SectionId,
                SlotId = slot.SlotId,
                SubjectId = placement.Block.SubjectId,
                TeacherId = placement.TeacherId,
                EntryType = "Lesson",
                BlockId = placement.BlockId,
                IsLocked = false
            });
        }
    }

    private void RemoveBusy(int sectionId, int teacherId, int subjectId, long slotId)
    {
        if (_sectionBusySlots.TryGetValue(sectionId, out var sectionSlots))
        {
            sectionSlots.Remove(slotId);
        }

        if (_teacherBusySlots.TryGetValue(teacherId, out var teacherSlots))
        {
            teacherSlots.Remove(slotId);
        }

        var slot = _slotsById[slotId];
        _teacherDailyLoad[(teacherId, slot.ProfileDayId)] = _teacherDailyLoad.GetValueOrDefault((teacherId, slot.ProfileDayId)) - 1;
        _teacherWeeklyLoad[teacherId] = _teacherWeeklyLoad.GetValueOrDefault(teacherId) - 1;
        _sectionSubjectDailyCount[(sectionId, subjectId, slot.ProfileDayId)] =
            _sectionSubjectDailyCount.GetValueOrDefault((sectionId, subjectId, slot.ProfileDayId)) - 1;
    }

    private void EnsureEntryBusyState(TimetableEntry entry, long originalSlotId)
    {
        if (entry.SubjectId is null || entry.TeacherId is null)
        {
            return;
        }

        if (!_sectionBusySlots.TryGetValue(entry.SectionId, out var busySlots) || !busySlots.Contains(entry.SlotId))
        {
            entry.SlotId = originalSlotId;
            MarkBusy(entry.SectionId, entry.TeacherId.Value, entry.SubjectId.Value, originalSlotId);
        }
    }

    private void MarkBusy(int sectionId, int teacherId, int subjectId, long slotId)
    {
        if (!_sectionBusySlots.TryGetValue(sectionId, out var sectionSlots))
        {
            sectionSlots = [];
            _sectionBusySlots[sectionId] = sectionSlots;
        }

        if (!_teacherBusySlots.TryGetValue(teacherId, out var teacherSlots))
        {
            teacherSlots = [];
            _teacherBusySlots[teacherId] = teacherSlots;
        }

        var slot = _slotsById[slotId];
        sectionSlots.Add(slotId);
        teacherSlots.Add(slotId);
        _teacherDailyLoad[(teacherId, slot.ProfileDayId)] = _teacherDailyLoad.GetValueOrDefault((teacherId, slot.ProfileDayId)) + 1;
        _teacherWeeklyLoad[teacherId] = _teacherWeeklyLoad.GetValueOrDefault(teacherId) + 1;
        _sectionSubjectDailyCount[(sectionId, subjectId, slot.ProfileDayId)] =
            _sectionSubjectDailyCount.GetValueOrDefault((sectionId, subjectId, slot.ProfileDayId)) + 1;
    }

    private bool IsSectionBusy(int sectionId, long slotId) =>
        _sectionBusySlots.TryGetValue(sectionId, out var busySlots) && busySlots.Contains(slotId);

    private bool IsTeacherBusy(int teacherId, long slotId) =>
        _teacherBusySlots.TryGetValue(teacherId, out var busySlots) && busySlots.Contains(slotId);

    private bool IsTeacherAvailable(int teacherId, long slotId)
    {
        var availability = GetAvailability(teacherId, slotId);
        return availability is AvailabilityStatus.Available or AvailabilityStatus.PreferredFree;
    }

    private AvailabilityStatus GetAvailability(int teacherId, long slotId)
    {
        if (!_snapshot.AvailabilityByTeacher.TryGetValue(teacherId, out var availabilityBySlot))
        {
            return AvailabilityStatus.Unavailable;
        }

        return availabilityBySlot.TryGetValue(slotId, out var status)
            ? status
            : AvailabilityStatus.Unavailable;
    }
}
