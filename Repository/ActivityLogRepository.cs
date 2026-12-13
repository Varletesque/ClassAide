using ClassAideApp.Data;
using ClassAideApp.Model;
using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class ActivityLogRepository : IActivityLogRepository
{
    private readonly string _connString;

    public ActivityLogRepository(string connString) => _connString = connString;
    
    public List<ActivityLog> GetLogsForCourse(int courseId)
    {
        if (courseId <= 0) return new List<ActivityLog>();

        var logs = new List<ActivityLog>();
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            SELECT id, course_id, date, activity_type, summary, created_at
            FROM activity_logs
            WHERE course_id = $courseId
            ORDER BY date DESC, id DESC;
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);

        using var reader = cmd.ExecuteReader();
        int idOrd = reader.GetOrdinal("id");
        int courseIdOrd = reader.GetOrdinal("course_id");
        int dateOrd = reader.GetOrdinal("date");
        int typeOrd = reader.GetOrdinal("activity_type");
        int summaryOrd = reader.GetOrdinal("summary");
        int createdAtOrd = reader.GetOrdinal("created_at");

        while (reader.Read())
        {
            logs.Add(new ActivityLog(
                reader.GetInt32(courseIdOrd),
                reader.GetString(dateOrd),
                reader.GetString(typeOrd),
                reader.GetString(summaryOrd),
                reader.GetString(createdAtOrd),
                reader.GetInt32(idOrd)
            ));
        }

        return logs;
    }

    public ActivityLog AddLog(ActivityLog entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(entry.CourseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.Date);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.ActivityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entry.Summary);

        string createdAt = string.IsNullOrWhiteSpace(entry.CreatedAt)
            ? DateTime.Now.ToString("HH:mm")
            : entry.CreatedAt.Trim();

        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            INSERT INTO activity_logs (course_id, date, activity_type, summary, created_at)
            VALUES ($courseId, $date, $activityType, $summary, $createdAt);
            SELECT last_insert_rowid();
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", entry.CourseId);
        cmd.Parameters.AddWithValue("$date", entry.Date.Trim());
        cmd.Parameters.AddWithValue("$activityType", entry.ActivityType.Trim());
        cmd.Parameters.AddWithValue("$summary", entry.Summary.Trim());
        cmd.Parameters.AddWithValue("$createdAt", createdAt);

        int newId = Convert.ToInt32(cmd.ExecuteScalar());
        return entry with { ID = newId, CreatedAt = createdAt };
    }

    public bool ClearLogsForCourse(int courseId)
    {
        if (courseId <= 0) return false;

        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            DELETE FROM activity_logs
            WHERE course_id = $courseId;
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);
        return cmd.ExecuteNonQuery() > 0;
    }
}