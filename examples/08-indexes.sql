USE college;
CREATE INDEX idx_students_year ON students (year);
SELECT name FROM students WHERE year = 2;
-- The result message identifies the equality index used for this lookup.
