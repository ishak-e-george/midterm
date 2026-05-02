-- ============================================================
--  SCHOOL TIMETABLE SYSTEM
--  SQL Server Schema  |  Full CREATE TABLE statements
--  Business rules locked: 2025
-- ============================================================
--  Sections:
--    1.  Core school calendar
--    2.  Subject domain
--    3.  Class / section domain
--    4.  Teacher domain
--    5.  Timetable domain
--    6.  Constraint registry
--    7.  Audit / conflict log
--    8.  Unique constraints summary
--    9.  Recommended indexes
--   10.  Reference data seed
-- ============================================================

USE SchoolTimetableDB;
GO

-- ============================================================
-- 1. CORE SCHOOL CALENDAR
-- ============================================================

-- academic_years
-- One row per school year (e.g. 2025/2026).
CREATE TABLE academic_years (
    academic_year_id    INT             NOT NULL IDENTITY(1,1),
    name                NVARCHAR(20)    NOT NULL,   -- '2025/2026'
    start_date          DATE            NOT NULL,
    end_date            DATE            NOT NULL,
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_academic_years       PRIMARY KEY (academic_year_id),
    CONSTRAINT UQ_academic_years_name  UNIQUE      (name),
    CONSTRAINT CK_academic_years_dates CHECK       (end_date > start_date)
);
GO

-- terms
-- Each academic year is divided into terms (Term 1, Term 2, …).
CREATE TABLE terms (
    term_id             INT             NOT NULL IDENTITY(1,1),
    academic_year_id    INT             NOT NULL,
    name                NVARCHAR(30)    NOT NULL,   -- 'Term 1'
    start_date          DATE            NOT NULL,
    end_date            DATE            NOT NULL,
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_terms              PRIMARY KEY (term_id),
    CONSTRAINT FK_terms_academic_year FOREIGN KEY (academic_year_id)
        REFERENCES academic_years (academic_year_id),
    CONSTRAINT UQ_terms_name_year    UNIQUE (academic_year_id, name),
    CONSTRAINT CK_terms_dates        CHECK  (end_date > start_date)
);
GO

-- school_days
-- Monday–Friday stored as rows. day_order drives sort order.
-- Storing in DB avoids hard-coding weekdays in application code.
CREATE TABLE school_days (
    day_id              TINYINT         NOT NULL,   -- 1=Mon … 5=Fri
    name                NVARCHAR(15)    NOT NULL,   -- 'Monday'
    day_order           TINYINT         NOT NULL,
    is_active           BIT             NOT NULL DEFAULT 1,

    CONSTRAINT PK_school_days         PRIMARY KEY (day_id),
    CONSTRAINT UQ_school_days_name    UNIQUE      (name),
    CONSTRAINT UQ_school_days_order   UNIQUE      (day_order),
    CONSTRAINT CK_school_days_range   CHECK       (day_id BETWEEN 1 AND 7)
);
GO

-- periods
-- 6 periods per day (P1–P6). Times are stored so UI can display them.
CREATE TABLE periods (
    period_id           TINYINT         NOT NULL,   -- 1 … 6
    period_number       TINYINT         NOT NULL,
    start_time          TIME(0)         NOT NULL,
    end_time            TIME(0)         NOT NULL,
    label               NVARCHAR(10)    NULL,        -- 'P1', 'Morning 1', etc.
    is_active           BIT             NOT NULL DEFAULT 1,

    CONSTRAINT PK_periods             PRIMARY KEY (period_id),
    CONSTRAINT UQ_periods_number      UNIQUE      (period_number),
    CONSTRAINT CK_periods_time        CHECK       (end_time > start_time),
    CONSTRAINT CK_periods_range       CHECK       (period_number BETWEEN 1 AND 6)
);
GO


-- ============================================================
-- 2. SUBJECT DOMAIN
-- ============================================================

