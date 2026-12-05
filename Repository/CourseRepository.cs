using ClassAideApp.Data;
using ClassAideApp.Model;
using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class CourseRepository : ICourseRepository
{
    private readonly string _connString;

    public CourseRepository(string connString) => _connString = connString;

    public List<Course> GetAllCourses()
    {
        var courses = new List<Course>();
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("SELECT id, code, name FROM courses;", conn);
        using var reader = cmd.ExecuteReader();

        int idOrd = reader.GetOrdinal("id");
        int codeOrd = reader.GetOrdinal("code");
        int nameOrd = reader.GetOrdinal("name");

        while (reader.Read())
        {
            courses.Add(new Course(
                reader.GetString(codeOrd),
                reader.GetString(nameOrd),
                reader.GetInt32(idOrd)
            ));
        }

        return courses;
    }

    public Course AddCourse(Course course)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            INSERT INTO courses (code, name)
            VALUES ($code, $name);
            SELECT last_insert_rowid();
        """, conn);
        cmd.Parameters.AddWithValue("$code", course.Code.Trim());
        cmd.Parameters.AddWithValue("$name", course.Name.Trim());

        int newId = Convert.ToInt32(cmd.ExecuteScalar());
        return course with { ID = newId };
    }

    public bool DeleteCourse(int courseId)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("DELETE FROM courses WHERE id = $id;", conn);
        cmd.Parameters.AddWithValue("$id", courseId);
        return cmd.ExecuteNonQuery() > 0;
    }
}