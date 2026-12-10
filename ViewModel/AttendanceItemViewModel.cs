using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

public class AttendanceItemViewModel : INotifyPropertyChanged
{
    private bool _isPresent;

    public Student Student { get; }
    public string DisplayName { get; }

    public bool IsPresent
    {
        get => _isPresent;
        set
        {
            if (_isPresent == value) return;
            _isPresent = value;
            OnPropertyChanged();
        }
    }

    public AttendanceItemViewModel(Student student, bool isPresent = false)
    {
        Student = student;
        DisplayName = BuildDisplayName(student);
        _isPresent = isPresent;
    }

    public AttendanceItemViewModel(StudentAttendance record)
        : this(record.Student, record.IsPresent) { }

    public void Toggle() => IsPresent = !IsPresent;

    public StudentAttendance ToModel() => new(Student, IsPresent);

    private static string BuildDisplayName(Student student)
        => string.IsNullOrWhiteSpace(student.MiddleName)
            ? $"{student.LastName}, {student.FirstName}"
            : $"{student.LastName}, {student.FirstName} {student.MiddleName}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}