-- subject_fields
-- Groups subjects into teaching fields (Mathematics, Science, Languages…).
-- A teacher belongs to one or more fields; they can only teach subjects
-- inside their field(s).
CREATE TABLE subject_fields (
    field_id            INT             NOT NULL IDENTITY(1,1),
    field_name          NVARCHAR(60)    NOT NULL,
    description         NVARCHAR(255)   NULL,
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_subject_fields      PRIMARY KEY (field_id),
    CONSTRAINT UQ_subject_fields_name UNIQUE      (field_name)
);
GO

-- subjects
-- Master list of all subjects taught at the school.
-- priority_level: 1=Major (Math/Science/Physics), 2=Important,  3=Lower priority
-- is_major_subject: drives scheduling order (major subjects placed first).
CREATE TABLE subjects (
    subject_id          INT             NOT NULL IDENTITY(1,1),
    subject_code        NVARCHAR(20)    NOT NULL,   -- 'MATH101'
    subject_name        NVARCHAR(80)    NOT NULL,
    field_id            INT             NOT NULL,
    priority_level      TINYINT         NOT NULL DEFAULT 2,  -- 1/2/3
    is_major_subject    BIT             NOT NULL DEFAULT 0,
    allow_double_period BIT             NOT NULL DEFAULT 1,  -- can it be double-blocked?
    max_daily_periods   TINYINT         NOT NULL DEFAULT 2,  -- HARD: max consecutive in 1 day
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_subjects            PRIMARY KEY (subject_id),
    CONSTRAINT UQ_subjects_code       UNIQUE      (subject_code),
    CONSTRAINT FK_subjects_field      FOREIGN KEY (field_id)
        REFERENCES subject_fields (field_id),
    CONSTRAINT CK_subjects_priority   CHECK       (priority_level IN (1, 2, 3)),
    CONSTRAINT CK_subjects_max_daily  CHECK       (max_daily_periods BETWEEN 1 AND 2)
    -- Hard rule §4: max 2 consecutive periods; never 3 in a row.
    -- max_daily_periods is capped at 2 in the CHECK constraint.
);
GO


-- ============================================================
-- 3. CLASS / SECTION DOMAIN
-- ============================================================

-- grades
-- Grade 6, Grade 7, Grade 8, …
CREATE TABLE grades (
    grade_id            INT             NOT NULL IDENTITY(1,1),
    grade_name          NVARCHAR(40)    NOT NULL,   -- 'Grade 6'
    grade_order         TINYINT         NOT NULL,   -- for sorting in UI
    is_active           BIT             NOT NULL DEFAULT 1,

    CONSTRAINT PK_grades              PRIMARY KEY (grade_id),
    CONSTRAINT UQ_grades_name         UNIQUE      (grade_name),
    CONSTRAINT UQ_grades_order        UNIQUE      (grade_order)
);
GO

-- sections
-- A section is one class within a grade: Grade 6-A, Grade 6-B, …
CREATE TABLE sections (
    section_id          INT             NOT NULL IDENTITY(1,1),
    grade_id            INT             NOT NULL,
    section_code        NVARCHAR(20)    NOT NULL,   -- 'G6-A'
    section_name        NVARCHAR(60)    NOT NULL,   -- 'Grade 6 A'
    capacity            SMALLINT        NULL,
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_sections            PRIMARY KEY (section_id),
    CONSTRAINT UQ_sections_code       UNIQUE      (section_code),
    CONSTRAINT FK_sections_grade      FOREIGN KEY (grade_id)
        REFERENCES grades (grade_id)
);
GO

