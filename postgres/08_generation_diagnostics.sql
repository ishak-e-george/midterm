\echo ==== Latest Timetable Id ====
WITH latest AS (
    SELECT timetable_id, term_id, name, status, score
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT *
FROM latest;

\echo ==== Teacher Weekly Load ====
WITH latest AS (
    SELECT timetable_id, term_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT
    tch.teacher_code,
    tch.full_name,
    count(te.entry_id) AS scheduled_periods,
    coalesce(tmp.teacher_weekly_capacity, 0) AS profile_teacher_weekly_capacity,
    tch.contract_max_periods_per_week,
    tch.max_periods_per_week_override
FROM latest l
JOIN timetables tt
    ON tt.timetable_id = l.timetable_id
JOIN v_term_profile_metrics tmp
    ON tmp.term_id = l.term_id
LEFT JOIN timetable_entries te
    ON te.timetable_id = l.timetable_id
   AND te.teacher_id IS NOT NULL
LEFT JOIN teachers tch
    ON tch.teacher_id = te.teacher_id
GROUP BY
    tch.teacher_code,
    tch.full_name,
    tmp.teacher_weekly_capacity,
    tch.contract_max_periods_per_week,
    tch.max_periods_per_week_override
ORDER BY scheduled_periods DESC, tch.teacher_code;

\echo ==== Teacher Daily Load ====
WITH latest AS (
    SELECT timetable_id, term_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT
    tch.teacher_code,
    slot.day_name,
    count(te.entry_id) AS scheduled_periods
FROM latest l
JOIN timetable_entries te
    ON te.timetable_id = l.timetable_id
JOIN teachers tch
    ON tch.teacher_id = te.teacher_id
JOIN v_term_active_slots slot
    ON slot.term_id = te.term_id
   AND slot.slot_id = te.slot_id
WHERE te.teacher_id IS NOT NULL
GROUP BY tch.teacher_code, slot.day_name, slot.day_order
ORDER BY tch.teacher_code, slot.day_order;

\echo ==== Section Weekly Coverage By Subject ====
WITH latest AS (
    SELECT timetable_id, term_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT
    sec.section_code,
    sub.subject_code,
    ssr.weekly_periods_required,
    count(te.entry_id) AS scheduled_periods,
    ssr.weekly_periods_required - count(te.entry_id) AS remaining_periods
FROM latest l
JOIN section_subject_requirements ssr
    ON ssr.term_id = l.term_id
JOIN sections sec
    ON sec.section_id = ssr.section_id
JOIN subjects sub
    ON sub.subject_id = ssr.subject_id
LEFT JOIN timetable_entries te
    ON te.timetable_id = l.timetable_id
   AND te.section_id = ssr.section_id
   AND te.subject_id = ssr.subject_id
GROUP BY
    sec.section_code,
    sub.subject_code,
    ssr.weekly_periods_required
ORDER BY sec.section_code, sub.subject_code;

\echo ==== Section Slot Fill Summary ====
WITH latest AS (
    SELECT timetable_id, term_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
),
section_slots AS (
    SELECT
        sec.section_id,
        sec.section_code,
        count(slot.slot_id) AS total_slots
    FROM latest l
    CROSS JOIN sections sec
    JOIN term_time_slots slot
        ON slot.term_id = l.term_id
       AND slot.is_active = true
    GROUP BY sec.section_id, sec.section_code
)
SELECT
    ss.section_code,
    ss.total_slots,
    count(te.entry_id) AS filled_slots,
    ss.total_slots - count(te.entry_id) AS empty_slots
FROM section_slots ss
LEFT JOIN latest l
    ON true
LEFT JOIN timetable_entries te
    ON te.timetable_id = l.timetable_id
   AND te.section_id = ss.section_id
GROUP BY ss.section_code, ss.total_slots
ORDER BY ss.section_code;

\echo ==== Conflict Summary ====
WITH latest AS (
    SELECT timetable_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT
    tc.severity,
    tc.conflict_code,
    count(*) AS conflict_count
FROM latest l
JOIN timetable_conflicts tc
    ON tc.timetable_id = l.timetable_id
GROUP BY tc.severity, tc.conflict_code
ORDER BY tc.severity DESC, conflict_count DESC, tc.conflict_code;

\echo ==== Unplaced Requirements ====
WITH latest AS (
    SELECT timetable_id, term_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
)
SELECT
    sec.section_code,
    sub.subject_code,
    ssr.weekly_periods_required,
    count(te.entry_id) AS scheduled_periods,
    ssr.weekly_periods_required - count(te.entry_id) AS missing_periods
FROM latest l
JOIN section_subject_requirements ssr
    ON ssr.term_id = l.term_id
JOIN sections sec
    ON sec.section_id = ssr.section_id
JOIN subjects sub
    ON sub.subject_id = ssr.subject_id
LEFT JOIN timetable_entries te
    ON te.timetable_id = l.timetable_id
   AND te.section_id = ssr.section_id
   AND te.subject_id = ssr.subject_id
GROUP BY
    sec.section_code,
    sub.subject_code,
    ssr.weekly_periods_required
HAVING ssr.weekly_periods_required - count(te.entry_id) > 0
ORDER BY missing_periods DESC, sec.section_code, sub.subject_code;
