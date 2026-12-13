using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>INotifyPropertyChanged plumbing, so a view model only declares its state.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Assigns the field and raises PropertyChanged, but only when the value actually changed.</summary>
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

/// <summary>
/// Base for view models that work on "the open course". It hides the shared plumbing
/// (selection, status line, background-work tracking) and calls <see cref="OnSelectedCourseChanged"/>
/// whenever the open course changes, so each part resets and reloads only its own state.
/// </summary>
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

    /// <summary>
    /// Guards against stale async completions: after an await, check this before touching UI state,
    /// because the user may have switched courses while the work was running.
    /// </summary>
    protected bool IsSelected(int courseId) => _shared.Selection.IsSelected(courseId);

    protected void Report(string message) => _shared.Status.StatusMessage = message;

    protected void ReportError(Exception ex, string message) => _shared.Status.ReportError(ex, message);

    protected void Track(Task work) => _shared.Work.Track(work);

    /// <summary>Override to reset and reload this part's state. The default does nothing.</summary>
    protected virtual void OnSelectedCourseChanged() { }
}