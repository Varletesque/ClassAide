using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface IAttendanceRepository
{
    List<Session> GetSessionsForCourse(int courseId);
    Session? GetSessionByDate(int courseId, string date);
    List<StudentAttendance> GetAttendanceForSession(int sessionId);
    Session SaveAttendance(int courseId, string date, IEnumerable<StudentAttendance> records);
    bool DeleteSession(int sessionId);
}