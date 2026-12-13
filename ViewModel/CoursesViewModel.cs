using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>The course catalog: load, add, and delete courses.</summary>
public sealed class CoursesViewModel : CourseScopedViewModel
{
    private readonly ICourseRepository _repository;

    private string _newCourseCode = string.Empty;
    private string _newCourseName = string.Empty;

    public CoursesViewModel(ICourseRepository repository, SharedContext shared) : base(shared)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public ObservableCollection<Course> Courses { get; } = new();

    public string NewCourseCode
    {
        get => _newCourseCode;
        set => SetField(ref _newCourseCode, value);
    }

    public string NewCourseName
    {
        get => _newCourseName;
        set => SetField(ref _newCourseName, value);
    }

    /// <summary>Loads all saved courses from storage into <see cref="Courses"/>.</summary>
    public async Task LoadAsync()
    {
        try
        {
            var courses = await Task.Run(() => _repository.GetAllCourses());
            Courses.ReplaceAll(courses);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load courses");
        }
    }

    /// <summary>Validates and persists a new course from <see cref="NewCourseCode"/> and <see cref="NewCourseName"/>.</summary>
    public async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName))
        {
            Report("One or more fields are empty");
            return;
        }

        try
        {
            var newCourse = new Course(NewCourseCode.Trim(), NewCourseName.Trim());
            var saved = await Task.Run(() => _repository.AddCourse(newCourse));
            Courses.Add(saved);

            NewCourseCode = string.Empty;
            NewCourseName = string.Empty;
            Report($"Added new course {saved.ToLabel()}");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save course");
        }
    }

    /// <summary>Deletes a course and closes it if it was the open one.</summary>
    public async Task DeleteAsync(Course course)
    {
        ArgumentNullException.ThrowIfNull(course);

        try
        {
            bool deleted = await Task.Run(() => _repository.DeleteCourse(course.ID));
            if (!deleted)
            {
                Report("Course not found");
                return;
            }

            if (IsSelected(course.ID))
                Selection.SelectedCourse = null;

            Courses.Remove(course);
            Report($"Deleted course {course.ToLabel()}");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete course");
        }
    }
}