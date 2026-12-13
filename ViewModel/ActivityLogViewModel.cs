using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>
/// Date-stamped activity history of the open course. The repository is optional; without one,
/// the log stays empty and <see cref="RecordAsync"/> does nothing, so no other class needs a null check.
/// </summary>
public sealed class ActivityLogViewModel : CourseScopedViewModel
{
    private readonly IActivityLogRepository? _repository;
    private int _loadId;

    public ActivityLogViewModel(IActivityLogRepository? repository, SharedContext shared) : base(shared)
    {
        _repository = repository;
    }

    public ObservableCollection<ActivityLog> ActivityLogs { get; } = new();

    protected override void OnSelectedCourseChanged() => Track(LoadAsync());

    /// <summary>Loads the activity logs for the open course.</summary>
    public async Task LoadAsync()
    {
        var loadId = ++_loadId;
        ActivityLogs.Clear();

        if (SelectedCourse is not { } course || _repository is not { } repository) return;

        try
        {
            var courseId = course.ID;
            var logs = await Task.Run(() => repository.GetLogsForCourse(courseId));

            if (loadId != _loadId) return;
            ActivityLogs.ReplaceAll(logs);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load activity logs");
        }
    }

    /// <summary>Clears all stored activity logs for the open course.</summary>
    public async Task ClearAsync()
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return;
        }

        if (_repository is not { } repository)
        {
            Report("Activity logging is not enabled");
            return;
        }

        try
        {
            var courseId = course.ID;
            bool cleared = await Task.Run(() => repository.ClearLogsForCourse(courseId));

            if (IsSelected(courseId))
                ActivityLogs.Clear();

            Report(cleared ? "Cleared activity log" : "Activity log is already empty");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't clear activity log");
        }
    }

    /// <summary>Appends one entry. Failures are logged to stderr only, so they never overwrite the status line.</summary>
    public async Task RecordAsync(int courseId, string date, string activityType, string summary)
    {
        if (_repository is not { } repository) return;

        try
        {
            var entry = new ActivityLog(courseId, date, activityType, summary);
            var saved = await Task.Run(() => repository.AddLog(entry));

            if (IsSelected(courseId))
                ActivityLogs.Insert(0, saved);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
    }
}