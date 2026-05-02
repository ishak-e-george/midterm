\echo ==== Latest Timetable Summary ====
SELECT
    tt.timetable_id,
    tt.name,
    tt.status,
    tt.score,
    count(DISTINCT te.entry_id) AS lesson_entries,
    count(DISTINCT tc.conflict_id) AS conflicts
FROM timetables tt
LEFT JOIN timetable_entries te
    ON te.timetable_id = tt.timetable_id
LEFT JOIN timetable_conflicts tc
    ON tc.timetable_id = tt.timetable_id
WHERE tt.term_id = 1
GROUP BY tt.timetable_id, tt.name, tt.status, tt.score
ORDER BY tt.timetable_id DESC
LIMIT 5;

\echo ==== Latest Timetable Section View ====
SELECT
    sec.section_code,
    slot.day_name,
    slot.period_number,
    sub.subject_code,
    tch.teacher_code,
    te.block_id
FROM timetable_entries te
JOIN (
    SELECT timetable_id
    FROM timetables
    WHERE term_id = 1
    ORDER BY timetable_id DESC
    LIMIT 1
) latest
    ON latest.timetable_id = te.timetable_id
JOIN sections sec
    ON sec.section_id = te.section_id
JOIN v_term_active_slots slot
    ON slot.term_id = te.term_id
   AND slot.slot_id = te.slot_id
JOIN subjects sub
    ON sub.subject_id = te.subject_id
JOIN teachers tch
    ON tch.teacher_id = te.teacher_id
WHERE te.entry_type = 'Lesson'
ORDER BY sec.section_code, slot.slot_order;
