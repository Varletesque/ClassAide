using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface IStudentRepository
{
    List<Student> GetAllStudentsFromCourse(int courseId);
    StudentResult AddStudentToCourse(int courseId, Student student);
    bool DeleteStudentFromCourse(int courseId, int studentId);
}