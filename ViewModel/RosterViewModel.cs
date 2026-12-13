using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>The enrolled students of the open course and the add-student form.</summary>
public sealed class RosterViewModel : CourseScopedViewModel
{
    private readonly IStudentRepository _repository;
    private int _loadId;

    private string _newStudentNumber = string.Empty;
    private string _newFirstName = string.Empty;
    private string _newMiddleName = string.Empty;
    private string _newLastName = string.Empty;

    public RosterViewModel(IStudentRepository repository, SharedContext shared) : base(shared)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public ObservableCollection<Student> Students { get; } = new();

    public string NewStudentNumber
    {
        get => _newStudentNumber;
        set => SetField(ref _newStudentNumber, value);
    }

    public string NewFirstName
    {
        get => _newFirstName;
        set => SetField(ref _newFirstName, value);
    }

    public string NewMiddleName
    {
        get => _newMiddleName;
        set => SetField(ref _newMiddleName, value);
    }

    public string NewLastName
    {
        get => _newLastName;
        set => SetField(ref _newLastName, value);
    }

    private bool HasRequiredFields
        => !string.IsNullOrWhiteSpace(NewStudentNumber)
           && !string.IsNullOrWhiteSpace(NewFirstName)
           && !string.IsNullOrWhiteSpace(NewLastName);

    protected override void OnSelectedCourseChanged() => Track(LoadAsync());

    /// <summary>Loads the enrolled student roster for the open course.</summary>
    public async Task LoadAsync()
    {
        var loadId = ++_loadId;
        Students.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var courseId = course.ID;
            var students = await Task.Run(() => _repository.GetAllStudentsFromCourse(courseId));

            if (loadId != _loadId) return;
            Students.ReplaceAll(students);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load students");
        }
    }

    /// <summary>
    /// Adds or links the student typed into the form to the open course.
    /// Returns the student now shown in the roster, or null if nothing was added or the user switched courses meanwhile.
    /// The caller uses the return value to update anything else that depends on the roster.
    /// </summary>
    public async Task<Student?> AddAsync()
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return null;
        }

        if (!HasRequiredFields)
        {
            Report("One or more fields are empty");
            return null;
        }

        try
        {
            var courseId = course.ID;
            string? middle = string.IsNullOrWhiteSpace(NewMiddleName) ? null : NewMiddleName.Trim();
            var entry = new Student(NewStudentNumber.Trim(), NewFirstName.Trim(), middle, NewLastName.Trim());
            var saved = await Task.Run(() => _repository.AddStudentToCourse(courseId, entry));

            if (saved.Outcome == StudentOutcome.AlreadyAdded)
            {
                Report("That student is already in this course");
                return null;
            }

            if (!IsSelected(courseId))
            {
                Report($"Added student to {course.ToLabel()}");
                return null;
            }

            Students.Add(saved.Student);
            ClearForm();

            Report(saved.Outcome == StudentOutcome.ExistingStudentAdded
                ? $"Added existing student to {course.ToLabel()}"
                : $"Added new student to {course.ToLabel()}");

            return saved.Student;
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't add student");
            return null;
        }
    }

    /// <summary>
    /// Removes a student from the open course. Returns true only when the student was deleted
    /// and the course is still open, meaning the caller should clean up anything that referenced them.
    /// </summary>
    public async Task<bool> RemoveAsync(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return false;
        }

        try
        {
            var courseId = course.ID;
            var studentId = student.ID;
            bool removed = await Task.Run(() => _repository.DeleteStudentFromCourse(courseId, studentId));
            if (!removed)
            {
                Report("Couldn't remove student");
                return false;
            }

            Report("Removed student from course");
            if (!IsSelected(courseId)) return false;

            // remove by id: the instance the UI passed in is not guaranteed to be the one in the list
            var shown = Students.FirstOrDefault(s => s.ID == studentId);
            if (shown is not null)
                Students.Remove(shown);

            return true;
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't remove student");
            return false;
        }
    }

    private void ClearForm()
    {
        NewStudentNumber = string.Empty;
        NewFirstName = string.Empty;
        NewMiddleName = string.Empty;
        NewLastName = string.Empty;
    }
}