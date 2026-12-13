using System.Collections.ObjectModel;
using System.ComponentModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using ClassAideApp.Service;

namespace ClassAideApp.ViewModel;

/// <summary>
/// The narrow slice of attendance that grouping and recitation depend on.
/// They need who is present and which date to log under, and nothing else.
/// </summary>
public interface IAttendanceSource : INotifyPropertyChanged
{
    /// <summary>The selected date if it is a valid yyyy-MM-dd, otherwise today. Raises PropertyChanged when the date changes.</summary>
    string ActivityDate { get; }

    List<Student> GetPresentStudents();
}

/// <summary>Attendance for the open course: saved sessions, the selected date, and the editable draft.</summary>
public sealed class AttendanceViewModel : CourseScopedViewModel, IAttendanceSource
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ActivityLogViewModel _log;
    private readonly AttendanceDraft _draft = new();

    private string _selectedDate = IsoDate.Today();
    private Session? _selectedSession;

    private int _sessionsLoadId;
    private int _attendanceLoadId;

    public AttendanceViewModel(
        IAttendanceRepository attendanceRepository,
        IStudentRepository studentRepository,
        ActivityLogViewModel log,
        SharedContext shared) : base(shared)
    {
        ArgumentNullException.ThrowIfNull(attendanceRepository);
        ArgumentNullException.ThrowIfNull(studentRepository);
        ArgumentNullException.ThrowIfNull(log);

        _attendanceRepository = attendanceRepository;
        _studentRepository = studentRepository;
        _log = log;

        _draft.PropertyChanged += OnDraftPropertyChanged;
    }

    public ObservableCollection<Session> Sessions { get; } = new();

    public ReadOnlyObservableCollection<AttendanceItemViewModel> AttendanceList => _draft.Items;

    public string SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (!SetField(ref _selectedDate, value)) return;

            OnPropertyChanged(nameof(ActivityDate));
            OnPropertyChanged(nameof(SuggestedAttendanceCsvFileName));
            Track(LoadAsync());
        }
    }

    public Session? SelectedSession
    {
        get => _selectedSession;
        private set
        {
            if (!SetField(ref _selectedSession, value)) return;

            OnPropertyChanged(nameof(HasSavedSession));
            OnPropertyChanged(nameof(CanRemoveStudents));
        }
    }

    public bool HasSavedSession => _selectedSession is not null;
    public bool CanRemoveStudents => !HasSavedSession;
    public bool HasUnsavedChanges => _draft.HasUnsavedChanges;
    public int PresentCount => _draft.PresentCount;
    public int AbsentCount => _draft.AbsentCount;
    public int TotalCount => _draft.TotalCount;
    public string AttendanceSummary => _draft.AttendanceSummary;

    public string ActivityDate
    {
        get
        {
            string trimmed = SelectedDate.Trim();
            return IsoDate.IsValid(trimmed) ? trimmed : IsoDate.Today();
        }
    }

    public string SuggestedAttendanceCsvFileName => SelectedCourse is { } course
        ? CsvAttendanceExporter.BuildDefaultFileName(course, ActivityDate)
        : "Attendance.csv";

    protected override void OnSelectedCourseChanged()
    {
        OnPropertyChanged(nameof(SuggestedAttendanceCsvFileName));
        Track(LoadSessionsAsync());
        Track(LoadAsync());
    }

    public List<Student> GetPresentStudents() => _draft.GetPresentStudents();

    /// <summary>Loads all saved attendance session dates for the open course.</summary>
    public async Task LoadSessionsAsync()
    {
        var loadId = ++_sessionsLoadId;
        Sessions.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var courseId = course.ID;
            var sessions = await Task.Run(() => _attendanceRepository.GetSessionsForCourse(courseId));

            if (loadId != _sessionsLoadId) return;
            Sessions.ReplaceAll(sessions);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load sessions");
        }
    }

    /// <summary>
    /// Loads the saved attendance for the selected date, or builds an unsaved draft from the roster.
    /// An incomplete date (the user is still typing) just empties the draft instead of hitting storage.
    /// </summary>
    public async Task LoadAsync()
    {
        var loadId = ++_attendanceLoadId;
        _draft.Clear();
        SelectedSession = null;

        string date = SelectedDate.Trim();
        if (SelectedCourse is not { } course || !IsoDate.IsValid(date)) return;

        try
        {
            var courseId = course.ID;
            var (session, items) = await Task.Run(() => ReadAttendance(courseId, date));

            if (loadId != _attendanceLoadId) return;

            SelectedSession = session;
            _draft.Load(items);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load attendance");
        }
    }

    /// <summary>Persists the draft for the selected date, marks it as the saved baseline, and logs the session.</summary>
    public async Task SaveAsync()
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return;
        }

        string date = SelectedDate.Trim();
        if (!IsoDate.IsValid(date))
        {
            Report("Invalid date format (use yyyy-MM-dd)");
            return;
        }

        if (AttendanceList.Count == 0)
        {
            Report("No students to record attendance for");
            return;
        }

        try
        {
            var courseId = course.ID;
            var snapshot = _draft.ToModels();

            var savedSession = await Task.Run(() => _attendanceRepository.SaveAttendance(courseId, date, snapshot));

            int presentCount = snapshot.Count(a => a.IsPresent);
            string summary = $"{presentCount}/{snapshot.Count} present";
            await _log.RecordAsync(courseId, date, "Attendance", $"Recorded attendance: {summary}");

            if (IsSelected(courseId))
                await LoadSessionsAsync();

            // check again after the last await: the user may have switched course while sessions reloaded
            if (!IsSelected(courseId))
            {
                Report($"Saved attendance for {course.ToLabel()} on {date}");
                return;
            }

            if (SelectedDate.Trim() == date)
            {
                SelectedSession = savedSession;
                _draft.MarkSaved(snapshot);
            }

            Report($"Saved attendance for {date} ({summary})");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save attendance");
        }
    }

    /// <summary>Deletes the currently loaded saved session from storage.</summary>
    public async Task DeleteSessionAsync()
    {
        if (SelectedCourse is not { } course || SelectedSession is not { } session)
        {
            Report("No saved session selected");
            return;
        }

        try
        {
            var courseId = course.ID;
            var sessionId = session.ID;
            var deletedDate = session.Date;

            bool deleted = await Task.Run(() => _attendanceRepository.DeleteSession(sessionId));

            if (IsSelected(courseId))
            {
                await LoadSessionsAsync();
                await LoadAsync();
            }

            Report(deleted
                ? $"Deleted attendance session for {deletedDate}"
                : "Session not found");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete attendance session");
        }
    }

    /// <summary>Exports the current attendance list to a CSV file at <paramref name="filePath"/>.</summary>
    public async Task<bool> ExportCsvAsync(string filePath)
    {
        if (SelectedCourse is not { } course)
        {
            Report("No course selected");
            return false;
        }

        string date = SelectedDate.Trim();
        if (!IsoDate.IsValid(date))
        {
            Report("Invalid date format (use yyyy-MM-dd)");
            return false;
        }

        if (AttendanceList.Count == 0)
        {
            Report("No attendance records to export");
            return false;
        }

        try
        {
            var snapshot = _draft.ToModels();
            await CsvAttendanceExporter.ExportToFileAsync(filePath, course, date, snapshot);
            Report($"Exported attendance to {Path.GetFileName(filePath)}");
            return true;
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't export attendance CSV");
            return false;
        }
    }

    public void MarkAllPresent() => _draft.SetAll(true);

    public void MarkAllAbsent() => _draft.SetAll(false);

    /// <summary>Resets every student in the draft to absent.</summary>
    public void Reset()
    {
        _draft.Reset();
        Report("Reset attendance");
    }

    /// <summary>Adds a newly enrolled student to the draft as absent. Saved sessions are historical snapshots and never change.</summary>
    public void AddToDraft(Student student)
    {
        if (HasSavedSession) return;
        _draft.Add(new AttendanceItemViewModel(student, isPresent: false));
    }

    /// <summary>Removes a student from the draft. Saved sessions are historical snapshots and never change.</summary>
    public void RemoveFromDraft(int studentId)
    {
        if (HasSavedSession) return;
        _draft.Remove(studentId);
    }

    private (Session? Session, List<AttendanceItemViewModel> Items) ReadAttendance(int courseId, string date)
    {
        var session = _attendanceRepository.GetSessionByDate(courseId, date);
        if (session is not null)
        {
            var records = _attendanceRepository.GetAttendanceForSession(session.ID);
            return (session, records.Select(r => new AttendanceItemViewModel(r)).ToList());
        }

        var roster = _studentRepository.GetAllStudentsFromCourse(courseId);
        return (null, roster.Select(s => new AttendanceItemViewModel(s, isPresent: false)).ToList());
    }

    private void OnDraftPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(HasUnsavedChanges):
            case nameof(PresentCount):
            case nameof(AbsentCount):
            case nameof(TotalCount):
            case nameof(AttendanceSummary):
                OnPropertyChanged(e.PropertyName);
                break;
        }
    }
}