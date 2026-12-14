using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

public sealed record SharedContext(CourseSelection Selection, StatusReporter Status, PendingWork Work)
{
    public static SharedContext Create() => new(new CourseSelection(), new StatusReporter(), new PendingWork());
}

public sealed class CourseSelection : ViewModelBase
{
    private Course? _selectedCourse;

    public event EventHandler? SelectedCourseChanged;

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            if (!SetField(ref _selectedCourse, value)) return;
            SelectedCourseChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool IsSelected(int courseId) => _selectedCourse?.ID == courseId;
}

public sealed class StatusReporter : ViewModelBase
{
    private string _statusMessage = string.Empty;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public void ReportError(Exception ex, string message)
    {
        Console.Error.WriteLine(ex);
        StatusMessage = message;
    }
}

public sealed class PendingWork
{
    private readonly List<Task> _tasks = new();

    public void Track(Task task)
    {
        ArgumentNullException.ThrowIfNull(task);

        lock (_tasks)
        {
            _tasks.Add(task);
        }

        _ = task.ContinueWith(
            t => { lock (_tasks) { _tasks.Remove(t); } },
            TaskScheduler.Default);
    }

    public async Task WaitAllAsync()
    {
        while (true)
        {
            Task[] pending;
            lock (_tasks)
            {
                pending = _tasks.Where(t => !t.IsCompleted).ToArray();
            }

            if (pending.Length == 0) return;
            await Task.WhenAll(pending);
        }
    }
}