USE college;
SELECT students.name, enrollments.course
FROM students
INNER JOIN enrollments ON students.id = enrollments.student_id
ORDER BY enrollments.course;
