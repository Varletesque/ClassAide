using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using ClassAideApp.Service;

namespace ClassAideApp.ViewModel;

/// <summary>Random groups of present students: generate a draft, then save or delete it.</summary>
public sealed class GroupingViewModel : CourseScopedViewModel
{
    private readonly IGroupRepository _repository;
    private readonly IRandomPicker _picker;
    private readonly IAttendanceSource _attendance;
    private readonly ActivityLogViewModel _log;

    private int _groupSize = 2;
    private int _loadId;

    public GroupingViewModel(
        IGroupRepository repository,
        IRandomPicker picker,
        IAttendanceSource attendance,
        ActivityLogViewModel log,
        SharedContext shared) : base(shared)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(attendance);
        ArgumentNullException.ThrowIfNull(log);

        _repository = repository;
        _picker = picker;
        _attendance = attendance;
        _log = log;
    }

    public ObservableCollection<StudentGroup> Groups { get; } = new();

    public int GroupSize
    {
        get => _groupSize;
        set => SetField(ref _groupSize, value);
    }

    protected override void OnSelectedCourseChanged() => Track(LoadAsync());

    /// <summary>Loads persisted student groups for the open course.</summary>
    public async Task LoadAsync()
    {
        var loadId = ++_loadId;
        Groups.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var courseId = course.ID;
            var groups = await Task.Run(() => _repository.GetGroupsForCourse(courseId));

            if (loadId != _loadId) return;
            Groups.ReplaceAll(groups);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load groups");
        }
    }

    /// <summary>Divides the currently present students into randomized groups of <see cref="GroupSize"/>.</summary>
    public void Generate()
    {
        var present = _attendance.GetPresentStudents();
        if (SelectedCourse is null || present.Count == 0)
        {
            Report("No present students available to group");
            return;
        }

        if (GroupSize <= 0)
        {
            Report("Group size must be at least 1");
            return;
        }

        // logging happens in SaveAsync so reshuffling drafts does not clutter activity history
        Groups.ReplaceAll(_picker.GetRandomGroup(present, GroupSize, startIndex: 1));
        Report($"Created {Groups.Count} group(s)");
    }

    /// <summary>Persists the current groups for the open course and logs the event.</summary>
    public async Task SaveAsync()
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return;
        }

        if (Groups.Count == 0)
        {
            Report("No groups to save");
            return;
        }

        try
        {
            // capture everything the log entry needs before awaiting; the date box may change meanwhile
            var courseId = course.ID;
            var date = _attendance.ActivityDate;
            var snapshot = Groups.ToList();

            var saved = await Task.Run(() => _repository.SaveGroupsForCourse(courseId, snapshot));

            await _log.RecordAsync(courseId, date, "Groups", $"Saved {saved.Count} group(s)");

            if (!IsSelected(courseId))
            {
                Report($"Saved groups for {course.ToLabel()}");
                return;
            }

            Groups.ReplaceAll(saved);
            Report($"Saved {saved.Count} group(s)");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save groups");
        }
    }

    /// <summary>Deletes all saved groups for the open course.</summary>
    public async Task DeleteAsync()
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return;
        }

        try
        {
            var courseId = course.ID;
            bool deleted = await Task.Run(() => _repository.DeleteGroupsForCourse(courseId));

            if (IsSelected(courseId))
                Groups.Clear();

            Report(deleted ? "Deleted saved groups" : "Cleared groups");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete groups");
        }
    }
}