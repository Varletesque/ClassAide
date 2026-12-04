using ClassAideApp.Model;

namespace ClassAideApp.Service;

public class RandomPickerService
{
    private readonly Random _rng;

    public RandomPickerService(Random? rng = null)
    {
        _rng = rng ?? Random.Shared;
    }

    public Student? GetRandomStudent(IReadOnlyList<Student> student, IReadOnlySet<int>? excludedIds = null)
    {
        return null;
    }

    public List<List<Student>> GetRandomGroup(IReadOnlyList<Student> student, int groupSize)
    {
        return null;
    }
}