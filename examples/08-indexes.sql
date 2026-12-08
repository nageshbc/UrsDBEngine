USE college;
CREATE INDEX idx_students_year ON students (year);
-- The current engine stores index metadata; this does not change query speed.
