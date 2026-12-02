using ClassAideApp.Model;

namespace ClassAideApp.Data;

public interface ICourseRepository
{
    // course related querries
    List<Course> GetAllCourses(); // returns a list of courses from the db
    Course AddCourse(Course course); // adds a course to the db and returns its id
    bool DeleteCourse(int courseId); // deletes a course from the db and returns feedback

    // student related querries: SPECIFIC TO THE COURSE
    List<Student> GetAllStudentsFromCourse(int courseId); // returns a list of students from the db
    StudentResult AddStudentToCourse(int courseId, Student student); // adds a student to the db and returns its id
    bool DeleteStudentFromCourse(int courseId, int studentId); // deletes a student from the db and returns feedback
}
