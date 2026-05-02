BEGIN;

INSERT INTO subject_fields (field_name, description, is_active)
VALUES
    ('Mathematics', 'Mathematics teaching field', true),
    ('Sciences', 'General science teaching field', true),
    ('Languages', 'Language and literacy teaching field', true),
    ('Humanities', 'History and geography teaching field', true),
    ('Technology', 'Computer and digital literacy field', true),
    ('Arts', 'Creative arts field', true),
    ('Physical Education', 'Sports and physical education field', true)
ON CONFLICT (field_name) DO UPDATE
SET
    description = EXCLUDED.description,
    is_active = EXCLUDED.is_active;

INSERT INTO subjects (
    subject_code,
    subject_name,
    field_id,
    priority_level,
    is_major_subject,
    allow_double_period,
    max_daily_periods,
    is_active
)
SELECT
    data.subject_code,
    data.subject_name,
    sf.field_id,
    data.priority_level,
    data.is_major_subject,
    data.allow_double_period,
    data.max_daily_periods,
    true
FROM (
    VALUES
        ('MATH', 'Mathematics', 'Mathematics', 1, true, true, 2),
        ('SCI', 'Science', 'Sciences', 1, true, true, 2),
        ('ENG', 'English', 'Languages', 1, true, true, 2),
        ('ARB', 'Arabic', 'Languages', 2, false, true, 2),
        ('SOC', 'Social Studies', 'Humanities', 2, false, true, 2),
        ('ICT', 'Computer Studies', 'Technology', 2, false, true, 2),
        ('ART', 'Art', 'Arts', 3, false, false, 1),
        ('PE', 'Physical Education', 'Physical Education', 3, false, false, 1)
) AS data(subject_code, subject_name, field_name, priority_level, is_major_subject, allow_double_period, max_daily_periods)
JOIN subject_fields sf
    ON sf.field_name = data.field_name
ON CONFLICT (subject_code) DO UPDATE
SET
    subject_name = EXCLUDED.subject_name,
    field_id = EXCLUDED.field_id,
    priority_level = EXCLUDED.priority_level,
    is_major_subject = EXCLUDED.is_major_subject,
    allow_double_period = EXCLUDED.allow_double_period,
    max_daily_periods = EXCLUDED.max_daily_periods,
    is_active = EXCLUDED.is_active;

INSERT INTO grades (grade_name, grade_order, is_active)
VALUES
    ('Grade 6', 6, true),
    ('Grade 7', 7, true)
ON CONFLICT (grade_name) DO UPDATE
SET
    grade_order = EXCLUDED.grade_order,
    is_active = EXCLUDED.is_active;

INSERT INTO sections (
    grade_id,
    section_code,
    section_name,
    capacity,
    is_active
)
SELECT
    g.grade_id,
    data.section_code,
    data.section_name,
    data.capacity,
    true
FROM (
    VALUES
        ('Grade 6', 'G6-A', 'Grade 6 A', 30),
        ('Grade 6', 'G6-B', 'Grade 6 B', 30),
        ('Grade 7', 'G7-A', 'Grade 7 A', 28),
        ('Grade 7', 'G7-B', 'Grade 7 B', 28)
) AS data(grade_name, section_code, section_name, capacity)
JOIN grades g
    ON g.grade_name = data.grade_name
ON CONFLICT (section_code) DO UPDATE
SET
    grade_id = EXCLUDED.grade_id,
    section_name = EXCLUDED.section_name,
    capacity = EXCLUDED.capacity,
    is_active = EXCLUDED.is_active;

