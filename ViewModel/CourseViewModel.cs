using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using ClassAideApp.Data;
using ClassAideApp.Model;
using ClassAideApp.Service;

namespace ClassAideApp.ViewModel;

public class CourseViewModel : INotifyPropertyChanged
{
    private readonly ICourseRepository _courseRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IGroupRepository _groupRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IActivityLogRepository? _activityLogRepository;
    private readonly IRandomPicker _pickerService;
    private readonly AttendanceDraft _attendance = new();

    public ObservableCollection<Course> Courses { get; } = new();
    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<StudentGroup> Groups { get; } = new();
    public ObservableCollection<Session> Sessions { get; } = new();
    public ObservableCollection<ActivityLog> ActivityLogs { get; } = new();
    public ReadOnlyObservableCollection<AttendanceItemViewModel> AttendanceList => _attendance.Items;

    private Course? _selectedCourse;
    private string _newCourseCode = string.Empty;
    private string _newCourseName = string.Empty;
    private string _statusMessage = string.Empty;

    private Student? _pickedStudent;
    private readonly HashSet<int> _pickedStudentIds = new();
    private string _newStudentNumber = string.Empty;
    private string _newFirstName = string.Empty;
    private string _newMiddleName = string.Empty;
    private string _newLastName = string.Empty;

    private int _groupSize = 2;

    private string _selectedDate = DateTime.Today.ToString("yyyy-MM-dd");
    private Session? _selectedSession;

    private readonly List<Task> _pendingLoads = new();

    private int _studentsLoadId;
    private int _groupsLoadId;
    private int _sessionsLoadId;
    private int _attendanceLoadId;
    private int _activityLogsLoadId;

    public string NewCourseCode
    {
        get => _newCourseCode;
        set { _newCourseCode = value; OnPropertyChanged(); }
    }

    public string NewCourseName
    {
        get => _newCourseName;
        set { _newCourseName = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public string NewStudentNumber
    {
        get => _newStudentNumber;
        set { _newStudentNumber = value; OnPropertyChanged(); }
    }

    public string NewFirstName
    {
        get => _newFirstName;
        set { _newFirstName = value; OnPropertyChanged(); }
    }

    public string NewMiddleName
    {
        get => _newMiddleName;
        set { _newMiddleName = value; OnPropertyChanged(); }
    }

    public string NewLastName
    {
        get => _newLastName;
        set { _newLastName = value; OnPropertyChanged(); }
    }

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            if (_selectedCourse == value) return;
            _selectedCourse = value;
            OnPropertyChanged();

            ResetActivityState();
            TrackLoad(LoadStudentsAsync());
            TrackLoad(LoadGroupsAsync());
            TrackLoad(LoadSessionsAsync());
            TrackLoad(LoadAttendanceAsync());
            TrackLoad(LoadActivityLogsAsync());
        }
    }

    public Student? PickedStudent
    {
        get => _pickedStudent;
        private set
        {
            if (_pickedStudent == value) return;
            _pickedStudent = value;
            OnPropertyChanged();
        }
    }

    public int GroupSize
    {
        get => _groupSize;
        set { _groupSize = value; OnPropertyChanged(); }
    }

    public string SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (_selectedDate == value) return;
            _selectedDate = value;
            OnPropertyChanged();