-- section_subject_requirements
-- Defines how many periods per week each section needs for each subject.
-- The scheduler reads this table to know what to place.
--
-- Hard rules enforced here:
--   §3  SUM(weekly_periods_required) per section per term <= 30
--   §4  max_block_size <= 2
--   §4  allow_double_period controls whether a 2-block is permitted
CREATE TABLE section_subject_requirements (
    requirement_id              INT         NOT NULL IDENTITY(1,1),
    term_id                     INT         NOT NULL,
    section_id                  INT         NOT NULL,
    subject_id                  INT         NOT NULL,
    weekly_periods_required     TINYINT     NOT NULL,   -- e.g. 5
    min_block_size              TINYINT     NOT NULL DEFAULT 1,
    max_block_size              TINYINT     NOT NULL DEFAULT 2,
    allow_double_period         BIT         NOT NULL DEFAULT 1,
    -- If 0, every block is size 1 (Sport, Art that must be single periods).
    priority_weight             TINYINT     NOT NULL DEFAULT 5, -- 1–10, used in greedy sort
    is_required                 BIT         NOT NULL DEFAULT 1,
    notes                       NVARCHAR(255) NULL,
    created_at                  DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at                  DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_ssr                 PRIMARY KEY (requirement_id),
    CONSTRAINT UQ_ssr_section_subject UNIQUE      (term_id, section_id, subject_id),
    CONSTRAINT FK_ssr_term            FOREIGN KEY (term_id)
        REFERENCES terms (term_id),
    CONSTRAINT FK_ssr_section         FOREIGN KEY (section_id)
        REFERENCES sections (section_id),
    CONSTRAINT FK_ssr_subject         FOREIGN KEY (subject_id)
        REFERENCES subjects (subject_id),
    CONSTRAINT CK_ssr_weekly_max      CHECK       (weekly_periods_required BETWEEN 1 AND 30),
    CONSTRAINT CK_ssr_block_max       CHECK       (max_block_size IN (1, 2)),
    CONSTRAINT CK_ssr_block_min       CHECK       (min_block_size BETWEEN 1 AND 2)
    -- NOTE: Application layer must also enforce:
    --   SUM(weekly_periods_required) per (term_id, section_id) <= 30
    -- This cross-row constraint is enforced in the pre-scheduling validator.
);
GO


-- ============================================================
-- 4. TEACHER DOMAIN
-- ============================================================

-- teachers
-- Each teacher row stores three workload limits:
--   contract_max_periods_per_week  = legal/HR ceiling (30 default)
--   effective_max_periods_per_week = scheduling ceiling (25 default,
--                                    because 1 break/day × 5 days = 5 free)
--   max_periods_per_day            = 5 (hard rule §6, §7)
CREATE TABLE teachers (
    teacher_id                      INT             NOT NULL IDENTITY(1,1),
    teacher_code                    NVARCHAR(20)    NOT NULL,   -- 'TCH001'
    full_name                       NVARCHAR(100)   NOT NULL,
    email                           NVARCHAR(150)   NULL,
    phone                           NVARCHAR(30)    NULL,
    employment_type                 NVARCHAR(10)    NOT NULL DEFAULT 'FullTime',
    -- 'FullTime' | 'PartTime'
    contract_max_periods_per_week   TINYINT         NOT NULL DEFAULT 30,
    effective_max_periods_per_week  TINYINT         NOT NULL DEFAULT 25,
    -- Hard rule §8: max 25 scheduled periods/week when daily break is enforced.
    max_periods_per_day             TINYINT         NOT NULL DEFAULT 5,
    -- Hard rule §7: max 5 teaching periods/day (leaves 1 free period).
    is_active                       BIT             NOT NULL DEFAULT 1,
    notes                           NVARCHAR(255)   NULL,
    created_at                      DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at                      DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_teachers                  PRIMARY KEY (teacher_id),
    CONSTRAINT UQ_teachers_code             UNIQUE      (teacher_code),
    CONSTRAINT CK_teachers_employment       CHECK       (employment_type IN ('FullTime', 'PartTime')),
    CONSTRAINT CK_teachers_contract_max     CHECK       (contract_max_periods_per_week BETWEEN 1 AND 30),
    CONSTRAINT CK_teachers_effective_max    CHECK       (effective_max_periods_per_week BETWEEN 1 AND 30),
    CONSTRAINT CK_teachers_daily_max        CHECK       (max_periods_per_day BETWEEN 1 AND 5),
    CONSTRAINT CK_teachers_effective_lte_contract
        CHECK (effective_max_periods_per_week <= contract_max_periods_per_week)
);
GO

