using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface IActivityLogRepository
{
    List<ActivityLog> GetLogsForCourse(int courseId);

    ActivityLog AddLog(ActivityLog entry);

    bool ClearLogsForCourse(int courseId);
}