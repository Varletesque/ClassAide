using ClassAideApp.Model;
using ClassAideApp.Service;
using System.ComponentModel;

namespace ClassAideApp.ViewModel;

public sealed class PickerViewModel : CourseScopedViewModel
{
    private readonly IRandomPicker _picker;
    private readonly IAttendanceSource _attendance;
    private readonly ActivityLogViewModel _log;
    private readonly HashSet<int> _pickedStudentIds = new();

    private Student? _pickedStudent;

    public PickerViewModel(
        IRandomPicker picker,
        IAttendanceSource attendance,
        ActivityLogViewModel log,
        SharedContext shared) : base(shared)
    {
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(attendance);
        ArgumentNullException.ThrowIfNull(log);

        _picker = picker;
        _attendance = attendance;
        _log = log;

        _attendance.PropertyChanged += OnAttendanceChanged;
    }

    public Student? PickedStudent
    {
        get => _pickedStudent;
        private set => SetField(ref _pickedStudent, value);
    }

    protected override void OnSelectedCourseChanged() => ClearPool();

    public void Pick()
    {
        var present = _attendance.GetPresentStudents();
        if (SelectedCourse is not { } course || present.Count == 0)
        {
            Report("No present students available to pick");
            return;
        }

        var picked = _picker.GetRandomStudent(present, _pickedStudentIds);
        if (picked is null)
        {
            Report("All present students have already been picked. Reset to pick again.");
            return;
        }

        _pickedStudentIds.Add(picked.ID);
        PickedStudent = picked;

        int pickedCount = present.Count(s => _pickedStudentIds.Contains(s.ID));
        string summary = $"Picked {picked} ({pickedCount}/{present.Count})";

        Track(_log.RecordAsync(course.ID, _attendance.ActivityDate, "Recitation", summary));
        Report(summary);
    }

    public void Reset()
    {
        ClearPool();
        Report("Reset picker");
    }

    public void Forget(int studentId)
    {
        _pickedStudentIds.Remove(studentId);

        if (PickedStudent?.ID == studentId)
            PickedStudent = null;
    }

    private void ClearPool()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
    }

    private void OnAttendanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IAttendanceSource.ActivityDate))
            ClearPool();
    }
}