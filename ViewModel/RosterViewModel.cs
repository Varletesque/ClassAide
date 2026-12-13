using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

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