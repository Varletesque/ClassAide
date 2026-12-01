using System.ComponentModel;
using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using System.Runtime.CompilerServices;
using Avalonia.Input;
using Microsoft.Data.Sqlite;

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
            StatusMessage = $"Added new course {saved.Name} {saved.Code}";
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Course already exists";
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
                SelectedCourse = null;
                Courses.Remove(course);
                StatusMessage = $"Deleted {course.Name} {course.Code}";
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
            int id = SelectedCourse.ID; // race condiiton guard
            var students = await Task.Run(() => _repository.GetAllStudentsFromCourse(id));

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

        if (string.IsNullOrWhiteSpace(NewFirstName) || string.IsNullOrWhiteSpace(NewLastName))
        {
            StatusMessage = "Empty fields";
            return;
        }

        try
        {
            int id = SelectedCourse.ID; // race condition guard
            var entry = new Student(NewFirstName, NewMiddleName, NewLastName); // convert a blank middlename to NULL
            var saved = await Task.Run(() => _repository.AddStudentToCourse(id, entry.FirstName, entry.MiddleName, entry.LastName));
            Students.Add(saved);

            NewFirstName = string.Empty;
            NewMiddleName = string.Empty;
            NewLastName = string.Empty;

            StatusMessage = $"Added new student to {SelectedCourse.Code} {SelectedCourse.Name}";
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Student already exists";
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