INSERT INTO teachers (
    teacher_code,
    full_name,
    email,
    phone,
    employment_type,
    contract_max_periods_per_week,
    max_periods_per_day_override,
    max_periods_per_week_override,
    is_active,
    notes
)
VALUES
    ('TCH001', 'Lina Haddad', 'lina.haddad@school.local', '70010001', 'FullTime', 30, NULL, NULL, true, 'Lead mathematics teacher'),
    ('TCH002', 'Omar Nasser', 'omar.nasser@school.local', '70010002', 'FullTime', 30, NULL, NULL, true, 'General science teacher'),
    ('TCH003', 'Sarah Khoury', 'sarah.khoury@school.local', '70010003', 'FullTime', 30, NULL, NULL, true, 'English language teacher'),
    ('TCH004', 'Maya Saab', 'maya.saab@school.local', '70010004', 'FullTime', 30, NULL, NULL, true, 'Arabic language teacher'),
    ('TCH005', 'Karim Farah', 'karim.farah@school.local', '70010005', 'FullTime', 30, NULL, NULL, true, 'Humanities teacher'),
    ('TCH006', 'Nour Issa', 'nour.issa@school.local', '70010006', 'FullTime', 30, NULL, NULL, true, 'Computer studies teacher'),
    ('TCH007', 'Rami Abouzeid', 'rami.abouzeid@school.local', '70010007', 'PartTime', 24, 4, 16, true, 'Art teacher with reduced load'),
    ('TCH008', 'Hadi Darwish', 'hadi.darwish@school.local', '70010008', 'FullTime', 30, NULL, NULL, true, 'Physical education teacher'),
    ('TCH009', 'Dalia Mourad', 'dalia.mourad@school.local', '70010009', 'FullTime', 30, NULL, NULL, true, 'Second mathematics and science support')
ON CONFLICT (teacher_code) DO UPDATE
SET
    full_name = EXCLUDED.full_name,
    email = EXCLUDED.email,
    phone = EXCLUDED.phone,
    employment_type = EXCLUDED.employment_type,
    contract_max_periods_per_week = EXCLUDED.contract_max_periods_per_week,
    max_periods_per_day_override = EXCLUDED.max_periods_per_day_override,
    max_periods_per_week_override = EXCLUDED.max_periods_per_week_override,
    is_active = EXCLUDED.is_active,
    notes = EXCLUDED.notes;

INSERT INTO teacher_fields (teacher_id, field_id)
SELECT
    t.teacher_id,
    sf.field_id
FROM (
    VALUES
        ('TCH001', 'Mathematics'),
        ('TCH002', 'Sciences'),
        ('TCH003', 'Languages'),
        ('TCH004', 'Languages'),
        ('TCH005', 'Humanities'),
        ('TCH006', 'Technology'),
        ('TCH007', 'Arts'),
        ('TCH008', 'Physical Education'),
        ('TCH009', 'Mathematics'),
        ('TCH009', 'Sciences')
) AS data(teacher_code, field_name)
JOIN teachers t
    ON t.teacher_code = data.teacher_code
JOIN subject_fields sf
    ON sf.field_name = data.field_name
ON CONFLICT (teacher_id, field_id) DO NOTHING;

INSERT INTO teacher_subjects (
    teacher_id,
    subject_id,
    can_teach,
    priority_preference
)
SELECT
    t.teacher_id,
    s.subject_id,
    true,
    data.priority_preference
FROM (
    VALUES
        ('TCH001', 'MATH', 1),
        ('TCH002', 'SCI', 1),
        ('TCH003', 'ENG', 1),
        ('TCH004', 'ARB', 1),
        ('TCH005', 'SOC', 1),
        ('TCH006', 'ICT', 1),
        ('TCH007', 'ART', 1),
        ('TCH008', 'PE', 1),
        ('TCH009', 'MATH', 2),
        ('TCH009', 'SCI', 2),
        ('TCH003', 'ARB', 6),
        ('TCH004', 'ENG', 6)
) AS data(teacher_code, subject_code, priority_preference)
JOIN teachers t
    ON t.teacher_code = data.teacher_code
JOIN subjects s
    ON s.subject_code = data.subject_code
ON CONFLICT (teacher_id, subject_id) DO UPDATE
SET
    can_teach = EXCLUDED.can_teach,
    priority_preference = EXCLUDED.priority_preference;

