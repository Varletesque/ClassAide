using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using ClassAideApp.Service;

namespace ClassAideApp.ViewModel;

/// <summary>
/// The single entry point the view binds to. It keeps no state of its own: it builds the focused
/// view models, relays their property changes, forwards calls to them, and coordinates the few
/// workflows that touch more than one part (adding or removing a student).
/// The focused view models are also exposed, so the view can move to them one binding at a time.
/// </summary>
public class ClassViewModel : ViewModelBase
{
    private readonly SharedContext _shared;

    public CoursesViewModel CourseList { get; }
    public RosterViewModel Roster { get; }
    public AttendanceViewModel Attendance { get; }
    public GroupingViewModel Grouping { get; }
    public RecitationViewModel Recitation { get; }
    public ActivityLogViewModel History { get; }

    // activityLogRepository defaults to null so existing unit tests stay compatible without changes
    public ClassViewModel(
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

        _shared = SharedContext.Create();
        var picker = pickerService ?? new RandomPickerService();

        // build order matters: history first, then attendance, which grouping and recitation read from
        History = new ActivityLogViewModel(activityLogRepository, _shared);
        CourseList = new CoursesViewModel(courseRepository, _shared);
        Roster = new RosterViewModel(studentRepository, _shared);
        Attendance = new AttendanceViewModel(attendanceRepository, studentRepository, History, _shared);
        Grouping = new GroupingViewModel(groupRepository, picker, Attendance, History, _shared);
        Recitation = new RecitationViewModel(picker, Attendance, History, _shared);

        foreach (var part in new ViewModelBase[]
                 { _shared.Selection, _shared.Status, CourseList, Roster, Attendance, Grouping, Recitation })
        {
            Relay(part);
        }
    }

    // ---- courses ----

    public ObservableCollection<Course> Courses => CourseList.Courses;

    public string NewCourseCode
    {
        get => CourseList.NewCourseCode;
        set => CourseList.NewCourseCode = value;
    }

    public string NewCourseName
    {
        get => CourseList.NewCourseName;
        set => CourseList.NewCourseName = value;
    }

    public Course? SelectedCourse
    {
        get => _shared.Selection.SelectedCourse;
        set => _shared.Selection.SelectedCourse = value;
    }

    public string StatusMessage
    {
        get => _shared.Status.StatusMessage;
        set => _shared.Status.StatusMessage = value;
    }

    public Task LoadCoursesAsync() => CourseList.LoadAsync();

    public Task AddCourseAsync() => CourseList.AddAsync();

    public Task DeleteCourseAsync(Course course) => CourseList.DeleteAsync(course);

    // ---- roster ----

    public ObservableCollection<Student> Students => Roster.Students;

    public string NewStudentNumber
    {
        get => Roster.NewStudentNumber;
        set => Roster.NewStudentNumber = value;
    }

    public string NewFirstName
    {
        get => Roster.NewFirstName;
        set => Roster.NewFirstName = value;
    }

    public string NewMiddleName
    {
        get => Roster.NewMiddleName;
        set => Roster.NewMiddleName = value;
    }

    public string NewLastName
    {
        get => Roster.NewLastName;
        set => Roster.NewLastName = value;
    }

    public Task LoadStudentsAsync() => Roster.LoadAsync();

    /// <summary>Adds or links a student to the open course and puts them in the attendance draft.</summary>
    public async Task AddStudentAsync()
    {
        var added = await Roster.AddAsync();
        if (added is not null)
            Attendance.AddToDraft(added);
    }

    /// <summary>Removes a student from the open course and cleans up the draft, recitation pool, and groups.</summary>
    public async Task RemoveStudentAsync(Student student)
    {
        ArgumentNullException.ThrowIfNull(student);

        if (!Attendance.CanRemoveStudents)
        {
            StatusMessage = "Can't remove students while a saved attendance session is open";
            return;
        }

        if (!await Roster.RemoveAsync(student)) return;

        Recitation.Forget(student.ID);
        Attendance.RemoveFromDraft(student.ID);
        await Grouping.LoadAsync();
    }

    // ---- attendance ----

    public ObservableCollection<Session> Sessions => Attendance.Sessions;
    public ReadOnlyObservableCollection<AttendanceItemViewModel> AttendanceList => Attendance.AttendanceList;

    public string SelectedDate
    {
        get => Attendance.SelectedDate;
        set => Attendance.SelectedDate = value;
    }

    public Session? SelectedSession => Attendance.SelectedSession;
    public bool HasSavedSession => Attendance.HasSavedSession;
    public bool CanRemoveStudents => Attendance.CanRemoveStudents;
    public bool HasUnsavedChanges => Attendance.HasUnsavedChanges;
    public int PresentCount => Attendance.PresentCount;
    public int AbsentCount => Attendance.AbsentCount;
    public int TotalCount => Attendance.TotalCount;
    public string AttendanceSummary => Attendance.AttendanceSummary;
    public string SuggestedAttendanceCsvFileName => Attendance.SuggestedAttendanceCsvFileName;

    public Task LoadSessionsAsync() => Attendance.LoadSessionsAsync();

    public Task LoadAttendanceAsync() => Attendance.LoadAsync();

    public Task SaveAttendanceAsync() => Attendance.SaveAsync();

    public Task DeleteAttendanceSessionAsync() => Attendance.DeleteSessionAsync();

    public Task<bool> ExportAttendanceCsvAsync(string filePath) => Attendance.ExportCsvAsync(filePath);

    public void MarkAllPresent() => Attendance.MarkAllPresent();

    public void MarkAllAbsent() => Attendance.MarkAllAbsent();

    /// <summary>Kept so the view needn't change; prefer <see cref="MarkAllPresent"/> and <see cref="MarkAllAbsent"/>.</summary>
    public void SetAllAttendance(bool isPresent)
    {
        if (isPresent) MarkAllPresent();
        else MarkAllAbsent();
    }

    public void ResetAttendance() => Attendance.Reset();

    // ---- groups ----

    public ObservableCollection<StudentGroup> Groups => Grouping.Groups;

    public int GroupSize
    {
        get => Grouping.GroupSize;
        set => Grouping.GroupSize = value;
    }

    public void GenerateGroups() => Grouping.Generate();

    public Task LoadGroupsAsync() => Grouping.LoadAsync();

    public Task SaveGroupsAsync() => Grouping.SaveAsync();

    public Task DeleteGroupsAsync() => Grouping.DeleteAsync();

    // ---- recitation ----

    public Student? PickedStudent => Recitation.PickedStudent;

    public void PickRandomStudent() => Recitation.Pick();

    public void ResetPickedStudents() => Recitation.Reset();

    // ---- activity log ----

    public ObservableCollection<ActivityLog> ActivityLogs => History.ActivityLogs;

    public Task LoadActivityLogsAsync() => History.LoadAsync();

    public Task ClearActivityLogsAsync() => History.ClearAsync();

    // ---- background work ----

    /// <summary>Awaits all currently tracked background load and log tasks.</summary>
    public Task WaitForPendingLoadsAsync() => _shared.Work.WaitAllAsync();

    // Every forwarded property keeps the same name on the part and on this facade,
    // so re-raising the part's notification is enough for the view's bindings to update.
    private void Relay(ViewModelBase part)
        => part.PropertyChanged += (_, e) => OnPropertyChanged(e.PropertyName);
}