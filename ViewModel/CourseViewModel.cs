using System.ComponentModel;
using System.Collections.ObjectModel;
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
    private readonly IRandomPicker _pickerService;
    private readonly AttendanceDraft _attendance = new();

    public ObservableCollection<Course> Courses { get; } = new();
    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<StudentGroup> Groups { get; } = new();
    public ObservableCollection<Session> Sessions { get; } = new();
    public ObservableCollection<AttendanceItemViewModel> AttendanceList => _attendance.Items;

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

    private int _groupSize = 2; // default value

    private string _selectedDate = DateTime.Today.ToString("yyyy-MM-dd");
    private Session? _selectedSession;

    private readonly List<Task> _pendingLoads = new();

    private int _studentsLoadId;
    private int _groupsLoadId;
    private int _sessionsLoadId;
    private int _attendanceLoadId;

    // getters and setters for each field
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
        }
    }

    // helper method
    private void ResetActivityState()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        Groups.Clear();
        Sessions.Clear();
        _attendance.Clear();
        SelectedSession = null;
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

    public CourseViewModel(
        ICourseRepository courseRepository,
        IStudentRepository studentRepository,
        IGroupRepository groupRepository,
        IAttendanceRepository attendanceRepository,
        IRandomPicker? pickerService = null)
    {
        _courseRepository = courseRepository;
        _studentRepository = studentRepository;
        _groupRepository = groupRepository;
        _attendanceRepository = attendanceRepository;
        _pickerService = pickerService ?? new RandomPickerService();

        _attendance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AttendanceDraft.HasUnsavedChanges))
                OnPropertyChanged(nameof(HasUnsavedChanges));
        };
    }

    // database query and nonquery methods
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

    public async Task AddCourseAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName))
        {
            StatusMessage = "One or more fields are empty";
            return;
        }

        try
        {
            var saved = await Task.Run(() => _courseRepository.AddCourse(new Course(NewCourseCode.Trim(), NewCourseName.Trim())));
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

    public async Task DeleteCourseAsync(Course course)
    {
        try
        {
            if (await Task.Run(() => _courseRepository.DeleteCourse(course.ID)))
            {
                if (SelectedCourse?.ID == course.ID)
                    SelectedCourse = null;
                Courses.Remove(course);
                StatusMessage = $"Deleted course {CourseLabel(course)}";
            }
            else
            {
                StatusMessage = "Course not found";
            }
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't delete course");
        }
    }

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

    public async Task RemoveStudentAsync(Student student)
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            var id = course.ID;
            if (await Task.Run(() => _studentRepository.DeleteStudentFromCourse(id, student.ID)))
            {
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
            else
            {
                StatusMessage = "Couldn't remove student";
            }
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't remove student");
        }
    }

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

    public async Task SaveAttendanceAsync()
    {
        if (SelectedCourse is not { } course)
        {
            StatusMessage = "No course selected";
            return;
        }

        var date = SelectedDate.Trim();
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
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

            int presentCount = snapshot.Count(a => a.IsPresent);
            StatusMessage = $"Saved attendance for {date} ({presentCount}/{snapshot.Count} present)";
        }
        catch (Exception ex)
        {
            ReportError(ex, "Couldn't save attendance");
        }
    }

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

    public void SetAllAttendance(bool isPresent) => _attendance.SetAll(isPresent);

    public void ResetAttendance()
    {
        _attendance.Reset();
        StatusMessage = "Reset attendance";
    }

    public void PickRandomStudent()
    {
        var present = GetPresentStudents();
        if (SelectedCourse is null || present.Count == 0)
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
        StatusMessage = $"Picked {picked} ({present.Count(s => _pickedStudentIds.Contains(s.ID))}/{present.Count})";
    }

    public void ResetPickedStudents()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        StatusMessage = "Reset picker";
    }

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

    // helper methods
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

    private List<Student> GetPresentStudents() => _attendance.GetPresentStudents();

    // shared by add, copy, and import
    private void ShowAddedStudent(Student student)
    {
        Students.Add(student);
        // saved sessions are historical records
        if (!HasSavedSession)
            _attendance.Add(new AttendanceItemViewModel(student, isPresent: false));
    }

    private void RemoveFromDraftAttendance(int studentId)
    {
        if (HasSavedSession) return;
        _attendance.Remove(studentId);
    }

    private static string CourseLabel(Course course) => $"{course.Code} - {course.Name}";

    // race condition guard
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