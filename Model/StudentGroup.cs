using System.Collections.Immutable;

namespace ClassAideApp.Model;

public record StudentGroup(int GroupNum, ImmutableList<Student> GroupMembers)
{
    public StudentGroup(int GroupNum) : this(GroupNum, ImmutableList<Student>.Empty) {}

    public StudentGroup AddMember(Student student) => this with {GroupMembers = GroupMembers.Add(student)};
}