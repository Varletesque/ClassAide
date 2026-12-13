using System.Text;
using ClassAideApp.Model;

namespace ClassAideApp.Service;

public static class CsvAttendanceExporter
{
    // windows forbidden filename characters
    private static readonly HashSet<char> InvalidFileNameChars =
    [
        ..Path.GetInvalidFileNameChars(),
        '<', '>', ':', '"', '/', '\\', '|', '?', '*'
    ];

    public static string BuildDefaultFileName(Course course, string date)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentException.ThrowIfNullOrWhiteSpace(date);

        string safeCode = SanitizeFileNamePart(course.Code);
        string safeDate = SanitizeFileNamePart(date.Trim());
        return $"{safeCode}_Attendance_{safeDate}.csv";
    }

    public static string BuildAttendanceCsv(
        Course course,
        string date,
        IReadOnlyList<StudentAttendance> records)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentException.ThrowIfNullOrWhiteSpace(date);
        ArgumentNullException.ThrowIfNull(records);

        var sb = new StringBuilder();
        sb.AppendLine("Course Code,Course Name,Session Date,Student Number,Last Name,First Name,Middle Name,Status");

        string courseCode = EscapeCsvField(course.Code);
        string courseName = EscapeCsvField(course.Name);
        string sessionDate = EscapeCsvField(date.Trim());

        foreach (var record in records)
        {
            ArgumentNullException.ThrowIfNull(record);
            ArgumentNullException.ThrowIfNull(record.Student);

            string studentNumber = EscapeCsvField(record.Student.StudentNumber);
            string lastName = EscapeCsvField(record.Student.LastName);
            string firstName = EscapeCsvField(record.Student.FirstName);
            string middleName = EscapeCsvField(record.Student.MiddleName ?? string.Empty);
            string status = record.IsPresent ? "Present" : "Absent";

            sb.AppendLine($"{courseCode},{courseName},{sessionDate},{studentNumber},{lastName},{firstName},{middleName},{status}");
        }

        return sb.ToString();
    }

    public static async Task ExportToFileAsync(
        string filePath,
        Course course,
        string date,
        IReadOnlyList<StudentAttendance> records)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        string csvContent = BuildAttendanceCsv(course, date, records);
        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        await File.WriteAllTextAsync(filePath, csvContent, utf8WithBom);
    }

    private static string EscapeCsvField(string value)
    {
        bool requiresQuotes = value.Contains(',')
            || value.Contains('"')
            || value.Contains('\n')
            || value.Contains('\r');

        if (!requiresQuotes) return value;

        string escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private static string SanitizeFileNamePart(string input)
    {
        var cleaned = new StringBuilder(input.Length);

        foreach (char ch in input)
        {
            bool isInvalid = InvalidFileNameChars.Contains(ch) || char.IsWhiteSpace(ch);
            cleaned.Append(isInvalid ? '_' : ch);
        }

        return cleaned.ToString();
    }
}