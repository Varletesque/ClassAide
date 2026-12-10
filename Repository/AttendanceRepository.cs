using ClassAideApp.Model;
using ClassAideApp.Data;
using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class AttendanceRepository : IAttendanceRepository
{
    private readonly string _connectionString;

    public AttendanceRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    public List<Session> GetSessionsForCourse(int courseId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, course_id, date
            FROM sessions
            WHERE course_id = @courseId
            ORDER BY date DESC;
            """;
        command.Parameters.AddWithValue("@courseId", courseId);

        var sessions = new List<Session>();
        using var reader = command.ExecuteReader();

        int idOrd = reader.GetOrdinal("id");
        int courseIdOrd = reader.GetOrdinal("course_id");
        int dateOrd = reader.GetOrdinal("date");

        while (reader.Read())
        {
            sessions.Add(new Session(
                reader.GetInt32(courseIdOrd),
                reader.GetString(dateOrd),
                reader.GetInt32(idOrd)));
        }

        return sessions;
    }

    public Session? GetSessionByDate(int courseId, string date)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, course_id, date
            FROM sessions
            WHERE course_id = @courseId AND date = @date;
            """;
        command.Parameters.AddWithValue("@courseId", courseId);
        command.Parameters.AddWithValue("@date", date);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        int idOrd = reader.GetOrdinal("id");
        int courseIdOrd = reader.GetOrdinal("course_id");
        int dateOrd = reader.GetOrdinal("date");

        return new Session(
            reader.GetInt32(courseIdOrd),
            reader.GetString(dateOrd),
            reader.GetInt32(idOrd));
    }

    public List<StudentAttendance> GetAttendanceForSession(int sessionId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.id, s.student_number, s.first_name, s.middle_name, s.last_name, a.present
            FROM attendance a
            INNER JOIN students s ON s.id = a.student_id
            WHERE a.session_id = @sessionId
            ORDER BY s.last_name COLLATE NOCASE, s.first_name COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("@sessionId", sessionId);

        var list = new List<StudentAttendance>();
        using var reader = command.ExecuteReader();

        int idOrd = reader.GetOrdinal("id");
        int studentNumberOrd = reader.GetOrdinal("student_number");
        int firstNameOrd = reader.GetOrdinal("first_name");
        int middleNameOrd = reader.GetOrdinal("middle_name");
        int lastNameOrd = reader.GetOrdinal("last_name");
        int presentOrd = reader.GetOrdinal("present");

        while (reader.Read())
        {
            var student = new Student(
                reader.GetString(studentNumberOrd),
                reader.GetString(firstNameOrd),
                reader.IsDBNull(middleNameOrd) ? null : reader.GetString(middleNameOrd),
                reader.GetString(lastNameOrd),
                reader.GetInt32(idOrd));

            bool isPresent = reader.GetInt32(presentOrd) == 1;
            list.Add(new StudentAttendance(student, isPresent));
        }

        return list;
    }

    public Session SaveAttendance(int courseId, string date, IEnumerable<StudentAttendance> records)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        int sessionId;
        using (var upsertCmd = connection.CreateCommand())
        {
            upsertCmd.Transaction = transaction;
            upsertCmd.CommandText = """
                INSERT INTO sessions (course_id, date)
                VALUES (@courseId, @date)
                ON CONFLICT(course_id, date) DO UPDATE SET date = excluded.date
                RETURNING id;
                """;
            upsertCmd.Parameters.AddWithValue("@courseId", courseId);
            upsertCmd.Parameters.AddWithValue("@date", date);

            sessionId = Convert.ToInt32(upsertCmd.ExecuteScalar());
        }

        using (var clearCmd = connection.CreateCommand())
        {
            clearCmd.Transaction = transaction;
            clearCmd.CommandText = "DELETE FROM attendance WHERE session_id = @sessionId;";
            clearCmd.Parameters.AddWithValue("@sessionId", sessionId);
            clearCmd.ExecuteNonQuery();
        }

        using (var insertCmd = connection.CreateCommand())
        {
            insertCmd.Transaction = transaction;
            insertCmd.CommandText = """
                INSERT INTO attendance (session_id, student_id, present)
                VALUES (@sessionId, @studentId, @present);
                """;

            var sessionParam = insertCmd.Parameters.Add("@sessionId", SqliteType.Integer);
            var studentParam = insertCmd.Parameters.Add("@studentId", SqliteType.Integer);
            var presentParam = insertCmd.Parameters.Add("@present", SqliteType.Integer);

            sessionParam.Value = sessionId;

            foreach (var record in records)
            {
                studentParam.Value = record.Student.ID;
                presentParam.Value = record.IsPresent ? 1 : 0;
                insertCmd.ExecuteNonQuery();
            }
        }

        transaction.Commit();
        return new Session(courseId, date, sessionId);
    }

    public bool DeleteSession(int sessionId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM sessions WHERE id = @sessionId;";
        command.Parameters.AddWithValue("@sessionId", sessionId);

        return command.ExecuteNonQuery() > 0;
    }
}