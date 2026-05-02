# SchoolTimetable.Scheduling

This project contains the first scheduler implementation for the timetable system.

## Current Flow

1. Load a term snapshot in bulk from PostgreSQL.
2. Validate weekly load, teacher qualification coverage, and availability presence.
3. Split subject requirements into blocks of size `1` or `2`.
4. Sort blocks by difficulty.
5. Greedily place each block using in-memory slot and teacher state.
6. Save timetable entries and conflicts in bulk.

## Current Scope

- uses the dynamic `slot_id` model
- respects teacher availability hard blocks
- respects section and teacher double-booking rules
- respects teacher daily and weekly load limits
- respects subject max daily periods
- supports locked source entries copied from an existing timetable

## Known Gaps

- no local repair/swap engine yet
- no soft-distribution optimization beyond simple scoring
- no room scheduling
- no publishing workflow or approval checks

## Entry Point

Use `ITimetableGenerationService.GenerateAsync(...)`.
