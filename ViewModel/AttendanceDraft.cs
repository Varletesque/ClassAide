using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

public class AttendanceDraft : INotifyPropertyChanged
{
    private readonly HashSet<int> _savedPresentIds = new();
    private bool _hasUnsavedChanges;

    public ObservableCollection<AttendanceItemViewModel> Items { get; } = new();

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

    public void Load(IEnumerable<AttendanceItemViewModel> items)
    {
        Clear();
        foreach (var item in items)
        {
            Attach(item);
        }

        SetBaseline(PresentIds());
        HasUnsavedChanges = false;
    }

    public void Clear()
    {
        foreach (var item in Items)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        Items.Clear();
        _savedPresentIds.Clear();
        HasUnsavedChanges = false;
    }

    public void Add(AttendanceItemViewModel item)
    {
        Attach(item);
        RefreshChanges();
    }

    public bool Remove(int studentId)
    {
        var item = Items.FirstOrDefault(i => i.Student.ID == studentId);
        if (item is null) return false;

        item.PropertyChanged -= OnItemChanged;
        Items.Remove(item);
        RefreshChanges();
        return true;
    }

    public void SetAll(bool isPresent)
    {
        foreach (var item in Items)
        {
            item.IsPresent = isPresent;
        }
    }

    public void Reset() => SetAll(false);

    public void MarkSaved(IEnumerable<StudentAttendance> saved)
    {
        SetBaseline(saved.Where(a => a.IsPresent).Select(a => a.Student.ID));
        RefreshChanges();
    }

    public List<Student> GetPresentStudents()
        => Items.Where(i => i.IsPresent).Select(i => i.Student).ToList();

    public List<StudentAttendance> ToModels()
        => Items.Select(i => i.ToModel()).ToList();

    private void Attach(AttendanceItemViewModel item)
    {
        item.PropertyChanged += OnItemChanged;
        Items.Add(item);
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AttendanceItemViewModel.IsPresent))
            RefreshChanges();
    }

    private IEnumerable<int> PresentIds()
        => Items.Where(i => i.IsPresent).Select(i => i.Student.ID);

    private void SetBaseline(IEnumerable<int> presentIds)
    {
        _savedPresentIds.Clear();
        _savedPresentIds.UnionWith(presentIds);
    }

    private void RefreshChanges()
        => HasUnsavedChanges = !_savedPresentIds.SetEquals(PresentIds());

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}