INSERT INTO section_subject_requirements (
    term_id,
    section_id,
    subject_id,
    weekly_periods_required,
    min_block_size,
    max_block_size,
    allow_double_period,
    priority_weight,
    is_required,
    notes
)
SELECT
    t.term_id,
    sct.section_id,
    subj.subject_id,
    data.weekly_periods_required,
    1,
    data.max_block_size,
    data.allow_double_period,
    data.priority_weight,
    true,
    data.notes
FROM (
    VALUES
        ('MATH', 5, 2, true, 10, 'Core numeracy subject'),
        ('ENG', 5, 2, true, 10, 'Core literacy subject'),
        ('ARB', 4, 2, true, 8, 'Language requirement'),
        ('SCI', 4, 2, true, 9, 'Core science subject'),
        ('SOC', 4, 2, true, 7, 'Humanities requirement'),
        ('ICT', 3, 2, true, 6, 'Technology and digital skills'),
        ('ART', 2, 1, false, 4, 'Single-period creative session'),
        ('PE', 3, 1, false, 5, 'Physical education in single periods')
) AS data(subject_code, weekly_periods_required, max_block_size, allow_double_period, priority_weight, notes)
CROSS JOIN (
    SELECT term_id
    FROM terms
    WHERE name = 'Term 1'
) t
CROSS JOIN sections sct
JOIN subjects subj
    ON subj.subject_code = data.subject_code
ON CONFLICT (term_id, section_id, subject_id) DO UPDATE
SET
    weekly_periods_required = EXCLUDED.weekly_periods_required,
    min_block_size = EXCLUDED.min_block_size,
    max_block_size = EXCLUDED.max_block_size,
    allow_double_period = EXCLUDED.allow_double_period,
    priority_weight = EXCLUDED.priority_weight,
    is_required = EXCLUDED.is_required,
    notes = EXCLUDED.notes;

INSERT INTO teacher_availability (
    term_id,
    teacher_id,
    slot_id,
    status,
    notes
)
SELECT
    t.term_id,
    tch.teacher_id,
    slot.slot_id,
    'Available',
    NULL
FROM teachers tch
CROSS JOIN (
    SELECT term_id
    FROM terms
    WHERE name = 'Term 1'
) t
JOIN term_time_slots slot
    ON slot.term_id = t.term_id
ON CONFLICT (term_id, teacher_id, slot_id) DO UPDATE
SET
    status = EXCLUDED.status,
    notes = EXCLUDED.notes;

UPDATE teacher_availability ta
SET
    status = config.status,
    notes = config.notes
FROM (
    VALUES
        ('TCH001', 6, 'Preferred_Free', 'Preparation period'),
        ('TCH001', 18, 'Preferred_Free', 'Department planning'),
        ('TCH002', 12, 'Must_Be_Free', 'Lab supervision duty'),
        ('TCH003', 24, 'Preferred_Free', 'Library club'),
        ('TCH004', 5, 'Unavailable', 'Parent meeting slot'),
        ('TCH005', 23, 'Preferred_Free', 'Student council support'),
        ('TCH006', 30, 'Must_Be_Free', 'Systems maintenance window'),
        ('TCH007', 13, 'Unavailable', 'Part-time off day'),
        ('TCH007', 14, 'Unavailable', 'Part-time off day'),
        ('TCH007', 15, 'Unavailable', 'Part-time off day'),
        ('TCH007', 16, 'Unavailable', 'Part-time off day'),
        ('TCH007', 17, 'Unavailable', 'Part-time off day'),
        ('TCH007', 18, 'Unavailable', 'Part-time off day'),
        ('TCH008', 11, 'Preferred_Free', 'Coaching preparation'),
        ('TCH009', 25, 'Preferred_Free', 'Assessment moderation')
) AS config(teacher_code, slot_order, status, notes)
JOIN teachers t
    ON t.teacher_code = config.teacher_code
JOIN term_time_slots slot
    ON slot.slot_order = config.slot_order
JOIN terms term_ref
    ON term_ref.term_id = slot.term_id
WHERE term_ref.name = 'Term 1'
  AND ta.term_id = term_ref.term_id
  AND ta.teacher_id = t.teacher_id
  AND ta.slot_id = slot.slot_id;

COMMIT;