-- teacher_fields
-- Links a teacher to the field(s) they belong to.
-- Hard rule §5: teacher can only be assigned subjects inside their field(s).
CREATE TABLE teacher_fields (
    teacher_id          INT             NOT NULL,
    field_id            INT             NOT NULL,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_teacher_fields      PRIMARY KEY (teacher_id, field_id),
    CONSTRAINT FK_tf_teacher          FOREIGN KEY (teacher_id)
        REFERENCES teachers (teacher_id),
    CONSTRAINT FK_tf_field            FOREIGN KEY (field_id)
        REFERENCES subject_fields (field_id)
);
GO

-- teacher_subjects
-- Fine-grained control: even within a field, a teacher may teach only
-- some subjects (e.g. Science field teacher who only teaches Biology, not Physics).
-- Hard rule §5: both teacher_fields AND teacher_subjects must pass.
CREATE TABLE teacher_subjects (
    teacher_id              INT             NOT NULL,
    subject_id              INT             NOT NULL,
    can_teach               BIT             NOT NULL DEFAULT 1,
    priority_preference     TINYINT         NOT NULL DEFAULT 5, -- 1=best fit, 10=last resort
    created_at              DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_teacher_subjects    PRIMARY KEY (teacher_id, subject_id),
    CONSTRAINT FK_ts_teacher          FOREIGN KEY (teacher_id)
        REFERENCES teachers (teacher_id),
    CONSTRAINT FK_ts_subject          FOREIGN KEY (subject_id)
        REFERENCES subjects (subject_id)
    -- NOTE: Application layer must also check teacher_fields to confirm
    -- the subject's field matches one of the teacher's assigned fields.
);
GO

-- teacher_availability
-- Records each teacher's weekly availability per term.
-- Part-time teachers only mark their available slots; everything
-- else defaults to "Unavailable" in the scheduler.
--
-- Status values and scheduling behaviour (hard rule §8):
--   'Available'       → can be scheduled
--   'Unavailable'     → HARD BLOCK, never schedule
--   'Must_Be_Free'    → HARD BLOCK, teacher requested this (e.g. admin duty)
--   'Preferred_Free'  → SOFT preference, avoid but permitted if no alternative
CREATE TABLE teacher_availability (
    availability_id     INT             NOT NULL IDENTITY(1,1),
    term_id             INT             NOT NULL,
    teacher_id          INT             NOT NULL,
    day_id              TINYINT         NOT NULL,
    period_id           TINYINT         NOT NULL,
    status              NVARCHAR(20)    NOT NULL DEFAULT 'Available',
    notes               NVARCHAR(255)   NULL,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_teacher_availability        PRIMARY KEY (availability_id),
    CONSTRAINT UQ_teacher_availability_slot   UNIQUE (term_id, teacher_id, day_id, period_id),
    CONSTRAINT FK_ta_term                     FOREIGN KEY (term_id)
        REFERENCES terms (term_id),
    CONSTRAINT FK_ta_teacher                  FOREIGN KEY (teacher_id)
        REFERENCES teachers (teacher_id),
    CONSTRAINT FK_ta_day                      FOREIGN KEY (day_id)
        REFERENCES school_days (day_id),
    CONSTRAINT FK_ta_period                   FOREIGN KEY (period_id)
        REFERENCES periods (period_id),
    CONSTRAINT CK_ta_status                   CHECK (status IN (
        'Available', 'Unavailable', 'Must_Be_Free', 'Preferred_Free'))
);
GO


-- ============================================================
-- 5. TIMETABLE DOMAIN
-- ============================================================

