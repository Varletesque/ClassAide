using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>What every part of the screen shares: the open course, the status line, and in-flight background work.</summary>
public sealed record SharedContext(CourseSelection Selection, StatusReporter Status, PendingWork Work)
{
    public static SharedContext Create() => new(new CourseSelection(), new StatusReporter(), new PendingWork());
}

/// <summary>Holds the open course and announces changes so each part can reset and reload itself.</summary>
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

/// <summary>The one status line shown to the user.</summary>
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

/// <summary>Tracks fire-and-forget loads so callers (and tests) can wait for them to finish.</summary>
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