\echo ==== Sections And Weekly Loads ====
SELECT
    sec.section_code,
    sum(ssr.weekly_periods_required) AS weekly_required
FROM section_subject_requirements ssr
JOIN sections sec
    ON sec.section_id = ssr.section_id
JOIN terms t
    ON t.term_id = ssr.term_id
WHERE t.name = 'Term 1'
GROUP BY sec.section_code
ORDER BY sec.section_code;

\echo ==== Teacher Availability Counts ====
SELECT
    tch.teacher_code,
    ta.status,
    count(*) AS slot_count
FROM teacher_availability ta
JOIN teachers tch
    ON tch.teacher_id = ta.teacher_id
JOIN terms t
    ON t.term_id = ta.term_id
WHERE t.name = 'Term 1'
GROUP BY tch.teacher_code, ta.status
ORDER BY tch.teacher_code, ta.status;

\echo ==== Teacher Subject Coverage ====
SELECT
    tch.teacher_code,
    string_agg(sub.subject_code, ', ' ORDER BY sub.subject_code) AS subjects
FROM teacher_subjects ts
JOIN teachers tch
    ON tch.teacher_id = ts.teacher_id
JOIN subjects sub
    ON sub.subject_id = ts.subject_id
WHERE ts.can_teach = true
GROUP BY tch.teacher_code
ORDER BY tch.teacher_code;
