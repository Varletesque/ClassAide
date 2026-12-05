using System.Collections.Immutable;
using ClassAideApp.Model;

namespace ClassAideApp.Service;

public class RandomPickerService : IRandomPicker
{
    private readonly Random _rng;

    public RandomPickerService(Random? rng = null)
    {
        _rng = rng ?? Random.Shared;
    }

    public Student? GetRandomStudent(IReadOnlyList<Student> students, IReadOnlySet<int>? excludedIds = null)
    {
        var eligible = excludedIds is { Count: > 0 }
            ? students.Where(s => !excludedIds.Contains(s.ID)).ToList()
            : students;

        if (eligible.Count == 0)
            return null;

        return eligible[_rng.Next(eligible.Count)];
    }

    public List<StudentGroup> GetRandomGroup(IReadOnlyList<Student> students, int groupSize, int startIndex = 0)
    {
        if (groupSize <= 0) throw new ArgumentOutOfRangeException(nameof(groupSize));
        if (students.Count == 0) return [];

        var studentArr = students.ToArray();
        _rng.Shuffle(studentArr);

        return [
            .. studentArr.Chunk(groupSize)
            .Select((chunk, i) => new StudentGroup(i + startIndex, [.. chunk]))
        ];
    }
}