using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface ICourseRepository
{
    List<Course> GetAllCourses();
    Course AddCourse(Course course);
    bool DeleteCourse(int courseId);
}