-- timetables
-- One row per generated timetable.  Many drafts may exist per term;
-- only one can be 'Published' at a time (enforced by unique filtered index).
CREATE TABLE timetables (
    timetable_id        INT             NOT NULL IDENTITY(1,1),
    term_id             INT             NOT NULL,
    name                NVARCHAR(80)    NOT NULL,
    status              NVARCHAR(20)    NOT NULL DEFAULT 'Draft',
    -- 'Draft' | 'Generated' | 'UnderReview' | 'Approved' | 'Published' | 'Archived'
    generation_notes    NVARCHAR(500)   NULL,
    score               INT             NULL,   -- timetable quality score (start 1000, subtract penalties)
    created_by          INT             NULL,   -- FK to a users table if auth is added
    approved_by         INT             NULL,
    approved_at         DATETIME2       NULL,
    published_at        DATETIME2       NULL,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_timetables          PRIMARY KEY (timetable_id),
    CONSTRAINT FK_tt_term             FOREIGN KEY (term_id)
        REFERENCES terms (term_id),
    CONSTRAINT CK_tt_status           CHECK (status IN (
        'Draft','Generated','UnderReview','Approved','Published','Archived'))
);
GO

-- Filtered unique index: only one Published timetable per term.
CREATE UNIQUE INDEX UQ_timetables_one_published
    ON timetables (term_id)
    WHERE status = 'Published';
GO

-- timetable_entries
-- The heart of the system. One row = one lesson slot.
-- Each row represents: section X teaches subject Y with teacher Z
-- on day D at period P within timetable T.
--
-- Hard constraints enforced by UNIQUE indexes (§9, §10):
--   UQ1: section cannot have 2 subjects at same time
--   UQ2: teacher cannot teach 2 sections at same time
--
-- block_id groups consecutive double-period entries together so
-- the UI can render them as one merged cell.
-- is_locked: when true, the scheduler must not move this entry.
CREATE TABLE timetable_entries (
    entry_id            INT             NOT NULL IDENTITY(1,1),
    timetable_id        INT             NOT NULL,
    section_id          INT             NOT NULL,
    day_id              TINYINT         NOT NULL,
    period_id           TINYINT         NOT NULL,
    subject_id          INT             NULL,   -- NULL for Free/Break slots
    teacher_id          INT             NULL,   -- NULL for Free/Break slots
    room_id             INT             NULL,   -- nullable; rooms deferred to Phase 9
    block_id            NVARCHAR(20)    NULL,   -- e.g. 'BLK-00023', links double-periods
    entry_type          NVARCHAR(15)    NOT NULL DEFAULT 'Lesson',
    -- 'Lesson' | 'Free' | 'Break' | 'Activity' | 'Exam'
    is_locked           BIT             NOT NULL DEFAULT 0,
    locked_by_user_id   INT             NULL,
    locked_at           DATETIME2       NULL,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    updated_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_timetable_entries       PRIMARY KEY (entry_id),
    CONSTRAINT FK_te_timetable            FOREIGN KEY (timetable_id)
        REFERENCES timetables (timetable_id),
    CONSTRAINT FK_te_section              FOREIGN KEY (section_id)
        REFERENCES sections (section_id),
    CONSTRAINT FK_te_day                  FOREIGN KEY (day_id)
        REFERENCES school_days (day_id),
    CONSTRAINT FK_te_period               FOREIGN KEY (period_id)
        REFERENCES periods (period_id),
    CONSTRAINT FK_te_subject              FOREIGN KEY (subject_id)
        REFERENCES subjects (subject_id),
    CONSTRAINT FK_te_teacher              FOREIGN KEY (teacher_id)
        REFERENCES teachers (teacher_id),
    CONSTRAINT CK_te_entry_type          CHECK (entry_type IN (
        'Lesson','Free','Break','Activity','Exam')),
    CONSTRAINT CK_te_lock_consistency    CHECK (
        (is_locked = 0 AND locked_by_user_id IS NULL AND locked_at IS NULL)
        OR (is_locked = 1 AND locked_at IS NOT NULL))
);
GO

-- HARD RULE §9: Section cannot have two lessons at the same time.
CREATE UNIQUE INDEX UQ_te_section_slot
    ON timetable_entries (timetable_id, section_id, day_id, period_id);
GO

