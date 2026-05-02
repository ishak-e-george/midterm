BEGIN;

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    NEW.updated_at := now();
    RETURN NEW;
END;
$$;

CREATE TABLE academic_years (
    academic_year_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name varchar(20) NOT NULL UNIQUE,
    start_date date NOT NULL,
    end_date date NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_academic_years_dates CHECK (end_date > start_date)
);

CREATE TABLE school_days (
    day_id smallint PRIMARY KEY,
    name varchar(15) NOT NULL UNIQUE,
    day_order smallint NOT NULL UNIQUE,
    is_active boolean NOT NULL DEFAULT true,
    CONSTRAINT ck_school_days_range CHECK (day_id BETWEEN 1 AND 7)
);

CREATE TABLE timetable_profiles (
    profile_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    profile_name varchar(80) NOT NULL UNIQUE,
    days_per_week smallint NOT NULL,
    periods_per_day smallint NOT NULL,
    daily_teacher_breaks smallint NOT NULL DEFAULT 1,
    max_consecutive_subject smallint NOT NULL DEFAULT 2,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_tp_days CHECK (days_per_week BETWEEN 1 AND 7),
    CONSTRAINT ck_tp_periods CHECK (periods_per_day BETWEEN 1 AND 12),
    CONSTRAINT ck_tp_breaks CHECK (daily_teacher_breaks BETWEEN 0 AND 4),
    CONSTRAINT ck_tp_breaks_lt_periods CHECK (daily_teacher_breaks < periods_per_day),
    CONSTRAINT ck_tp_consecutive CHECK (max_consecutive_subject BETWEEN 1 AND 3)
);

CREATE TABLE terms (
    term_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    academic_year_id integer NOT NULL REFERENCES academic_years (academic_year_id),
    profile_id integer NOT NULL REFERENCES timetable_profiles (profile_id),
    name varchar(30) NOT NULL,
    start_date date NOT NULL,
    end_date date NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_terms_name_year UNIQUE (academic_year_id, name),
    CONSTRAINT uq_terms_term_profile UNIQUE (term_id, profile_id),
    CONSTRAINT ck_terms_dates CHECK (end_date > start_date)
);

CREATE TABLE timetable_profile_days (
    profile_day_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    profile_id integer NOT NULL REFERENCES timetable_profiles (profile_id) ON DELETE CASCADE,
    day_id smallint NOT NULL REFERENCES school_days (day_id),
    day_order smallint NOT NULL,
    is_teaching_day boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_tpd_profile_day UNIQUE (profile_id, day_id),
    CONSTRAINT uq_tpd_profile_order UNIQUE (profile_id, day_order),
    CONSTRAINT uq_tpd_profile_day_id UNIQUE (profile_id, profile_day_id),
    CONSTRAINT ck_tpd_day_order CHECK (day_order BETWEEN 1 AND 7)
);

CREATE TABLE timetable_profile_periods (
    profile_period_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    profile_id integer NOT NULL REFERENCES timetable_profiles (profile_id) ON DELETE CASCADE,
    period_number smallint NOT NULL,
    start_time time(0) NOT NULL,
    end_time time(0) NOT NULL,
    label varchar(20),
    is_teaching_period boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_tpp_profile_period UNIQUE (profile_id, period_number),
    CONSTRAINT uq_tpp_profile_period_id UNIQUE (profile_id, profile_period_id),
    CONSTRAINT ck_tpp_period_number CHECK (period_number BETWEEN 1 AND 12),
    CONSTRAINT ck_tpp_time CHECK (end_time > start_time)
);

