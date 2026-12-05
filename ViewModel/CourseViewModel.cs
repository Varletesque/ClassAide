using System.ComponentModel;
using System.Collections.ObjectModel;
using ClassAideApp.Data;
using ClassAideApp.Model;
using System.Runtime.CompilerServices;
using ClassAideApp.Service;

namespace ClassAideApp.ViewModel;

public class CourseViewModel : INotifyPropertyChanged
{
    private readonly ICourseRepository _courseRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IGroupRepository _groupRepository;
    private readonly IRandomPicker _pickerService;

    public ObservableCollection<Course> Courses {get;} = new();
    public ObservableCollection<Student> Students {get;} = new();
    public ObservableCollection<StudentGroup> Groups {get;} = new();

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

    // getters and setters for each fields
    public string NewCourseCode
    {
        get => _newCourseCode;
        set {_newCourseCode = value; OnPropertyChanged();}
    }

    public string NewCourseName
    {
        get => _newCourseName;
        set {_newCourseName = value; OnPropertyChanged();}
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set {_statusMessage = value; OnPropertyChanged();}
    }

    public string NewStudentNumber
    {
        get => _newStudentNumber;
        set {_newStudentNumber = value; OnPropertyChanged();}
    }

    public string NewFirstName
    {
        get => _newFirstName;
        set {_newFirstName = value; OnPropertyChanged();}
    }

    public string NewMiddleName
    {
        get => _newMiddleName;
        set {_newMiddleName = value; OnPropertyChanged();}
    }