            TrackLoad(LoadAttendanceAsync());
        }
    }

    public Session? SelectedSession
    {
        get => _selectedSession;
        private set
        {
            if (_selectedSession == value) return;
            _selectedSession = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSavedSession));
            OnPropertyChanged(nameof(CanRemoveStudents));
        }
    }

    public bool HasSavedSession => _selectedSession is not null;
    public bool CanRemoveStudents => !HasSavedSession;
    public bool HasUnsavedChanges => _attendance.HasUnsavedChanges;
    public int PresentCount => _attendance.PresentCount;
    public int AbsentCount => _attendance.AbsentCount;
    public int TotalCount => _attendance.TotalCount;
    public string AttendanceSummary => _attendance.AttendanceSummary;

    public string SuggestedAttendanceCsvFileName => SelectedCourse is { } course
        ? CsvAttendanceExporter.BuildDefaultFileName(course, EffectiveActivityDate())
        : "Attendance.csv";

    public CourseViewModel(
        ICourseRepository courseRepository,
        IStudentRepository studentRepository,
        IGroupRepository groupRepository,
        IAttendanceRepository attendanceRepository,
        IActivityLogRepository? activityLogRepository = null,
        IRandomPicker? pickerService = null)
    {
        ArgumentNullException.ThrowIfNull(courseRepository);
        ArgumentNullException.ThrowIfNull(studentRepository);
        ArgumentNullException.ThrowIfNull(groupRepository);
        ArgumentNullException.ThrowIfNull(attendanceRepository);

        _courseRepository = courseRepository;
        _studentRepository = studentRepository;
        _groupRepository = groupRepository;
        _attendanceRepository = attendanceRepository;
        _activityLogRepository = activityLogRepository;
        _pickerService = pickerService ?? new RandomPickerService();

        _attendance.PropertyChanged += OnAttendanceDraftPropertyChanged;
    }

    /// <summary>Loads all saved courses from storage into the Courses collection.</summary>
    public async Task LoadCoursesAsync()
    {
        try
        {
            var courses = await Task.Run(() => _courseRepository.GetAllCourses());
            ReplaceAll(Courses, courses);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load courses");
        }
    }

    /// <summary>Validates and persists a new course using NewCourseCode and NewCourseName.</summary>
    public async Task AddCourseAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName))
        {
            StatusMessage = "One or more fields are empty";
            return;
        }

        try
        {
            var newCourse = new Course(NewCourseCode.Trim(), NewCourseName.Trim());
            var saved = await Task.Run(() => _courseRepository.AddCourse(newCourse));
            Courses.Add(saved);

            NewCourseCode = string.Empty;
            NewCourseName = string.Empty;
            StatusMessage = $"Added new course {CourseLabel(saved)}";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save course");
        }
    }

    /// <summary>Deletes a course and clears SelectedCourse if it was active.</summary>
    public async Task DeleteCourseAsync(Course course)
    {
        ArgumentNullException.ThrowIfNull(course);

        try
        {
            bool deleted = await Task.Run(() => _courseRepository.DeleteCourse(course.ID));
            if (!deleted)
            {
                StatusMessage = "Course not found";
                return;
            }

            if (SelectedCourse?.ID == course.ID)
                SelectedCourse = null;

            Courses.Remove(course);
            StatusMessage = $"Deleted course {CourseLabel(course)}";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete course");
        }
    }

    /// <summary>Loads the enrolled student roster for the currently selected course.</summary>
    public async Task LoadStudentsAsync()
    {
        var loadId = ++_studentsLoadId;
        Students.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var id = course.ID;
            var students = await Task.Run(() => _studentRepository.GetAllStudentsFromCourse(id));

            if (loadId != _studentsLoadId) return;
            ReplaceAll(Students, students);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load students");
        }
    }

    /// <summary>Adds or links a student to the selected course and updates the active draft roster.</summary>
    public async Task AddStudentAsync()
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewStudentNumber)
            || string.IsNullOrWhiteSpace(NewFirstName)
            || string.IsNullOrWhiteSpace(NewLastName))
        {
            StatusMessage = "One or more fields are empty";
            return;
        }

        try
        {
            var id = course.ID;
            string? middle = string.IsNullOrWhiteSpace(NewMiddleName) ? null : NewMiddleName.Trim();
            var entry = new Student(NewStudentNumber.Trim(), NewFirstName.Trim(), middle, NewLastName.Trim());
            var saved = await Task.Run(() => _studentRepository.AddStudentToCourse(id, entry));

            if (saved.Outcome == StudentOutcome.AlreadyAdded)
            {
                StatusMessage = "That student is already in this course";
                return;
            }

            if (!IsSelected(id))
            {
                StatusMessage = $"Added student to {CourseLabel(course)}";
                return;
            }

            ShowAddedStudent(saved.Student);

            NewStudentNumber = string.Empty;
            NewFirstName = string.Empty;
            NewMiddleName = string.Empty;
            NewLastName = string.Empty;

            StatusMessage = saved.Outcome == StudentOutcome.ExistingStudentAdded
                ? $"Added existing student to {CourseLabel(course)}"
                : $"Added new student to {CourseLabel(course)}";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't add student");
        }
    }

    /// <summary>Removes a student from the selected course and refreshes roster, draft, and group state.</summary>
    public async Task RemoveStudentAsync(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            var id = course.ID;
            bool removed = await Task.Run(() => _studentRepository.DeleteStudentFromCourse(id, student.ID));
            if (!removed)
            {
                StatusMessage = "Couldn't remove student";
                return;
            }

            if (IsSelected(id))
            {
                _pickedStudentIds.Remove(student.ID);
                if (PickedStudent?.ID == student.ID)
                    PickedStudent = null;

                RemoveFromDraftAttendance(student.ID);
                await LoadStudentsAsync();
                await LoadGroupsAsync();
            }

            StatusMessage = "Removed student from course";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't remove student");
        }
    }

    /// <summary>Loads persisted student groups for the currently selected course.</summary>
    public async Task LoadGroupsAsync()
    {
        var loadId = ++_groupsLoadId;
        Groups.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var id = course.ID;
            var groups = await Task.Run(() => _groupRepository.GetGroupsForCourse(id));

            if (loadId != _groupsLoadId) return;
            ReplaceAll(Groups, groups);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load groups");
        }
    }

    /// <summary>Persists the current generated groups for the selected course and logs the event.</summary>
    public async Task SaveGroupsAsync()
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        if (Groups.Count == 0)
        {
            StatusMessage = "No groups to save";
            return;
        }

        try
        {
            var id = course.ID;
            var snapshot = Groups.ToList();
            var saved = await Task.Run(() => _groupRepository.SaveGroupsForCourse(id, snapshot));

            TrackLoad(RecordActivityAsync(id, EffectiveActivityDate(), "Groups", $"Saved {saved.Count} group(s)"));

            if (!IsSelected(id))
            {
                StatusMessage = $"Saved groups for {CourseLabel(course)}";
                return;
            }

            ReplaceAll(Groups, saved);
            StatusMessage = $"Saved {saved.Count} group(s)";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save groups");
        }
    }

    /// <summary>Deletes all saved groups for the selected course.</summary>
    public async Task DeleteGroupsAsync()
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            var id = course.ID;
            bool deleted = await Task.Run(() => _groupRepository.DeleteGroupsForCourse(id));

            if (IsSelected(id))
                Groups.Clear();

            StatusMessage = deleted ? "Deleted saved groups" : "Cleared groups";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete groups");
        }
    }

    /// <summary>Loads all saved attendance session dates for the selected course.</summary>
    public async Task LoadSessionsAsync()
    {
        var loadId = ++_sessionsLoadId;
        Sessions.Clear();

        if (SelectedCourse is not { } course) return;

        try
        {
            var id = course.ID;
            var sessions = await Task.Run(() => _attendanceRepository.GetSessionsForCourse(id));

            if (loadId != _sessionsLoadId) return;
            ReplaceAll(Sessions, sessions);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load sessions");
        }
    }

    /// <summary>Loads saved attendance for SelectedDate or initializes an unsaved draft from the roster.</summary>
    public async Task LoadAttendanceAsync()
    {
        var loadId = ++_attendanceLoadId;
        _attendance.Clear();
        SelectedSession = null;

        if (SelectedCourse is not { } course || string.IsNullOrWhiteSpace(SelectedDate)) return;

        try
        {
            var id = course.ID;
            var date = SelectedDate.Trim();

            var (session, items) = await Task.Run(() => ReadAttendance(id, date)); // ERROR

            if (loadId != _attendanceLoadId) return;

            SelectedSession = session;
            _attendance.Load(items);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load attendance");
        }
    }

    /// <summary>Persists attendance for SelectedDate, updates the saved baseline, and logs the session.</summary>
    public async Task SaveAttendanceAsync()
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        var date = SelectedDate.Trim();
        if (!IsValidIsoDate(date))
        {
            StatusMessage = "Invalid date format (use yyyy-MM-dd)";
            return;
        }

        if (AttendanceList.Count == 0)
        {
            StatusMessage = "No students to record attendance for";
            return;
        }

        try
        {
            var id = course.ID;
            var snapshot = _attendance.ToModels();

            var savedSession = await Task.Run(() => _attendanceRepository.SaveAttendance(id, date, snapshot));

            int presentCount = snapshot.Count(a => a.IsPresent);
            TrackLoad(RecordActivityAsync(
                id,
                date,
                "Attendance",
                $"Recorded attendance: {presentCount}/{snapshot.Count} present"));

            if (!IsSelected(id))
            {
                StatusMessage = $"Saved attendance for {CourseLabel(course)} on {date}";
                return;
            }

            await LoadSessionsAsync();
            if (SelectedDate.Trim() == date)
            {
                SelectedSession = savedSession;
                _attendance.MarkSaved(snapshot);
            }

            StatusMessage = $"Saved attendance for {date} ({presentCount}/{snapshot.Count} present)";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save attendance");
        }
    }

    /// <summary>Deletes the currently loaded historical attendance session from storage.</summary>
    public async Task DeleteAttendanceSessionAsync()
    {
        if (SelectedCourse is not { } course || SelectedSession is not { } session)
        {
            StatusMessage = "No saved session selected";
            return;
        }

        try
        {
            var id = course.ID;
            var sessionId = session.ID;
            var deletedDate = session.Date;

            bool deleted = await Task.Run(() => _attendanceRepository.DeleteSession(sessionId));

            if (IsSelected(id))
            {
                await LoadSessionsAsync();
                await LoadAttendanceAsync();
            }

            StatusMessage = deleted
                ? $"Deleted attendance session for {deletedDate}"
                : "Session not found";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete attendance session");
        }
    }

    /// <summary>Exports the current attendance list to an offline CSV file at filePath.</summary>
    public async Task<bool> ExportAttendanceCsvAsync(string filePath)
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return false;
        }

        string date = SelectedDate.Trim();
        if (!IsValidIsoDate(date))
        {
            StatusMessage = "Invalid date format (use yyyy-MM-dd)";
            return false;
        }

        if (AttendanceList.Count == 0)
        {
            StatusMessage = "No attendance records to export";
            return false;
        }

        try
        {
            var snapshot = _attendance.ToModels();
            await CsvAttendanceExporter.ExportToFileAsync(filePath, course, date, snapshot);
            StatusMessage = $"Exported attendance to {Path.GetFileName(filePath)}";
            return true;
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't export attendance CSV");
            return false;
        }
    }

    /// <summary>Loads date-stamped activity logs for the currently selected course.</summary>
    public async Task LoadActivityLogsAsync()
    {
        var loadId = ++_activityLogsLoadId;
        ActivityLogs.Clear();

        if (SelectedCourse is not { } course || _activityLogRepository is null) return;

        try
        {
            var id = course.ID;
            var logs = await Task.Run(() => _activityLogRepository.GetLogsForCourse(id));

            if (loadId != _activityLogsLoadId) return;
            ReplaceAll(ActivityLogs, logs);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't load activity logs");
        }
    }

    /// <summary>Clears all stored activity logs for the currently selected course.</summary>
    public async Task ClearActivityLogsAsync()
    {
        if (SelectedCourse is not { } course || _activityLogRepository is null)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            var id = course.ID;
            bool cleared = await Task.Run(() => _activityLogRepository.ClearLogsForCourse(id));

            if (IsSelected(id))
                ActivityLogs.Clear();

            StatusMessage = cleared ? "Cleared activity log" : "Activity log is already empty";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't clear activity log");
        }
    }

    /// <summary>Sets every student in the current attendance draft to present or absent.</summary>
    public void SetAllAttendance(bool isPresent) => _attendance.SetAll(isPresent);

    /// <summary>Resets every student in the current attendance draft to absent.</summary>
    public void ResetAttendance()
    {
        _attendance.Reset();
        StatusMessage = "Reset attendance";
    }

    /// <summary>Picks an unpicked present student at random and logs the recitation call.</summary>
    public void PickRandomStudent()
    {
        var present = GetPresentStudents();
        if (SelectedCourse is not { } course || present.Count == 0)
        {
            StatusMessage = "No present students available to pick";
            return;
        }

        var picked = _pickerService.GetRandomStudent(present, _pickedStudentIds);
        if (picked is null)
        {
            StatusMessage = "All present students have already been picked. Reset to pick again.";
            return;
        }

        _pickedStudentIds.Add(picked.ID);
        PickedStudent = picked;

        int pickedCount = present.Count(s => _pickedStudentIds.Contains(s.ID));
        TrackLoad(RecordActivityAsync(
            course.ID,
            EffectiveActivityDate(),
            "Recitation",
            $"Picked {picked} ({pickedCount}/{present.Count})"));
        StatusMessage = $"Picked {picked} ({pickedCount}/{present.Count})";
    }

    /// <summary>Clears the in-memory recitation pool so present students can be picked again.</summary>
    public void ResetPickedStudents()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        StatusMessage = "Reset picker";
    }

    /// <summary>Divides currently present students into randomized groups of GroupSize.</summary>
    public void GenerateGroups()
    {
        var present = GetPresentStudents();
        if (SelectedCourse is null || present.Count == 0)
        {
            StatusMessage = "No present students available to group";
            return;
        }

        if (GroupSize <= 0)
        {
            StatusMessage = "Group size must be at least 1";
            return;
        }

        ReplaceAll(Groups, _pickerService.GetRandomGroup(present, GroupSize, startIndex: 1));
        StatusMessage = $"Created {Groups.Count} group(s)";
    }

    /// <summary>Awaits all currently tracked background load and log tasks.</summary>
    public async Task WaitForPendingLoadsAsync()
    {
        while (true)
        {
            Task[] pending;
            lock (_pendingLoads)
            {
                pending = _pendingLoads.Where(t => !t.IsCompleted).ToArray();
            }

            if (pending.Length == 0) return;
            await Task.WhenAll(pending);
        }
    }

    private void OnAttendanceDraftPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AttendanceDraft.HasUnsavedChanges):
                OnPropertyChanged(nameof(HasUnsavedChanges));
                break;
            case nameof(AttendanceDraft.PresentCount):
                OnPropertyChanged(nameof(PresentCount));
                break;
            case nameof(AttendanceDraft.AbsentCount):
                OnPropertyChanged(nameof(AbsentCount));
                break;
            case nameof(AttendanceDraft.TotalCount):
                OnPropertyChanged(nameof(TotalCount));
                break;
            case nameof(AttendanceDraft.AttendanceSummary):
                OnPropertyChanged(nameof(AttendanceSummary));
                break;
        }
    }

    private void ResetActivityState()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        Groups.Clear();
        Sessions.Clear();
        ActivityLogs.Clear();
        _attendance.Clear();
        SelectedSession = null;
    }

    private void TrackLoad(Task loadTask)
    {
        lock (_pendingLoads)
        {
            _pendingLoads.Add(loadTask);
        }

        _ = loadTask.ContinueWith(
            t => { lock (_pendingLoads) { _pendingLoads.Remove(t); } },
            TaskScheduler.Default);
    }

    private async Task RecordActivityAsync(int courseId, string date, string activityType, string summary)
    {
        if (_activityLogRepository is null) return;

        try
        {
            var entry = new ActivityLog(courseId, date, activityType, summary);
            var saved = await Task.Run(() => _activityLogRepository.AddLog(entry));

            if (IsSelected(courseId))
                ActivityLogs.Insert(0, saved);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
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

    private string EffectiveActivityDate()
    {
        string trimmed = SelectedDate.Trim();
        return IsValidIsoDate(trimmed)
            ? trimmed
            : DateTime.Today.ToString("yyyy-MM-dd");
    }

    private static bool IsValidIsoDate(string value)
        => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    private List<Student> GetPresentStudents() => _attendance.GetPresentStudents();

    private void ShowAddedStudent(Student student)
    {
        Students.Add(student);

        if (!HasSavedSession)
            _attendance.Add(new AttendanceItemViewModel(student, isPresent: false));
    }

    private void RemoveFromDraftAttendance(int studentId)
    {
        if (HasSavedSession) return;
        _attendance.Remove(studentId);
    }

    private static string CourseLabel(Course course) => $"{course.Code} - {course.Name}";

    private bool IsSelected(int courseId) => SelectedCourse?.ID == courseId;

    private static void ReplaceAll<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    private void ReportError(Exception ex, string message)
    {
        Console.Error.WriteLine(ex);
        StatusMessage = message;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}