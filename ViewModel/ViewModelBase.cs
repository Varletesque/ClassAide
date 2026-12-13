using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public abstract class CourseScopedViewModel : ViewModelBase
{
    private readonly SharedContext _shared;

    protected CourseScopedViewModel(SharedContext shared)
    {
        ArgumentNullException.ThrowIfNull(shared);

        _shared = shared;
        _shared.Selection.SelectedCourseChanged += (_, _) => OnSelectedCourseChanged();
    }

    protected CourseSelection Selection => _shared.Selection;

    protected Course? SelectedCourse => _shared.Selection.SelectedCourse;

    protected bool IsSelected(int courseId) => _shared.Selection.IsSelected(courseId);

    protected void Report(string message) => _shared.Status.StatusMessage = message;

    protected void ReportError(Exception ex, string message) => _shared.Status.ReportError(ex, message);

    protected void Track(Task work) => _shared.Work.Track(work);

    protected virtual void OnSelectedCourseChanged() { }
}