    public string NewLastName
    {
        get => _newLastName;
        set {_newLastName = value; OnPropertyChanged();}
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
            _ = LoadStudentsAsync();
            _ = LoadGroupsAsync();
        }
    }

    // helper method
    private void ResetActivityState()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        Groups.Clear();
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
        set {_groupSize = value; OnPropertyChanged();}
    }

    public CourseViewModel(
        ICourseRepository courseRepository,
        IStudentRepository studentRepository,
        IGroupRepository groupRepository,
        IRandomPicker? pickerService = null)
        => (_courseRepository, _studentRepository, _groupRepository, _pickerService)
            = (courseRepository, studentRepository, groupRepository, pickerService ?? new RandomPickerService());

    // database query and nonquery methods
    public async Task LoadCoursesAsync()
    {
        try
        {
            var courses = await Task.Run(() => _courseRepository.GetAllCourses());
            Courses.Clear();
            foreach (var c in courses)
            {
                Courses.Add(c);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't load course";
        }
    }

    public async Task AddCourseAsync()
    {
        if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName))
        {
            StatusMessage = "Empty Field";
            return;
        }

        try {
            var saved = await Task.Run(() => _courseRepository.AddCourse(new Course(NewCourseCode.Trim(), NewCourseName.Trim())));
            Courses.Add(saved);

            NewCourseCode = string.Empty;
            NewCourseName = string.Empty;
            StatusMessage = $"Added new course {saved.Name} - {saved.Code}";
        }      
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't save the course";
        }
    }

    public async Task DeleteCourseAsync(Course course)
    {
        try
        {
            if(await Task.Run(() => _courseRepository.DeleteCourse(course.ID)))
            {
                if (SelectedCourse?.ID == course.ID)
                    SelectedCourse = null;
                Courses.Remove(course);
                StatusMessage = $"Deleted {course.Name} - {course.Code}";
            }
            else
            {
                StatusMessage = "Course not found";
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't delete course";
        }
    }

    public async Task LoadStudentsAsync()
    {
        Students.Clear();
        
        if (SelectedCourse is null) return;        

        try
        {
            var course = SelectedCourse;
            var id = course.ID;
            var students = await Task.Run(() => _studentRepository.GetAllStudentsFromCourse(id));

            if (SelectedCourse?.ID != id) return;
            Students.Clear();

            foreach (var s in students)
            {
                Students.Add(s);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't load students";
        }
    }

    public async Task AddStudentAsync()
    {
        if (SelectedCourse is null)
        {
            StatusMessage = "No selected course";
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
            var course = SelectedCourse; // race condition guard
            var id = course.ID;
            // since middle can be null, requires extra work
            string? middle = string.IsNullOrWhiteSpace(NewMiddleName) ? null : NewMiddleName.Trim();
            var entry = new Student(NewStudentNumber.Trim(), NewFirstName.Trim(), middle, NewLastName.Trim()); // convert a blank middlename to NULL
            var saved = await Task.Run(() => _studentRepository.AddStudentToCourse(id, entry));            

            if (saved.Outcome == StudentOutcome.AlreadyAdded)
            {
                StatusMessage = "That student is already in this course";
                return;
            }

            if (SelectedCourse?.ID != id)
            {
                StatusMessage = $"Student added to {course.Code} - {course.Name}";
                return;
            }

            Students.Add(saved.Student);
            NewStudentNumber = string.Empty;
            NewFirstName = string.Empty;
            NewMiddleName = string.Empty;
            NewLastName = string.Empty;

            StatusMessage = saved.Outcome == StudentOutcome.ExistingStudentAdded
                ? $"Existing student added to {course.Code} - {course.Name}"
                : $"New student added to {course.Code} - {course.Name}";
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't add student";
        }
    }

    public async Task RemoveStudentAsync(Student student)
    {
        if (SelectedCourse is null)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            int id = SelectedCourse.ID;
            if (await Task.Run(() => _studentRepository.DeleteStudentFromCourse(id, student.ID)))
            {
                _pickedStudentIds.Remove(student.ID);
                if (PickedStudent?.ID == student.ID)
                    PickedStudent = null;

                await LoadStudentsAsync(); // refresh student list
                await LoadGroupsAsync();
                StatusMessage = "Removed student from course";
            }
            else
            {
                StatusMessage = "Couldn't remove student";
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't delete student";
        }
    }

    public async Task LoadGroupsAsync()
    {
        Groups.Clear();

        if (SelectedCourse is null) return;

        try
        {
            var course = SelectedCourse;
            var id = course.ID;
            var groups = await Task.Run(() => _groupRepository.GetGroupsForCourse(id));

            if (SelectedCourse?.ID != id) return;
            Groups.Clear();

            foreach (var g in groups)
            {
                Groups.Add(g);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't load groups";
        }
    }

    public async Task SaveGroupsAsync()
    {
        if (SelectedCourse is null)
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
            var course = SelectedCourse;
            var id = course.ID;
            var snapshot = Groups.ToList();
            var saved = await Task.Run(() => _groupRepository.SaveGroupsForCourse(id, snapshot));

            if (SelectedCourse?.ID != id)
            {
                StatusMessage = $"Groups saved for {course.Code} - {course.Name}";
                return;
            }

            Groups.Clear();
            foreach (var g in saved)
            {
                Groups.Add(g);
            }

            StatusMessage = $"Saved {saved.Count} group(s)";
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't save groups";
        }
    }

    public async Task DeleteGroupsAsync()
    {
        if (SelectedCourse is null)
        {
            StatusMessage = "No course selected";
            return;
        }

        try
        {
            var course = SelectedCourse;
            var id = course.ID;
            bool deleted = await Task.Run(() => _groupRepository.DeleteGroupsForCourse(id));

            if (SelectedCourse?.ID == id)
                Groups.Clear();

            StatusMessage = deleted ? "Deleted saved groups" : "Cleared groups";
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            StatusMessage = "Couldn't delete groups";
        }
    }
    
    public void PickRandomStudent()
    {
        if (SelectedCourse is null || Students.Count == 0)
        {
            StatusMessage = "No students available to pick";
            return;
        }

        var picked = _pickerService.GetRandomStudent(Students, _pickedStudentIds);
        if (picked is null)
        {
            StatusMessage = "All students have already been picked. Reset to pick again.";
            return;
        }

        _pickedStudentIds.Add(picked.ID);
        PickedStudent = picked;
        StatusMessage = $"Picked {picked} ({_pickedStudentIds.Count}/{Students.Count})";
    }

    public void ResetPickedStudents()
    {
        _pickedStudentIds.Clear();
        PickedStudent = null;
        StatusMessage = "Picker reset";
    }

    public void GenerateGroups()
    {
        if (SelectedCourse is null || Students.Count == 0)
        {
            StatusMessage = "No students available to group";
            return;
        }

        if (GroupSize <= 0)
        {
            StatusMessage = "Group size must be at least 1";
            return;
        }

        Groups.Clear();
        foreach (var group in _pickerService.GetRandomGroup(Students, GroupSize, startIndex: 1))
        {
            Groups.Add(group);
        }

        StatusMessage = $"Created {Groups.Count} group(s)";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}