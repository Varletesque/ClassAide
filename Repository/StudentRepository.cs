using ClassAideApp.Data;
using ClassAideApp.Model;
using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class StudentRepository : IStudentRepository
{
    private readonly string _connString;

    public StudentRepository(string connString) => _connString = connString;

    public List<Student> GetAllStudentsFromCourse(int courseId)
    {
        var students = new List<Student>();
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            SELECT s.id, s.student_number, s.first_name, s.middle_name, s.last_name
            FROM students s
            INNER JOIN course_students cs ON s.id = cs.student_id
            WHERE cs.course_id = $courseId;
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);

        using var reader = cmd.ExecuteReader();
        int idOrd = reader.GetOrdinal("id");
        int snOrd = reader.GetOrdinal("student_number");
        int firstOrd = reader.GetOrdinal("first_name");
        int middleOrd = reader.GetOrdinal("middle_name");
        int lastOrd = reader.GetOrdinal("last_name");

        while (reader.Read())
        {
            students.Add(new Student(
                reader.GetString(snOrd),
                reader.GetString(firstOrd),
                reader.IsDBNull(middleOrd) ? null : reader.GetString(middleOrd),
                reader.GetString(lastOrd),
                reader.GetInt32(idOrd)
            ));
        }

        return students;
    }

    public StudentResult AddStudentToCourse(int courseId, Student student)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        string studentNumber = student.StudentNumber.Trim();
        string firstName = student.FirstName.Trim();
        string? middleName = string.IsNullOrWhiteSpace(student.MiddleName) ? null : student.MiddleName.Trim();
        string lastName = student.LastName.Trim();

        using var cmd = new SqliteCommand("""
            INSERT OR IGNORE INTO students (student_number, first_name, middle_name, last_name)
            VALUES ($studentNumber, $firstName, $middleName, $lastName);
        """, conn, tx);
        cmd.Parameters.AddWithValue("$studentNumber", studentNumber);
        cmd.Parameters.AddWithValue("$firstName", firstName);
        cmd.Parameters.AddWithValue("$middleName", (object?)middleName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$lastName", lastName);
        int studentRow = cmd.ExecuteNonQuery();

        using var cmdChk = new SqliteCommand("""
            SELECT id, student_number, first_name, middle_name, last_name
            FROM students
            WHERE student_number = $studentNumber;
        """, conn, tx);
        cmdChk.Parameters.AddWithValue("$studentNumber", studentNumber);

        Student readStudent;
        using (var reader = cmdChk.ExecuteReader())
        {
            if (!reader.Read())
                throw new InvalidOperationException("Failed to retrieve student record.");

            int idOrd = reader.GetOrdinal("id");
            int snOrd = reader.GetOrdinal("student_number");
            int firstOrd = reader.GetOrdinal("first_name");
            int middleOrd = reader.GetOrdinal("middle_name");
            int lastOrd = reader.GetOrdinal("last_name");

            readStudent = new Student(
                reader.GetString(snOrd),
                reader.GetString(firstOrd),
                reader.IsDBNull(middleOrd) ? null : reader.GetString(middleOrd),
                reader.GetString(lastOrd),
                reader.GetInt32(idOrd)
            );
        }

        using var cmdChild = new SqliteCommand("""
            INSERT OR IGNORE INTO course_students (course_id, student_id)
            VALUES ($courseId, $studentId);
        """, conn, tx);
        cmdChild.Parameters.AddWithValue("$courseId", courseId);
        cmdChild.Parameters.AddWithValue("$studentId", readStudent.ID);
        int linkRow = cmdChild.ExecuteNonQuery();

        StudentOutcome outcome = linkRow == 0
            ? StudentOutcome.AlreadyAdded
            : studentRow == 1
                ? StudentOutcome.NewStudentAdded
                : StudentOutcome.ExistingStudentAdded;

        tx.Commit();
        return new StudentResult(readStudent, outcome);
    }

    public bool DeleteStudentFromCourse(int courseId, int studentId)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            DELETE FROM course_students
            WHERE course_id = $courseId AND student_id = $studentId;
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);
        cmd.Parameters.AddWithValue("$studentId", studentId);
        return cmd.ExecuteNonQuery() > 0;
    }
}