-- HARD RULE §10: Teacher cannot teach two sections at the same time.
-- Filtered index excludes rows where teacher_id is NULL (Free/Break slots).
CREATE UNIQUE INDEX UQ_te_teacher_slot
    ON timetable_entries (timetable_id, teacher_id, day_id, period_id)
    WHERE teacher_id IS NOT NULL;
GO


-- ============================================================
-- 6. CONSTRAINT REGISTRY
-- ============================================================

-- timetable_constraints
-- Stores every scheduling rule as a row so they can be toggled,
-- tuned, or documented without changing application code.
-- constraint_type: 'Hard' = never break | 'Soft' = try to respect.
CREATE TABLE timetable_constraints (
    constraint_id       INT             NOT NULL IDENTITY(1,1),
    constraint_code     NVARCHAR(60)    NOT NULL,   -- 'MAX_SUBJECT_CONSECUTIVE'
    constraint_name     NVARCHAR(120)   NOT NULL,
    constraint_type     NVARCHAR(5)     NOT NULL,   -- 'Hard' | 'Soft'
    constraint_value    NVARCHAR(50)    NULL,        -- the rule value, e.g. '2', '25', '5'
    penalty_points      INT             NOT NULL DEFAULT 0,
    -- How many points to subtract from the timetable score if violated.
    description         NVARCHAR(500)   NULL,
    is_active           BIT             NOT NULL DEFAULT 1,
    created_at          DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_timetable_constraints     PRIMARY KEY (constraint_id),
    CONSTRAINT UQ_tc_code                   UNIQUE      (constraint_code),
    CONSTRAINT CK_tc_type                   CHECK       (constraint_type IN ('Hard','Soft'))
);
GO


-- ============================================================
-- 7. AUDIT / CONFLICT LOG
-- ============================================================

-- timetable_conflicts
-- Every violation found by the conflict-detection service is logged here.
-- Hard conflicts block publishing; Soft conflicts produce warnings.
CREATE TABLE timetable_conflicts (
    conflict_id         INT             NOT NULL IDENTITY(1,1),
    timetable_id        INT             NOT NULL,
    conflict_code       NVARCHAR(60)    NOT NULL,   -- 'TEACHER_DOUBLE_BOOKED'
    severity            NVARCHAR(5)     NOT NULL,   -- 'Hard' | 'Soft'
    description         NVARCHAR(500)   NOT NULL,
    -- Contextual references (all nullable because not every conflict has all):
    section_id          INT             NULL,
    teacher_id          INT             NULL,
    subject_id          INT             NULL,
    day_id              TINYINT         NULL,
    period_id           TINYINT         NULL,
    entry_id_1          INT             NULL,   -- first conflicting entry
    entry_id_2          INT             NULL,   -- second conflicting entry (if applicable)
    is_resolved         BIT             NOT NULL DEFAULT 0,
    resolved_at         DATETIME2       NULL,
    resolved_by         INT             NULL,
    detected_at         DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_timetable_conflicts     PRIMARY KEY (conflict_id),
    CONSTRAINT FK_tc_timetable            FOREIGN KEY (timetable_id)
        REFERENCES timetables (timetable_id),
    CONSTRAINT FK_tconf_section           FOREIGN KEY (section_id)
        REFERENCES sections (section_id),
    CONSTRAINT FK_tconf_teacher           FOREIGN KEY (teacher_id)
        REFERENCES teachers (teacher_id),
    CONSTRAINT FK_tconf_subject           FOREIGN KEY (subject_id)
        REFERENCES subjects (subject_id),
    CONSTRAINT CK_tconf_severity         CHECK (severity IN ('Hard','Soft'))
);
GO


