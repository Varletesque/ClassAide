using System.ComponentModel;
using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using System.Runtime.CompilerServices;

namespace ClassAideApp.ViewModel;

public class CourseViewModel : INotifyPropertyChanged
{
    private readonly ICourseRepository _repository;

    public ObservableCollection<Course> Courses {get;} = new();
    private string _newCourseCode = string.Empty;
    private string _newCourseName = string.Empty;
    private string _statusMessage = string.Empty;

    public ObservableCollection<Student> Students {get;} = new();
    private Course? _selectedCourse;
    private string _newStudentNumber = string.Empty;
    private string _newFirstName = string.Empty;
    private string _newMiddleName = string.Empty;
    private string _newLastName = string.Empty;

    // getters and setters for each fields
    public string NewCourseCode
    {
        get => _newCourseCode;
        set {_newCourseCode = value; OnPropertyChanged();}
    }

    public string NewCourseName
    {
        get => _newCourseName;
        set {_newCourseName = value; OnPropertyChanged();}
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set {_statusMessage = value; OnPropertyChanged();}
    }

    public string NewStudentNumber
    {
        get => _newStudentNumber;
        set {_newStudentNumber = value; OnPropertyChanged();}
    }

    public string NewFirstName
    {
        get => _newFirstName;
        set {_newFirstName = value; OnPropertyChanged();}
    }

    public string NewMiddleName
    {
        get => _newMiddleName;
        set {_newMiddleName = value; OnPropertyChanged();}
    }

    public string NewLastName
    {
        get => _newLastName;
        set {_newLastName = value; OnPropertyChanged();}
    }

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            _selectedCourse = value; OnPropertyChanged();
            _ = LoadStudentsAsync();
        }
    }

    public CourseViewModel(ICourseRepository repository) => _repository = repository;

    // database query and nonquery methods
    public async Task LoadCoursesAsync()
    {
        try
        {
            var courses = await Task.Run(() => _repository.GetAllCourses());
            Courses.Clear();
            foreach (var c in courses)
            {
                Courses.Add(c);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't load course";
        }
    }

    public async Task AddCourseAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName))
        {
            StatusMessage = "Empty Field";
            return;
        }

        try {
            var saved = await Task.Run(() => _repository.AddCourse(new Course(NewCourseCode.Trim(), NewCourseName.Trim())));
            Courses.Add(saved);

            NewCourseCode = string.Empty;
            NewCourseName = string.Empty;
            StatusMessage = $"Added new course {saved.Name} - {saved.Code}";
        }      
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't save the course";
        }
    }

    public async Task DeleteCourseAsync(Course course)
    {
        try
        {
            if(await Task.Run(() => _repository.DeleteCourse(course.ID)))
            {
                if (SelectedCourse?.ID == course.ID)
                    SelectedCourse = null;
                Courses.Remove(course);
                StatusMessage = $"Deleted {course.Name} - {course.Code}";
            }
            else
            {
                StatusMessage = "Course not found";
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't delete course";
        }
    }

    public async Task LoadStudentsAsync()
    {
        Students.Clear();
        
        if (SelectedCourse is null) return;        

        try
        {
            var course = SelectedCourse;
            var id = course.ID;
            var students = await Task.Run(() => _repository.GetAllStudentsFromCourse(id));

            if (SelectedCourse?.ID != id) return;
            Students.Clear();

            foreach (var s in students)
            {
                Students.Add(s);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't load students";
        }
    }

    public async Task AddStudentAsync()
    {
        if (SelectedCourse is null)
        {
            StatusMessage = "No selected course";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewStudentNumber)
        || string.IsNullOrWhiteSpace(NewFirstName)
        || string.IsNullOrWhiteSpace(NewLastName))
        {
            StatusMessage = "One or more fields are empty";
            return;
        }

        try
        {
            var course = SelectedCourse; // race condition guard
            var id = course.ID;
            // since middle can be null, requires extra work
            string? middle = string.IsNullOrWhiteSpace(NewMiddleName) ? null : NewMiddleName.Trim();
            var entry = new Student(NewStudentNumber.Trim(), NewFirstName.Trim(), middle, NewLastName.Trim()); // convert a blank middlename to NULL
            var saved = await Task.Run(() => _repository.AddStudentToCourse(id, entry));            

            if (saved.Outcome == StudentOutcome.AlreadyAdded)
            {
                StatusMessage = "That student is already in this course";
                return;
            }

            if (SelectedCourse?.ID != id)
            {
                StatusMessage = $"Student added to {course.Code} - {course.Name}";
                return;
            }

            Students.Add(saved.Student);
            NewStudentNumber = string.Empty;
            NewFirstName = string.Empty;
            NewMiddleName = string.Empty;
            NewLastName = string.Empty;

            StatusMessage = saved.Outcome == StudentOutcome.ExistingStudentAdded
                ? $"Existing student added to {course.Code} - {course.Name}"
                : $"New student added to {course.Code} - {course.Name}";
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't add student";
        }
    }

    public async Task RemoveStudentAsync(Student student)
    {
        if (SelectedCourse is null)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            int id = SelectedCourse.ID;
            if (await Task.Run(() => _repository.DeleteStudentFromCourse(id, student.ID)))
            {
                await LoadStudentsAsync(); // refresh student list
                StatusMessage = "Removed student from course";
            }
            else
            {
                StatusMessage = "Couldn't remove student";
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't delete student";
        }
    }
    
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}