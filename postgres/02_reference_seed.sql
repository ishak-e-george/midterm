BEGIN;

INSERT INTO school_days (day_id, name, day_order, is_active)
VALUES
    (1, 'Monday', 1, true),
    (2, 'Tuesday', 2, true),
    (3, 'Wednesday', 3, true),
    (4, 'Thursday', 4, true),
    (5, 'Friday', 5, true),
    (6, 'Saturday', 6, true),
    (7, 'Sunday', 7, true)
ON CONFLICT (day_id) DO UPDATE
SET
    name = EXCLUDED.name,
    day_order = EXCLUDED.day_order,
    is_active = EXCLUDED.is_active;

INSERT INTO timetable_profiles (
    profile_name,
    days_per_week,
    periods_per_day,
    daily_teacher_breaks,
    max_consecutive_subject,
    is_active
)
VALUES
    ('Standard 5x6', 5, 6, 1, 2, true)
ON CONFLICT (profile_name) DO UPDATE
SET
    days_per_week = EXCLUDED.days_per_week,
    periods_per_day = EXCLUDED.periods_per_day,
    daily_teacher_breaks = EXCLUDED.daily_teacher_breaks,
    max_consecutive_subject = EXCLUDED.max_consecutive_subject,
    is_active = EXCLUDED.is_active;

INSERT INTO timetable_profile_days (
    profile_id,
    day_id,
    day_order,
    is_teaching_day
)
SELECT
    tp.profile_id,
    v.day_id,
    v.day_order,
    true
FROM timetable_profiles tp
JOIN (
    VALUES
        (1, 1),
        (2, 2),
        (3, 3),
        (4, 4),
        (5, 5)
) AS v(day_id, day_order)
    ON true
WHERE tp.profile_name = 'Standard 5x6'
ON CONFLICT (profile_id, day_id) DO UPDATE
SET
    day_order = EXCLUDED.day_order,
    is_teaching_day = EXCLUDED.is_teaching_day;

INSERT INTO timetable_profile_periods (
    profile_id,
    period_number,
    start_time,
    end_time,
    label,
    is_teaching_period
)
SELECT
    tp.profile_id,
    v.period_number,
    v.start_time,
    v.end_time,
    v.label,
    true
FROM timetable_profiles tp
JOIN (
    VALUES
        (1, '08:00'::time, '09:00'::time, 'P1'),
        (2, '09:00'::time, '10:00'::time, 'P2'),
        (3, '10:00'::time, '11:00'::time, 'P3'),
        (4, '11:00'::time, '12:00'::time, 'P4'),
        (5, '12:00'::time, '13:00'::time, 'P5'),
        (6, '13:00'::time, '14:00'::time, 'P6')
) AS v(period_number, start_time, end_time, label)
    ON true
WHERE tp.profile_name = 'Standard 5x6'
ON CONFLICT (profile_id, period_number) DO UPDATE
SET
    start_time = EXCLUDED.start_time,
    end_time = EXCLUDED.end_time,
    label = EXCLUDED.label,
    is_teaching_period = EXCLUDED.is_teaching_period;

INSERT INTO timetable_constraints (
    constraint_code,
    constraint_name,
    constraint_type,
    constraint_value,
    penalty_points,
    description
)
VALUES
    ('SECTION_NO_DOUBLE_SLOT', 'Section cannot have two subjects in the same slot', 'Hard', NULL, 500, 'Enforced by DB unique index on timetable_id, section_id, and slot_id.'),
    ('TEACHER_NO_DOUBLE_SLOT', 'Teacher cannot teach two sections in the same slot', 'Hard', NULL, 500, 'Enforced by DB partial unique index on timetable_id, teacher_id, and slot_id.'),
    ('TEACHER_QUALIFIED', 'Teacher must be qualified for the assigned subject', 'Hard', NULL, 500, 'teacher_subjects.can_teach = true and teacher_fields must match the subject field.'),
    ('TEACHER_FIELD_MATCH', 'Teacher field must match subject field', 'Hard', NULL, 500, 'teacher_fields.field_id must equal subjects.field_id.'),
    ('TEACHER_AVAILABILITY', 'Teacher cannot be scheduled during Unavailable or Must_Be_Free slots', 'Hard', NULL, 500, 'status IN (Unavailable, Must_Be_Free) is a hard block.'),
    ('TEACHER_DAILY_BREAK', 'Teacher must have the profile-required number of free periods each working day', 'Hard', 'PROFILE_DAILY_TEACHER_BREAKS', 200, 'Daily free-period requirement comes from the term timetable profile.'),
    ('TEACHER_MAX_DAILY', 'Teacher daily teaching load cannot exceed the profile-derived daily maximum', 'Hard', 'DYNAMIC_PROFILE_DAILY_MAX', 300, 'Derived from active teaching periods per day minus daily_teacher_breaks, then capped by any teacher override.'),
    ('TEACHER_MAX_WEEKLY', 'Teacher weekly load cannot exceed the profile-derived weekly maximum', 'Hard', 'DYNAMIC_PROFILE_TEACHER_MAX', 300, 'Derived from active teaching days times the profile daily maximum, then capped by contract and any teacher override.'),
    ('SECTION_MAX_WEEKLY', 'Section weekly subject hours cannot exceed the profile weekly slots', 'Hard', 'DYNAMIC_PROFILE_WEEKLY_SLOTS', 300, 'SUM(weekly_periods_required) per term and section must be <= active slots in the term profile.'),
    ('SUBJECT_MAX_CONSECUTIVE', 'Same subject cannot appear more than the allowed consecutive limit', 'Hard', 'PROFILE_MAX_CONSECUTIVE_SUBJECT', 300, 'Current starter profile uses 2. Scheduler should not place a subject more than the profile limit in a row.'),
    ('SUBJECT_SAME_DAY_CONSECUTIVE', 'If the same subject appears twice in one day, the two slots must be consecutive', 'Hard', 'true', 300, 'Same-subject gaps inside one profile day are invalid.'),
    ('SUBJECT_HOURS_SATISFIED', 'Required weekly subject hours must be fully placed in the timetable', 'Hard', NULL, 300, 'COUNT(entries) per subject and section must equal weekly_periods_required.'),
    ('MAJOR_EARLY_PERIODS', 'Major subjects should be placed in earlier periods when possible', 'Soft', 'EARLY_PROFILE_PERIODS', 30, 'Major subjects should prefer the earlier teaching periods defined by the profile.'),
    ('MAJOR_DISTRIBUTED', 'Major subjects should be spread across the week', 'Soft', NULL, 25, 'Avoid scheduling multiple major double-periods on the same day for one section.'),
    ('TEACHER_PREFERRED_FREE', 'Respect teacher preferred-free slot requests when possible', 'Soft', NULL, 20, 'Avoid Preferred_Free slots when an alternative exists.'),
    ('TEACHER_CONSECUTIVE_LIMIT', 'Avoid giving teachers too many consecutive teaching periods', 'Soft', '4', 15, 'Prefer a break before a teacher reaches four consecutive teaching periods.'),
    ('LIGHTER_SUBJECTS_LATE', 'Lighter subjects should prefer later periods', 'Soft', 'LATE_PROFILE_PERIODS', 15, 'Priority-3 subjects such as Art and Sport should prefer later teaching periods in the profile.')
ON CONFLICT (constraint_code) DO UPDATE
SET
    constraint_name = EXCLUDED.constraint_name,
    constraint_type = EXCLUDED.constraint_type,
    constraint_value = EXCLUDED.constraint_value,
    penalty_points = EXCLUDED.penalty_points,
    description = EXCLUDED.description,
    is_active = true;

COMMIT;
