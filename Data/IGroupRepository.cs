using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface IGroupRepository
{
    List<StudentGroup> GetGroupsForCourse(int courseId);
    List<StudentGroup> SaveGroupsForCourse(int courseId, IReadOnlyList<StudentGroup> groups);
    bool DeleteGroupsForCourse(int courseId);
}