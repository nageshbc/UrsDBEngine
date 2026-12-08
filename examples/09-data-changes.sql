USE college;
UPDATE students SET year = 2 WHERE id = 1;
SELECT name, year FROM students WHERE id = 1;
DELETE FROM enrollments WHERE student_id = 2 AND course = 'Networks';
SELECT course FROM enrollments WHERE student_id = 2;
