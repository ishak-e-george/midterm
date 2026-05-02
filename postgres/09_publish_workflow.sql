-- 09_publish_workflow.sql

CREATE TABLE timetable_publish_audit (
    audit_id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    timetable_id INT NOT NULL REFERENCES timetables(timetable_id),
    term_id INT NOT NULL REFERENCES terms(term_id),
    action_type VARCHAR(20) NOT NULL, -- 'Publish', 'Unpublish'
    action_by INT, -- Future: references users(user_id)
    action_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    notes TEXT
);

COMMENT ON TABLE timetable_publish_audit IS 'Audit log for timetable publishing actions.';
