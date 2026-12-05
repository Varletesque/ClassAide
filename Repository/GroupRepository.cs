using ClassAideApp.Data;
using ClassAideApp.Model;
using Microsoft.Data.Sqlite;

namespace ClassAideApp.Repository;

public class GroupRepository : IGroupRepository
{
    private readonly string _connString;

    public GroupRepository(string connString) => _connString = connString;

    public List<StudentGroup> GetGroupsForCourse(int courseId)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand("""
            SELECT
                sg.id AS group_id,
                sg.name AS group_name,
                s.id AS student_id,
                s.student_number,
                s.first_name,
                s.middle_name,
                s.last_name
            FROM student_groups sg
            LEFT JOIN group_members gm ON sg.id = gm.group_id
            LEFT JOIN students s ON gm.student_id = s.id
            WHERE sg.course_id = $courseId
            ORDER BY sg.id, s.last_name, s.first_name;
        """, conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);

        using var reader = cmd.ExecuteReader();
        int groupIdOrd = reader.GetOrdinal("group_id");
        int groupNameOrd = reader.GetOrdinal("group_name");
        int studentIdOrd = reader.GetOrdinal("student_id");
        int snOrd = reader.GetOrdinal("student_number");
        int firstOrd = reader.GetOrdinal("first_name");
        int middleOrd = reader.GetOrdinal("middle_name");
        int lastOrd = reader.GetOrdinal("last_name");

        var groupsById = new Dictionary<int, (int GroupNum, string Name, List<Student> Members)>();

        while (reader.Read())
        {
            int groupId = reader.GetInt32(groupIdOrd);
            if (!groupsById.TryGetValue(groupId, out var entry))
            {
                entry = (groupsById.Count + 1, reader.GetString(groupNameOrd), new List<Student>());
                groupsById[groupId] = entry;
            }

            if (!reader.IsDBNull(studentIdOrd))
            {
                entry.Members.Add(new Student(
                    reader.GetString(snOrd),
                    reader.GetString(firstOrd),
                    reader.IsDBNull(middleOrd) ? null : reader.GetString(middleOrd),
                    reader.GetString(lastOrd),
                    reader.GetInt32(studentIdOrd)
                ));
            }
        }

        return [
            .. groupsById.Select(kvp => new StudentGroup(
                kvp.Value.GroupNum,
                [.. kvp.Value.Members],
                kvp.Value.Name,
                kvp.Key))
        ];
    }

    public List<StudentGroup> SaveGroupsForCourse(int courseId, IReadOnlyList<StudentGroup> groups)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using (var deleteCmd = new SqliteCommand(
            "DELETE FROM student_groups WHERE course_id = $courseId;", conn, tx))
        {
            deleteCmd.Parameters.AddWithValue("$courseId", courseId);
            deleteCmd.ExecuteNonQuery();
        }

        var savedGroups = new List<StudentGroup>(groups.Count);

        using var insertGroupCmd = new SqliteCommand("""
            INSERT INTO student_groups (course_id, name)
            VALUES ($courseId, $name);
            SELECT last_insert_rowid();
        """, conn, tx);
        var pGroupCourseId = insertGroupCmd.Parameters.Add("$courseId", SqliteType.Integer);
        var pGroupName = insertGroupCmd.Parameters.Add("$name", SqliteType.Text);

        using var insertMemberCmd = new SqliteCommand("""
            INSERT INTO group_members (group_id, course_id, student_id)
            VALUES ($groupId, $courseId, $studentId);
        """, conn, tx);
        var pMemberGroupId = insertMemberCmd.Parameters.Add("$groupId", SqliteType.Integer);
        var pMemberCourseId = insertMemberCmd.Parameters.Add("$courseId", SqliteType.Integer);
        var pMemberStudentId = insertMemberCmd.Parameters.Add("$studentId", SqliteType.Integer);

        foreach (var group in groups)
        {
            string groupName = string.IsNullOrWhiteSpace(group.Name)
                ? $"Group {group.GroupNum}"
                : group.Name.Trim();

            pGroupCourseId.Value = courseId;
            pGroupName.Value = groupName;
            int newGroupId = Convert.ToInt32(insertGroupCmd.ExecuteScalar());

            foreach (var member in group.GroupMembers)
            {
                pMemberGroupId.Value = newGroupId;
                pMemberCourseId.Value = courseId;
                pMemberStudentId.Value = member.ID;
                insertMemberCmd.ExecuteNonQuery();
            }

            savedGroups.Add(group with { ID = newGroupId, Name = groupName });
        }

        tx.Commit();
        return savedGroups;
    }

    public bool DeleteGroupsForCourse(int courseId)
    {
        using var conn = new SqliteConnection(_connString);
        conn.Open();

        using var cmd = new SqliteCommand(
            "DELETE FROM student_groups WHERE course_id = $courseId;", conn);
        cmd.Parameters.AddWithValue("$courseId", courseId);
        return cmd.ExecuteNonQuery() > 0;
    }
}