-- ============================================================
-- 8. UNIQUE CONSTRAINTS SUMMARY
-- ============================================================
--
--  Table                         Constraint / Index
--  ─────────────────────────────────────────────────────────
--  academic_years                UNIQUE (name)
--  terms                         UNIQUE (academic_year_id, name)
--  school_days                   UNIQUE (name), UNIQUE (day_order)
--  periods                       UNIQUE (period_number)
--  subject_fields                UNIQUE (field_name)
--  subjects                      UNIQUE (subject_code)
--  grades                        UNIQUE (grade_name), UNIQUE (grade_order)
--  sections                      UNIQUE (section_code)
--  section_subject_requirements  UNIQUE (term_id, section_id, subject_id)
--  teachers                      UNIQUE (teacher_code)
--  teacher_fields                PK is (teacher_id, field_id)
--  teacher_subjects              PK is (teacher_id, subject_id)
--  teacher_availability          UNIQUE (term_id, teacher_id, day_id, period_id)
--  timetables                    Filtered UNIQUE (term_id) WHERE status='Published'
--  timetable_entries             UNIQUE (timetable_id, section_id, day_id, period_id)
--                                Filtered UNIQUE (timetable_id, teacher_id, day_id, period_id)
--                                  WHERE teacher_id IS NOT NULL
--  timetable_constraints         UNIQUE (constraint_code)
--


-- ============================================================
-- 9. RECOMMENDED INDEXES
-- ============================================================

-- Find all entries for a section (class timetable view)
CREATE INDEX IX_te_timetable_section
    ON timetable_entries (timetable_id, section_id)
    INCLUDE (day_id, period_id, subject_id, teacher_id, entry_type, is_locked);
GO

-- Find all entries for a teacher (teacher timetable view)
CREATE INDEX IX_te_timetable_teacher
    ON timetable_entries (timetable_id, teacher_id)
    INCLUDE (day_id, period_id, section_id, subject_id, entry_type);
GO

-- Find requirements for a section within a term (scheduler reads this heavily)
CREATE INDEX IX_ssr_term_section
    ON section_subject_requirements (term_id, section_id)
    INCLUDE (subject_id, weekly_periods_required, max_block_size, allow_double_period, priority_weight);
GO

-- Find teacher availability for scheduling
CREATE INDEX IX_ta_term_teacher
    ON teacher_availability (term_id, teacher_id)
    INCLUDE (day_id, period_id, status);
GO

-- Find teacher subjects (qualification check during scheduling)
CREATE INDEX IX_ts_subject
    ON teacher_subjects (subject_id, can_teach)
    INCLUDE (teacher_id, priority_preference);
GO

-- Find active conflicts for a timetable
CREATE INDEX IX_tc_timetable_unresolved
    ON timetable_conflicts (timetable_id, is_resolved)
    INCLUDE (conflict_code, severity, section_id, teacher_id, day_id, period_id);
GO


-- ============================================================
-- 10. REFERENCE DATA SEED
-- ============================================================

-- School days (Monday=1 … Friday=5)
INSERT INTO school_days (day_id, name, day_order, is_active) VALUES
(1, 'Monday',    1, 1),
(2, 'Tuesday',   2, 1),
(3, 'Wednesday', 3, 1),
(4, 'Thursday',  4, 1),
(5, 'Friday',    5, 1);
GO

-- Periods  (6 per day, 1 hour each)
INSERT INTO periods (period_id, period_number, start_time, end_time, label) VALUES
(1, 1, '08:00', '09:00', 'P1'),
(2, 2, '09:00', '10:00', 'P2'),
(3, 3, '10:00', '11:00', 'P3'),
(4, 4, '11:00', '12:00', 'P4'),
(5, 5, '12:00', '13:00', 'P5'),
(6, 6, '13:00', '14:00', 'P6');
GO

-- Constraint registry (all hard rules §12 + soft rules §13)
INSERT INTO timetable_constraints
    (constraint_code, constraint_name, constraint_type, constraint_value, penalty_points, description)
VALUES
-- Hard rules
('SECTION_NO_DOUBLE_SLOT',
 'Section cannot have two subjects in the same period',
 'Hard', NULL, 500,
 'Enforced by DB unique index. Scheduler must never produce this.'),

('TEACHER_NO_DOUBLE_SLOT',
 'Teacher cannot teach two sections in the same period',
 'Hard', NULL, 500,
 'Enforced by DB filtered unique index. Scheduler must never produce this.'),

