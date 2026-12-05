using ClassAideApp.Model;

public interface IRandomPicker
{
    Student? GetRandomStudent(IReadOnlyList<Student> students, IReadOnlySet<int>? excludedIds);
    
    List<StudentGroup> GetRandomGroup(IReadOnlyList<Student> students, int groupSize, int startIndex);
}