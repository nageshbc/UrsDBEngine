-- Re-select the database because each script starts a new process.
USE college;
CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
CREATE TABLE enrollments (student_id INTEGER, course TEXT, credits INTEGER);
