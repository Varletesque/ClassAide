using System.Collections.ObjectModel;
using System.Globalization;
using ClassAideApp.Model;

namespace ClassAideApp.ViewModel;

/// <summary>One place for the yyyy-MM-dd format, always formatted and parsed with the invariant culture.</summary>
internal static class IsoDate
{
    private const string Format = "yyyy-MM-dd";

    public static string Today() => DateTime.Today.ToString(Format, CultureInfo.InvariantCulture);

    public static bool IsValid(string value)
        => DateOnly.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}

internal static class ObservableCollectionExtensions
{
    public static void ReplaceAll<T>(this ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}

internal static class CourseExtensions
{
    public static string ToLabel(this Course course) => $"{course.Code} - {course.Name}";
}