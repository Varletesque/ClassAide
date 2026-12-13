namespace ClassAideApp.Model;

public record ActivityLog(
    int CourseId,
    string Date,
    string ActivityType,
    string Summary,
    string CreatedAt = "",
    int ID = 0)
{
    public string DisplayHeader => $"{Date} | {ActivityType}";
    public override string ToString() => $"{Date} [{ActivityType}] {Summary}";
}