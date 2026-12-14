using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using ClassAideApp.Data;
using ClassAideApp.Repository;
using ClassAideApp.Service;
using ClassAideApp.ViewModel;
using ClassAideApp.View;
using ClassAideApp;

namespace ClassAideApp;

class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, "classaide.db");
            string schemaPath = Path.Combine(AppContext.BaseDirectory, "classaide_schema.sql");
            string connString = $"Data Source={dbPath};Foreign Keys=True";

            var vm = new CourseViewModel(
                new CourseRepository(connString),
                new StudentRepository(connString),
                new GroupRepository(connString),
                new AttendanceRepository(connString),
                new ActivityLogRepository(connString),
                new RandomPickerService()
            );

            desktop.MainWindow = new MainWindow(vm);

            // database tables must exist before CourseListView queries courses
            _ = InitializeDatabaseAsync(connString, schemaPath, vm);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static async Task InitializeDatabaseAsync(string conn, string schemaPath, CourseViewModel vm)
    {
        try
        {
            await DatabaseInitializer.InitializeAsync(conn, schemaPath);
            await vm.LoadCoursesAsync();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            vm.StatusMessage = "Failed to initialize database";
        }
    }
}