('TEACHER_QUALIFIED',
 'Teacher must be qualified for the assigned subject',
 'Hard', NULL, 500,
 'teacher_subjects.can_teach = 1 AND teacher_fields must match subject field.'),

('TEACHER_FIELD_MATCH',
 'Teacher field must match subject field',
 'Hard', NULL, 500,
 'teacher_fields.field_id must equal subjects.field_id.'),

('TEACHER_AVAILABILITY',
 'Teacher cannot be scheduled during Unavailable or Must_Be_Free periods',
 'Hard', NULL, 500,
 'status IN (Unavailable, Must_Be_Free) = hard block.'),

('TEACHER_DAILY_BREAK',
 'Teacher must have at least 1 free period per working day',
 'Hard', '1',  200,
 'Each day: assigned_periods <= max_periods_per_day (default 5 of 6).'),

('TEACHER_MAX_DAILY',
 'Teacher daily teaching load cannot exceed max_periods_per_day',
 'Hard', '5',  300,
 'Default 5. Counted per day per teacher across all sections.'),

('TEACHER_MAX_WEEKLY',
 'Teacher weekly load cannot exceed effective_max_periods_per_week',
 'Hard', '25', 300,
 'Default 25 when daily break is mandatory (5 periods/day × 5 days).'),

('SECTION_MAX_WEEKLY',
 'Section weekly subject hours cannot exceed 30',
 'Hard', '30', 300,
 'SUM(weekly_periods_required) per term+section must be <= 30.'),

('SUBJECT_MAX_CONSECUTIVE',
 'Same subject cannot appear more than 2 consecutive periods in a day',
 'Hard', '2',  300,
 'E.g. Math P1+P2 OK.  Math P1+P2+P3 INVALID.'),

('SUBJECT_SAME_DAY_CONSECUTIVE',
 'If same subject appears twice in one day, the two slots must be consecutive',
 'Hard', NULL, 300,
 'Math P1 + Math P3 on Monday is INVALID. Must be P1+P2 or P2+P3 etc.'),

('SUBJECT_HOURS_SATISFIED',
 'Required weekly subject hours must be fully placed in the timetable',
 'Hard', NULL, 300,
 'COUNT(entries) per subject+section must equal weekly_periods_required.'),

-- Soft rules
('MAJOR_EARLY_PERIODS',
 'Major subjects should be placed in earlier periods (prefer P1–P3)',
 'Soft', '3',   30,
 'is_major_subject = 1 should be placed in periods 1, 2, or 3 when possible.'),

('MAJOR_DISTRIBUTED',
 'Major subjects should be spread across the week, not piled on one day',
 'Soft', NULL,  25,
 'Avoid scheduling two major-subject double-periods on the same day.'),

('TEACHER_PREFERRED_FREE',
 'Respect teacher preferred-free period requests when possible',
 'Soft', NULL,  20,
 'status = Preferred_Free: avoid scheduling, but permitted if no alternative.'),

('TEACHER_CONSECUTIVE_LIMIT',
 'Avoid giving teachers too many consecutive teaching periods',
 'Soft', '4',   15,
 'Prefer to insert a break before the teacher reaches 4 consecutive periods.'),

('LIGHTER_SUBJECTS_LATE',
 'Lighter subjects (Art, Sport, priority 3) should be placed later in the day',
 'Soft', '5',   15,
 'priority_level = 3 should prefer periods 5–6.');
GO

-- ============================================================
-- END OF SCHEMA
-- ============================================================
-- Next steps:
--   1. Insert academic_years and terms rows for your current year.
--   2. Insert subject_fields and subjects for your school.
--   3. Insert grades, sections, and section_subject_requirements.
--   4. Insert teachers, teacher_fields, teacher_subjects.
--   5. Insert teacher_availability for every teacher × day × period.
--   6. Create a timetable row (status='Draft') and run the greedy scheduler.
-- ============================================================
