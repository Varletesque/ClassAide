using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

public class AttendanceDraft : INotifyPropertyChanged
{
    private readonly ObservableCollection<AttendanceItemViewModel> _items = new();
    private readonly HashSet<int> _savedPresentIds = new();
    private bool _hasUnsavedChanges;
    private int _presentCount;
    private int _totalCount;

    public ReadOnlyObservableCollection<AttendanceItemViewModel> Items { get; }

    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        private set
        {
            if (_hasUnsavedChanges == value) return;
            _hasUnsavedChanges = value;
            OnPropertyChanged();
        }
    }

    public int PresentCount
    {
        get => _presentCount;
        private set
        {
            if (_presentCount == value) return;
            _presentCount = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AbsentCount));
            OnPropertyChanged(nameof(AttendanceSummary));
        }
    }

    public int TotalCount
    {
        get => _totalCount;
        private set
        {
            if (_totalCount == value) return;
            _totalCount = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(AbsentCount));
            OnPropertyChanged(nameof(AttendanceSummary));
        }
    }

    public int AbsentCount => TotalCount - PresentCount;

    public string AttendanceSummary => TotalCount == 0
        ? "No students"
        : $"Present: {PresentCount} / {TotalCount} ({AbsentCount} absent)";

    public AttendanceDraft()
    {
        Items = new ReadOnlyObservableCollection<AttendanceItemViewModel>(_items);
    }

    public void Load(IEnumerable<AttendanceItemViewModel> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        Clear();
        foreach (var item in items)
        {
            Attach(item);
        }

        SetBaseline(PresentIds());
        HasUnsavedChanges = false;
        RefreshCounts();
    }

    public void Clear()
    {
        foreach (var item in _items)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        _items.Clear();
        _savedPresentIds.Clear();
        HasUnsavedChanges = false;
        RefreshCounts();
    }

    public void Add(AttendanceItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        Attach(item);
        RefreshState();
    }

    public bool Remove(int studentId)
    {
        var item = _items.FirstOrDefault(i => i.Student.ID == studentId);
        if (item is null) return false;

        item.PropertyChanged -= OnItemChanged;
        _items.Remove(item);
        RefreshState();
        return true;
    }

    public void SetAll(bool isPresent)
    {
        foreach (var item in _items)
        {
            item.IsPresent = isPresent;
        }
    }

    public void Reset() => SetAll(false);

    public void MarkSaved(IEnumerable<StudentAttendance> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);

        SetBaseline(saved.Where(a => a.IsPresent).Select(a => a.Student.ID));
        RefreshChanges();
    }

    public List<Student> GetPresentStudents()
        => _items.Where(i => i.IsPresent).Select(i => i.Student).ToList();

    public List<StudentAttendance> ToModels()
        => _items.Select(i => i.ToModel()).ToList();

    private void Attach(AttendanceItemViewModel item)
    {
        item.PropertyChanged += OnItemChanged;
        _items.Add(item);
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AttendanceItemViewModel.IsPresent))
            RefreshState();
    }

    private IEnumerable<int> PresentIds()
        => _items.Where(i => i.IsPresent).Select(i => i.Student.ID);

    private void SetBaseline(IEnumerable<int> presentIds)
    {
        _savedPresentIds.Clear();
        _savedPresentIds.UnionWith(presentIds);
    }

    private void RefreshState()
    {
        RefreshChanges();
        RefreshCounts();
    }

    private void RefreshChanges()
        => HasUnsavedChanges = !_savedPresentIds.SetEquals(PresentIds());

    private void RefreshCounts()
    {
        TotalCount = _items.Count;
        PresentCount = _items.Count(i => i.IsPresent);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}