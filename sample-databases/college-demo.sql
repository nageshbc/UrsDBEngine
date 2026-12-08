-- One-file college database demo
CREATE DATABASE college;
CREATE TABLE students (id INTEGER, name TEXT, year INTEGER);
CREATE TABLE enrollments (student_id INTEGER, course TEXT, credits INTEGER);
INSERT INTO students VALUES (1, 'Ari', 1);
INSERT INTO students VALUES (2, 'Mina', 2);
INSERT INTO students VALUES (3, 'Jon', 3);
INSERT INTO enrollments VALUES (1, 'Databases', 4);
INSERT INTO enrollments VALUES (2, 'Databases', 4);
INSERT INTO enrollments VALUES (2, 'Networks', 3);
SELECT name, year FROM students ORDER BY year;
