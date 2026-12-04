using ClassAideApp.Model;
using ClassAideApp.Data;

using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class CourseRepository : ICourseRepository
{
    private readonly String _connString;

    public CourseRepository(String connString) => _connString = connString;

    public List<Course> GetAllCourses()
    {
        var courses = new List<Course>(); // container for returned courses

        // connect to sqlite db
        using var conn = new SqliteConnection(_connString);
        conn.Open();
        
        // build and send the command
        using var cmd = new SqliteCommand("SELECT `id`, `code`, `name` FROM courses;", conn);
        using var reader = cmd.ExecuteReader(); // returns a reader to read the results

        // read data
        int idOrd = reader.GetOrdinal("id");
        int idCode = reader.GetOrdinal("code");
        int idName = reader.GetOrdinal("name");

        while (reader.Read())
        {            
            courses.Add(new Course(                
                reader.GetString(idCode),
                reader.GetString(idName),
                reader.GetInt32(idOrd)
            ));
        }
        return courses;
    }

    public Course AddCourse(Course course)
    {
        // connect to sqlite db
        using var conn = new SqliteConnection(_connString);
        conn.Open();
        
        // build and send the command
        using var cmd = new SqliteCommand("""
            INSERT INTO courses (`code`, `name`)
            VALUES ($code, $name);
            SELECT last_insert_rowid();
        """, conn);
        cmd.Parameters.AddWithValue("$code", course.Code.Trim());
        cmd.Parameters.AddWithValue("$name", course.Name.Trim());
        var result = cmd.ExecuteScalar();
        int newId = Convert.ToInt32(result);

        return course with {ID = newId};
    }

    public bool DeleteCourse(int courseId)
    {
        // connect to sqlite db
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        // build and send the command
        using var cmd = new SqliteCommand("DELETE FROM `courses` WHERE id = $id", conn);
        cmd.Parameters.AddWithValue("$id", courseId);
        return cmd.ExecuteNonQuery() > 0; // returns true if there are rows affected
    }

    public List<Student> GetAllStudentsFromCourse(int courseId)
    {
        var students = new List<Student>();
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            SELECT s.* 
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

        // begin a transaction to rollback when errors occur
        using var tx = conn.BeginTransaction();

        using var cmd = new SqliteCommand("""
            INSERT OR IGNORE INTO students (`student_number`, `first_name`, `middle_name`, `last_name`)
            VALUES ($StudentNumber, $FirstName, $MiddleName, $LastName);
        """, conn, tx);
        cmd.Parameters.AddWithValue("$StudentNumber", student.StudentNumber);
        cmd.Parameters.AddWithValue("$FirstName", student.FirstName);
        // if Middlename is Null, get the actualy null value for the db
        cmd.Parameters.AddWithValue("$MiddleName", (object?) student.MiddleName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$LastName", student.LastName);
        int studentRow = cmd.ExecuteNonQuery();

        using var cmdChk = new SqliteCommand("""
        SELECT 
            id, student_number, first_name, middle_name, last_name 
        FROM students 
        WHERE student_number = $StudentNumber;
        """, conn, tx);
        cmdChk.Parameters.AddWithValue("$StudentNumber", student.StudentNumber);
        Student readStudent;
        using (var reader = cmdChk.ExecuteReader())
        {
            int idOrd = reader.GetOrdinal("id");
            int snOrd = reader.GetOrdinal("student_number");
            int firstOrd = reader.GetOrdinal("first_name");
            int middleOrd = reader.GetOrdinal("middle_name");
            int lastOrd = reader.GetOrdinal("last_name");

            if (!reader.Read())
                throw new InvalidOperationException();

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
            VALUES ($CourseId, $StudentId);
        """, conn, tx);
        cmdChild.Parameters.AddWithValue("$CourseId", courseId);
        cmdChild.Parameters.AddWithValue("$StudentId", readStudent.ID);
        int linkRow = cmdChild.ExecuteNonQuery();
        
        StudentOutcome outcome;
        if (linkRow == 0)
            outcome = StudentOutcome.AlreadyAdded;
        else if (studentRow == 1)
            outcome = StudentOutcome.NewStudentAdded;
        else
            outcome = StudentOutcome.ExistingStudentAdded;
        tx.Commit(); // success!

        return new StudentResult(readStudent, outcome);
    }

    public bool DeleteStudentFromCourse(int courseId, int studentId)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            DELETE FROM course_students
            WHERE course_id = $courseId AND student_id = $StudentId
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);
        cmd.Parameters.AddWithValue("$StudentId", studentId);
        return cmd.ExecuteNonQuery() > 0; // returns true if there are rows affected
    }
}