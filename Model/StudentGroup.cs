using System.Collections.Immutable;

namespace ClassAideApp.Model;

public record StudentGroup(
    int GroupNum,
    ImmutableList<Student> GroupMembers,
    string? Name = null,
    int ID = 0)
{
    public StudentGroup(int GroupNum) : this(GroupNum, ImmutableList<Student>.Empty) {}

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? $"Group {GroupNum}" : Name;

    public StudentGroup AddMember(Student student) => this with { GroupMembers = GroupMembers.Add(student) };
}