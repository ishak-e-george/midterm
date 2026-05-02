BEGIN;

WITH upsert_year AS (
    INSERT INTO academic_years (
        name,
        start_date,
        end_date,
        is_active
    )
    VALUES (
        '2026/2027',
        DATE '2026-09-01',
        DATE '2027-06-30',
        true
    )
    ON CONFLICT (name) DO UPDATE
    SET
        start_date = EXCLUDED.start_date,
        end_date = EXCLUDED.end_date,
        is_active = EXCLUDED.is_active
    RETURNING academic_year_id
),
resolved_year AS (
    SELECT academic_year_id
    FROM upsert_year
    UNION ALL
    SELECT ay.academic_year_id
    FROM academic_years ay
    WHERE ay.name = '2026/2027'
    LIMIT 1
),
resolved_profile AS (
    SELECT profile_id
    FROM timetable_profiles
    WHERE profile_name = 'Standard 5x6'
)
INSERT INTO terms (
    academic_year_id,
    profile_id,
    name,
    start_date,
    end_date,
    is_active
)
SELECT
    ry.academic_year_id,
    rp.profile_id,
    'Term 1',
    DATE '2026-09-01',
    DATE '2026-12-31',
    true
FROM resolved_year ry
CROSS JOIN resolved_profile rp
ON CONFLICT (academic_year_id, name) DO UPDATE
SET
    profile_id = EXCLUDED.profile_id,
    start_date = EXCLUDED.start_date,
    end_date = EXCLUDED.end_date,
    is_active = EXCLUDED.is_active;

COMMIT;

SELECT refresh_term_time_slots(t.term_id) AS slots_generated
FROM terms t
JOIN academic_years ay
    ON ay.academic_year_id = t.academic_year_id
WHERE ay.name = '2026/2027'
  AND t.name = 'Term 1';