CREATE TABLE term_time_slots (
    slot_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    term_id integer NOT NULL,
    profile_id integer NOT NULL,
    profile_day_id integer NOT NULL,
    profile_period_id integer NOT NULL,
    slot_order smallint NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_tts_term_profile FOREIGN KEY (term_id, profile_id)
        REFERENCES terms (term_id, profile_id) ON DELETE CASCADE,
    CONSTRAINT fk_tts_profile_day FOREIGN KEY (profile_id, profile_day_id)
        REFERENCES timetable_profile_days (profile_id, profile_day_id),
    CONSTRAINT fk_tts_profile_period FOREIGN KEY (profile_id, profile_period_id)
        REFERENCES timetable_profile_periods (profile_id, profile_period_id),
    CONSTRAINT uq_tts_term_day_period UNIQUE (term_id, profile_day_id, profile_period_id),
    CONSTRAINT uq_tts_term_slot_order UNIQUE (term_id, slot_order),
    CONSTRAINT uq_tts_term_slot UNIQUE (term_id, slot_id),
    CONSTRAINT ck_tts_slot_order CHECK (slot_order BETWEEN 1 AND 84)
);

CREATE TABLE subject_fields (
    field_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    field_name varchar(60) NOT NULL UNIQUE,
    description varchar(255),
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE subjects (
    subject_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    subject_code varchar(20) NOT NULL UNIQUE,
    subject_name varchar(80) NOT NULL,
    field_id integer NOT NULL REFERENCES subject_fields (field_id),
    priority_level smallint NOT NULL DEFAULT 2,
    is_major_subject boolean NOT NULL DEFAULT false,
    allow_double_period boolean NOT NULL DEFAULT true,
    max_daily_periods smallint NOT NULL DEFAULT 2,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_subjects_priority CHECK (priority_level IN (1, 2, 3)),
    CONSTRAINT ck_subjects_max_daily CHECK (max_daily_periods BETWEEN 1 AND 3)
);

CREATE TABLE grades (
    grade_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    grade_name varchar(40) NOT NULL UNIQUE,
    grade_order smallint NOT NULL UNIQUE,
    is_active boolean NOT NULL DEFAULT true
);

CREATE TABLE sections (
    section_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    grade_id integer NOT NULL REFERENCES grades (grade_id),
    section_code varchar(20) NOT NULL UNIQUE,
    section_name varchar(60) NOT NULL,
    capacity smallint,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE section_subject_requirements (
    requirement_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    term_id integer NOT NULL REFERENCES terms (term_id),
    section_id integer NOT NULL REFERENCES sections (section_id),
    subject_id integer NOT NULL REFERENCES subjects (subject_id),
    weekly_periods_required smallint NOT NULL,
    min_block_size smallint NOT NULL DEFAULT 1,
    max_block_size smallint NOT NULL DEFAULT 2,
    allow_double_period boolean NOT NULL DEFAULT true,
    priority_weight smallint NOT NULL DEFAULT 5,
    is_required boolean NOT NULL DEFAULT true,
    notes varchar(255),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_ssr_section_subject UNIQUE (term_id, section_id, subject_id),
    CONSTRAINT ck_ssr_weekly_max CHECK (weekly_periods_required BETWEEN 1 AND 84),
    CONSTRAINT ck_ssr_block_max CHECK (max_block_size IN (1, 2)),
    CONSTRAINT ck_ssr_block_min CHECK (min_block_size BETWEEN 1 AND 2),
    CONSTRAINT ck_ssr_block_order CHECK (min_block_size <= max_block_size),
    CONSTRAINT ck_ssr_priority_weight CHECK (priority_weight BETWEEN 1 AND 10),
    CONSTRAINT ck_ssr_double_period_consistency CHECK (
        (allow_double_period = true AND max_block_size IN (1, 2))
        OR (allow_double_period = false AND max_block_size = 1)
    )
);

CREATE TABLE teachers (
    teacher_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    teacher_code varchar(20) NOT NULL UNIQUE,
    full_name varchar(100) NOT NULL,
    email varchar(150),
    phone varchar(30),
    employment_type varchar(10) NOT NULL DEFAULT 'FullTime',
    contract_max_periods_per_week smallint NOT NULL DEFAULT 30,
    max_periods_per_day_override smallint,
    max_periods_per_week_override smallint,
    is_active boolean NOT NULL DEFAULT true,
    notes varchar(255),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_teachers_employment CHECK (employment_type IN ('FullTime', 'PartTime')),
    CONSTRAINT ck_teachers_contract_max CHECK (contract_max_periods_per_week BETWEEN 1 AND 84),
    CONSTRAINT ck_teachers_daily_override CHECK (
        max_periods_per_day_override IS NULL OR max_periods_per_day_override BETWEEN 1 AND 12
    ),
    CONSTRAINT ck_teachers_weekly_override CHECK (
        max_periods_per_week_override IS NULL OR max_periods_per_week_override BETWEEN 1 AND 84
    ),
    CONSTRAINT ck_teachers_weekly_override_lte_contract CHECK (
        max_periods_per_week_override IS NULL
        OR max_periods_per_week_override <= contract_max_periods_per_week
    )
);

CREATE TABLE teacher_fields (
    teacher_id integer NOT NULL REFERENCES teachers (teacher_id) ON DELETE CASCADE,
    field_id integer NOT NULL REFERENCES subject_fields (field_id),
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (teacher_id, field_id)
);

CREATE TABLE teacher_subjects (
    teacher_id integer NOT NULL REFERENCES teachers (teacher_id) ON DELETE CASCADE,
    subject_id integer NOT NULL REFERENCES subjects (subject_id),
    can_teach boolean NOT NULL DEFAULT true,
    priority_preference smallint NOT NULL DEFAULT 5,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (teacher_id, subject_id),
    CONSTRAINT ck_ts_priority_preference CHECK (priority_preference BETWEEN 1 AND 10)
);

CREATE TABLE teacher_availability (
    availability_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    term_id integer NOT NULL REFERENCES terms (term_id),
    teacher_id integer NOT NULL REFERENCES teachers (teacher_id) ON DELETE CASCADE,
    slot_id bigint NOT NULL,
    status varchar(20) NOT NULL DEFAULT 'Available',
    notes varchar(255),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_ta_slot FOREIGN KEY (term_id, slot_id)
        REFERENCES term_time_slots (term_id, slot_id) ON DELETE CASCADE,
    CONSTRAINT uq_teacher_availability_slot UNIQUE (term_id, teacher_id, slot_id),
    CONSTRAINT ck_ta_status CHECK (status IN (
        'Available', 'Unavailable', 'Must_Be_Free', 'Preferred_Free'
    ))
);

CREATE TABLE timetables (
    timetable_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    term_id integer NOT NULL REFERENCES terms (term_id),
    name varchar(80) NOT NULL,
    status varchar(20) NOT NULL DEFAULT 'Draft',
    generation_notes varchar(500),
    score integer,
    created_by integer,
    approved_by integer,
    approved_at timestamptz,
    published_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_timetables_term UNIQUE (timetable_id, term_id),
    CONSTRAINT ck_tt_status CHECK (status IN (
        'Draft', 'Generated', 'UnderReview', 'Approved', 'Published', 'Archived'
    ))
);

CREATE UNIQUE INDEX uq_timetables_one_published
    ON timetables (term_id)
    WHERE status = 'Published';

CREATE TABLE timetable_entries (
    entry_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    timetable_id integer NOT NULL,
    term_id integer NOT NULL,
    section_id integer NOT NULL REFERENCES sections (section_id),
    slot_id bigint NOT NULL,
    subject_id integer REFERENCES subjects (subject_id),
    teacher_id integer REFERENCES teachers (teacher_id),
    room_id integer,
    block_id varchar(20),
    entry_type varchar(15) NOT NULL DEFAULT 'Lesson',
    is_locked boolean NOT NULL DEFAULT false,
    locked_by_user_id integer,
    locked_at timestamptz,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_te_timetable_term FOREIGN KEY (timetable_id, term_id)
        REFERENCES timetables (timetable_id, term_id) ON DELETE CASCADE,
    CONSTRAINT fk_te_slot FOREIGN KEY (term_id, slot_id)
        REFERENCES term_time_slots (term_id, slot_id),
    CONSTRAINT ck_te_entry_type CHECK (entry_type IN (
        'Lesson', 'Free', 'Break', 'Activity', 'Exam'
    )),
    CONSTRAINT ck_te_lock_consistency CHECK (
        (is_locked = false AND locked_by_user_id IS NULL AND locked_at IS NULL)
        OR (is_locked = true AND locked_at IS NOT NULL)
    ),
    CONSTRAINT ck_te_lesson_requires_subject_teacher CHECK (
        (entry_type = 'Lesson' AND subject_id IS NOT NULL AND teacher_id IS NOT NULL)
        OR (entry_type <> 'Lesson')
    )
);

CREATE UNIQUE INDEX uq_te_section_slot
    ON timetable_entries (timetable_id, section_id, slot_id);

CREATE UNIQUE INDEX uq_te_teacher_slot
    ON timetable_entries (timetable_id, teacher_id, slot_id)
    WHERE teacher_id IS NOT NULL;

CREATE TABLE timetable_constraints (
    constraint_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    constraint_code varchar(60) NOT NULL UNIQUE,
    constraint_name varchar(120) NOT NULL,
    constraint_type varchar(5) NOT NULL,
    constraint_value varchar(80),
    penalty_points integer NOT NULL DEFAULT 0,
    description varchar(500),
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_tc_type CHECK (constraint_type IN ('Hard', 'Soft'))
);

CREATE TABLE timetable_conflicts (
    conflict_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    timetable_id integer NOT NULL,
    term_id integer NOT NULL,
    conflict_code varchar(60) NOT NULL,
    severity varchar(5) NOT NULL,
    description varchar(500) NOT NULL,
    section_id integer REFERENCES sections (section_id),
    teacher_id integer REFERENCES teachers (teacher_id),
    subject_id integer REFERENCES subjects (subject_id),
    slot_id bigint,
    entry_id_1 bigint REFERENCES timetable_entries (entry_id),
    entry_id_2 bigint REFERENCES timetable_entries (entry_id),
    is_resolved boolean NOT NULL DEFAULT false,
    resolved_at timestamptz,
    resolved_by integer,
    detected_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_tconf_timetable_term FOREIGN KEY (timetable_id, term_id)
        REFERENCES timetables (timetable_id, term_id) ON DELETE CASCADE,
    CONSTRAINT fk_tconf_slot FOREIGN KEY (term_id, slot_id)
        REFERENCES term_time_slots (term_id, slot_id),
    CONSTRAINT ck_tconf_severity CHECK (severity IN ('Hard', 'Soft'))
);

CREATE VIEW v_term_profile_metrics AS
SELECT
    t.term_id,
    t.profile_id,
    p.profile_name,
    p.days_per_week AS configured_days_per_week,
    p.periods_per_day AS configured_periods_per_day,
    coalesce(pd.teaching_days_count, 0) AS teaching_days_count,
    coalesce(pp.teaching_periods_per_day, 0) AS teaching_periods_per_day,
    coalesce(pd.teaching_days_count, 0) * coalesce(pp.teaching_periods_per_day, 0) AS weekly_slots,
    greatest(
        coalesce(pp.teaching_periods_per_day, 0) - p.daily_teacher_breaks,
        0
    ) AS teacher_daily_capacity,
    coalesce(pd.teaching_days_count, 0)
        * greatest(
            coalesce(pp.teaching_periods_per_day, 0) - p.daily_teacher_breaks,
            0
        ) AS teacher_weekly_capacity,
    p.daily_teacher_breaks,
    p.max_consecutive_subject
FROM terms t
JOIN timetable_profiles p
    ON p.profile_id = t.profile_id
LEFT JOIN (
    SELECT
        profile_id,
        count(*) FILTER (WHERE is_teaching_day) AS teaching_days_count
    FROM timetable_profile_days
    GROUP BY profile_id
) pd
    ON pd.profile_id = p.profile_id
LEFT JOIN (
    SELECT
        profile_id,
        count(*) FILTER (WHERE is_teaching_period) AS teaching_periods_per_day
    FROM timetable_profile_periods
    GROUP BY profile_id
) pp
    ON pp.profile_id = p.profile_id;

CREATE VIEW v_term_active_slots AS
SELECT
    tts.term_id,
    tts.slot_id,
    tts.slot_order,
    tts.profile_id,
    pd.profile_day_id,
    pd.day_order,
    sd.day_id,
    sd.name AS day_name,
    pp.profile_period_id,
    pp.period_number,
    pp.start_time,
    pp.end_time,
    pp.label AS period_label
FROM term_time_slots tts
JOIN timetable_profile_days pd
    ON pd.profile_day_id = tts.profile_day_id
JOIN school_days sd
    ON sd.day_id = pd.day_id
JOIN timetable_profile_periods pp
    ON pp.profile_period_id = tts.profile_period_id
WHERE tts.is_active = true;

CREATE OR REPLACE FUNCTION refresh_term_time_slots(p_term_id integer)
RETURNS integer
LANGUAGE plpgsql
AS $$
DECLARE
    v_profile_id integer;
    v_inserted integer;
BEGIN
    SELECT profile_id
    INTO v_profile_id
    FROM terms
    WHERE term_id = p_term_id;

    IF v_profile_id IS NULL THEN
        RAISE EXCEPTION 'Term % does not exist or does not have a profile.', p_term_id;
    END IF;

    DELETE FROM term_time_slots
    WHERE term_id = p_term_id;

    INSERT INTO term_time_slots (
        term_id,
        profile_id,
        profile_day_id,
        profile_period_id,
        slot_order,
        is_active
    )
    SELECT
        p_term_id,
        v_profile_id,
        pd.profile_day_id,
        pp.profile_period_id,
        row_number() OVER (ORDER BY pd.day_order, pp.period_number),
        true
    FROM timetable_profile_days pd
    CROSS JOIN timetable_profile_periods pp
    WHERE pd.profile_id = v_profile_id
      AND pp.profile_id = v_profile_id
      AND pd.is_teaching_day = true
      AND pp.is_teaching_period = true
    ORDER BY pd.day_order, pp.period_number;

    GET DIAGNOSTICS v_inserted = ROW_COUNT;
    RETURN v_inserted;
END;
$$;

CREATE INDEX ix_tts_term_profile
    ON term_time_slots (term_id, profile_id, slot_order)
    INCLUDE (profile_day_id, profile_period_id, is_active);

CREATE INDEX ix_te_timetable_section
    ON timetable_entries (timetable_id, section_id)
    INCLUDE (slot_id, subject_id, teacher_id, entry_type, is_locked);

CREATE INDEX ix_te_timetable_teacher
    ON timetable_entries (timetable_id, teacher_id)
    INCLUDE (slot_id, section_id, subject_id, entry_type);

CREATE INDEX ix_ssr_term_section
    ON section_subject_requirements (term_id, section_id)
    INCLUDE (subject_id, weekly_periods_required, max_block_size, allow_double_period, priority_weight);

CREATE INDEX ix_ta_term_teacher
    ON teacher_availability (term_id, teacher_id)
    INCLUDE (slot_id, status);

CREATE INDEX ix_ts_subject
    ON teacher_subjects (subject_id, can_teach)
    INCLUDE (teacher_id, priority_preference);

CREATE INDEX ix_tconf_timetable_unresolved
    ON timetable_conflicts (timetable_id, is_resolved)
    INCLUDE (conflict_code, severity, section_id, teacher_id, slot_id);

CREATE TRIGGER trg_academic_years_updated_at
BEFORE UPDATE ON academic_years
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_timetable_profiles_updated_at
BEFORE UPDATE ON timetable_profiles
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_terms_updated_at
BEFORE UPDATE ON terms
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_timetable_profile_days_updated_at
BEFORE UPDATE ON timetable_profile_days
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_timetable_profile_periods_updated_at
BEFORE UPDATE ON timetable_profile_periods
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_term_time_slots_updated_at
BEFORE UPDATE ON term_time_slots
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_subjects_updated_at
BEFORE UPDATE ON subjects
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_section_subject_requirements_updated_at
BEFORE UPDATE ON section_subject_requirements
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_teachers_updated_at
BEFORE UPDATE ON teachers
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_teacher_availability_updated_at
BEFORE UPDATE ON teacher_availability
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_timetables_updated_at
BEFORE UPDATE ON timetables
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER trg_timetable_entries_updated_at
BEFORE UPDATE ON timetable_entries
FOR EACH ROW
EXECUTE FUNCTION set_updated_at();

COMMIT;
